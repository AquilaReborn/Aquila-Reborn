// Работа выполнена Claude (Anthropic).

using Content.Server._Aquila.EventContent.Atlas739.Components;
using Content.Server._Aquila.EventContent.Atlas739.Events;
using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Events;
using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared.Actions;
using Content.Shared.Administration.Systems;
using Content.Shared.Examine;
using Content.Shared.Ghost;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Popups;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Платформы воскрешения. Привязка: клик по платформе (повторный клик отвязывает).
///
///     Два типа платформ (SotRespawnPad.PadType):
///       - Static: на базе, работает всегда, это точка воскрешения вне боёв;
///       - Ship: на шаттле, работает только пока идёт бой, в котором участвует этот шаттл (SotRuleSystem.IsGridInActiveBattle).
///         Когда бой заканчивается, платформа отключается, привязки к ней снимаются, а воскрешение идёт на статичных
///         платформах. Отключаются только платформы на шаттлах именно этого боя: активность считается по гриду платформы.
///     Куда воскрешать, решается в момент воскрешения: включённая судовая платформа игрока, иначе его статичная
///     платформа, иначе любая статичная платформа его фракции.
///
///     Смерть привязанного игрока запоминается (DiedAt). Дальше два режима (SotRespawnPad.AutoRespawn):
///       - false (по умолчанию): когда игрок становится призраком, он получает действие "Воскреснуть на платформе".
///         Оно становится доступным через ActionDelay (10 с) после смерти и воскрешает ЗА ОДИН ШАГ: тело переносится
///         на платформу, полностью лечится, душа возвращается в тело;
///       - true: воскрешение срабатывает само через Delay после смерти.
///     Если тело уничтожено (разорвано), воскрешать нечего: привязка пропадает вместе с ним.
///     Гиб игрокам с SotFaction запрещён отдельной системой SotFactionSystem.
/// </summary>
public sealed class SotRespawnSystem : SharedSotRespawnSystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly PullingSystem _pulling = default!;
    [Dependency] private readonly RejuvenateSystem _rejuvenate = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SotRuleSystem _rule = default!;

    private static readonly LocId BoundPopup = "sot-respawn-popup-bound";
    private static readonly LocId UnboundPopup = "sot-respawn-popup-unbound";
    private static readonly LocId FullPopup = "sot-respawn-popup-full";
    private static readonly LocId WrongFactionPopup = "sot-respawn-popup-wrong-faction";
    private static readonly LocId RevivedPopup = "sot-respawn-popup-revived";
    private static readonly LocId ActionNoBodyPopup = "sot-respawn-popup-action-no-body";
    private static readonly LocId ActionWaitPopup = "sot-respawn-popup-action-wait";
    private static readonly LocId ShipInactivePopup = "sot-respawn-popup-ship-inactive";
    private static readonly LocId ShipDisabledPopup = "sot-respawn-popup-ship-disabled";
    private static readonly LocId NoPadPopup = "sot-respawn-popup-no-pad";
    private static readonly LocId ExamineText = "sot-respawn-examine";
    private static readonly LocId ExamineBoundText = "sot-respawn-examine-bound";
    private static readonly LocId ExamineStaticText = "sot-respawn-examine-static";
    private static readonly LocId ExamineShipActiveText = "sot-respawn-examine-ship-active";
    private static readonly LocId ExamineShipInactiveText = "sot-respawn-examine-ship-inactive";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotRespawnPadComponent, ComponentStartup>(OnPadStartup);
        SubscribeLocalEvent<SotRespawnPadComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<SotRespawnPadComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<SotRespawnPadComponent, ComponentShutdown>(OnPadShutdown);
        SubscribeLocalEvent<SotRespawnBoundComponent, ComponentShutdown>(OnBoundShutdown);
        SubscribeLocalEvent<SotRespawnBoundComponent, MobStateChangedEvent>(OnMobStateChanged);

        // Ghost action. The event is raised on the ghost (the action performer).
        SubscribeLocalEvent<GhostComponent, SotRespawnActionEvent>(OnRespawnAction);

        // Broadcast, not <GhostComponent, PlayerAttachedEvent>: the engine allows only one system per directed
        // subscription, and that pair is already taken by GhostGoLobbySystem (a second one crashes the server on start).
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<SotBattleStartedEvent>(OnBattleStarted);
        SubscribeLocalEvent<SotBattleEndedEvent>(OnBattleEnded);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<SotRespawnBoundComponent>();
        while (query.MoveNext(out var uid, out var bound))
        {
            if (bound.RespawnAt is not { } at || now < at)
                continue;

            Respawn(uid, bound);
        }
    }

    private void OnBattleStarted(SotBattleStartedEvent args)
    {
        RefreshPads();
    }

    private void OnBattleEnded(ref SotBattleEndedEvent args)
    {
        RefreshPads();
    }

    #region Pads

    /// <summary>Включена ли платформа: статичная всегда, судовая - пока идёт бой шаттла, на котором она стоит.</summary>
    private bool IsPadActive(Entity<SotRespawnPadComponent> pad)
    {
        if (pad.Comp.PadType == SotRespawnPadType.Static)
            return true;

        return Transform(pad).GridUid is { } grid && _rule.IsGridInActiveBattle(grid);
    }

    private void OnPadStartup(Entity<SotRespawnPadComponent> ent, ref ComponentStartup args)
    {
        var active = IsPadActive(ent);
        ent.Comp.Active = active;
        _appearance.SetData(ent, SotRespawnPadVisuals.Active, active);
        UpdateVisual(ent);
    }

    /// <summary>
    ///     Сверяет состояние платформ с боями. Платформа, чей шаттл больше не воюет, отключается:
    ///     меняется её внешний вид, привязанные игроки отвязываются. Платформы на других шаттлах не затрагиваются.
    /// </summary>
    private void RefreshPads()
    {
        var query = EntityQueryEnumerator<SotRespawnPadComponent>();
        while (query.MoveNext(out var uid, out var pad))
        {
            var ent = new Entity<SotRespawnPadComponent>(uid, pad);
            var active = IsPadActive(ent);
            if (pad.Active == active)
                continue;

            pad.Active = active;
            _appearance.SetData(uid, SotRespawnPadVisuals.Active, active);

            if (!active)
                DisableShipPad(ent);
        }
    }

    /// <summary>
    ///     Судовая платформа отключилась (бой закончился): снимаем привязки игроков к ней и предупреждаем их.
    ///     Игрок остаётся привязанным к своей статичной платформе, а если её нет, воскрешается на запасной.
    /// </summary>
    private void DisableShipPad(Entity<SotRespawnPadComponent> pad)
    {
        foreach (var user in new List<EntityUid>(pad.Comp.Bound))
        {
            pad.Comp.Bound.Remove(user);

            if (!TryComp<SotRespawnBoundComponent>(user, out var bound) || bound.ShipPad != pad.Owner)
                continue;

            bound.ShipPad = null;

            // A dead player sees the message on the ghost: they no longer see the body.
            var recipient = bound.Ghost is { } ghost && !TerminatingOrDeleted(ghost) ? ghost : user;
            _popup.PopupEntity(Loc.GetString(ShipDisabledPopup), user, recipient, PopupType.Large);

            // Respawning now goes to another pad: recalculate delays and re-grant the ghost action.
            RemoveGhostAction(bound);
            ScheduleAutoRespawn(user, bound);
            TryGrantAction(user, bound);
        }

        UpdateVisual(pad);
    }

    #endregion

    #region Binding

    private void OnActivate(Entity<SotRespawnPadComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        TryToggleBinding(ent, args.User);
    }

    private bool TryToggleBinding(Entity<SotRespawnPadComponent> pad, EntityUid user)
    {
        if (!CanAccessPad(pad, user))
            return false;

        if (pad.Comp.Bound.Contains(user))
        {
            Unbind(user, pad);
            _popup.PopupEntity(Loc.GetString(UnboundPopup), pad, user);
            return true;
        }

        if (!CanBind(pad, user))
            return false;

        DoBind(pad, user);
        return true;
    }

    private bool CanAccessPad(Entity<SotRespawnPadComponent> pad, EntityUid user, bool quiet = false)
    {
        // Faction pad: only its members (SotFaction) can use it.
        if (pad.Comp.Side is { } side
            && !(TryComp<SotFactionComponent>(user, out var faction) && faction.Side == side))
        {
            if (!quiet)
                _popup.PopupEntity(Loc.GetString(WrongFactionPopup), pad, user);

            return false;
        }

        // A ship pad works only during its shuttle's battle.
        if (!IsPadActive(pad))
        {
            if (!quiet)
                _popup.PopupEntity(Loc.GetString(ShipInactivePopup), pad, user);

            return false;
        }

        return true;
    }

    private bool CanBind(Entity<SotRespawnPadComponent> pad, EntityUid user, bool quiet = false)
    {
        if (pad.Comp.Bound.Count < pad.Comp.MaxBound)
            return true;

        if (!quiet)
            _popup.PopupEntity(Loc.GetString(FullPopup), pad, user);

        return false;
    }

    private void DoBind(Entity<SotRespawnPadComponent> pad, EntityUid user)
    {
        var bound = EnsureComp<SotRespawnBoundComponent>(user);

        // Bound to another pad of the same type: rebind here.
        var previous = pad.Comp.PadType == SotRespawnPadType.Ship ? bound.ShipPad : bound.Pad;
        if (previous is { } old && old != pad.Owner)
            RemoveFromPad(user, old);

        if (pad.Comp.PadType == SotRespawnPadType.Ship)
            bound.ShipPad = pad.Owner;
        else
            bound.Pad = pad.Owner;

        pad.Comp.Bound.Add(user);
        UpdateVisual(pad);

        _popup.PopupEntity(Loc.GetString(BoundPopup), pad, user);
    }

    private void OnExamined(Entity<SotRespawnPadComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString(ExamineText,
            ("count", ent.Comp.Bound.Count),
            ("max", ent.Comp.MaxBound)));

        var typeKey = ent.Comp.PadType == SotRespawnPadType.Static
            ? ExamineStaticText
            : IsPadActive(ent) ? ExamineShipActiveText : ExamineShipInactiveText;
        args.PushMarkup(Loc.GetString(typeKey));

        foreach (var bound in ent.Comp.Bound)
        {
            // Name() на несуществующей сущности бросает исключение.
            if (TerminatingOrDeleted(bound))
                continue;

            args.PushMarkup(Loc.GetString(ExamineBoundText, ("name", Name(bound))));
        }
    }

    /// <summary>
    ///     Платформа удалена: привязки к ней снимаются. Игрок, у которого не осталось ни одной платформы, теряет
    ///     привязку целиком (если удалена статичная); при потере судовой он остаётся с запасной точкой воскрешения.
    /// </summary>
    private void OnPadShutdown(Entity<SotRespawnPadComponent> ent, ref ComponentShutdown args)
    {
        foreach (var user in new List<EntityUid>(ent.Comp.Bound))
        {
            // Игрок удаляется вместе с платформой (конец раунда, удалённый грид): о нём позаботится OnBoundShutdown.
            if (TerminatingOrDeleted(user) || !TryComp<SotRespawnBoundComponent>(user, out var bound))
                continue;

            var changed = false;

            if (bound.Pad == ent.Owner)
            {
                bound.Pad = null;
                changed = true;
            }

            if (bound.ShipPad == ent.Owner)
            {
                bound.ShipPad = null;
                changed = true;
            }

            if (!changed)
                continue;

            RemoveGhostAction(bound);

            if (bound.Pad == null && bound.ShipPad == null && ent.Comp.PadType == SotRespawnPadType.Static)
            {
                bound.RespawnAt = null;
                RemCompDeferred<SotRespawnBoundComponent>(user);
                continue;
            }

            ScheduleAutoRespawn(user, bound);
            TryGrantAction(user, bound);
        }

        ent.Comp.Bound.Clear();
    }

    /// <summary>Игрок отвязан или удалён: убираем его из списков платформ и забираем действие у призрака.</summary>
    private void OnBoundShutdown(Entity<SotRespawnBoundComponent> ent, ref ComponentShutdown args)
    {
        ent.Comp.RespawnAt = null;
        RemoveGhostAction(ent.Comp);
        RemoveFromPad(ent.Owner, ent.Comp.Pad);
        RemoveFromPad(ent.Owner, ent.Comp.ShipPad);
    }

    /// <summary>Игрок сам отвязывается от платформы (повторный клик).</summary>
    private void Unbind(EntityUid user, Entity<SotRespawnPadComponent> pad)
    {
        pad.Comp.Bound.Remove(user);
        UpdateVisual(pad);

        if (!TryComp<SotRespawnBoundComponent>(user, out var bound))
            return;

        if (bound.Pad == pad.Owner)
            bound.Pad = null;

        if (bound.ShipPad == pad.Owner)
            bound.ShipPad = null;

        // The last binding was removed manually: the player no longer needs the respawn.
        if (bound.Pad == null && bound.ShipPad == null)
            RemComp<SotRespawnBoundComponent>(user);
    }

    /// <summary>Убирает игрока из списка платформы (сам компонент игрока не трогает).</summary>
    private void RemoveFromPad(EntityUid user, EntityUid? padUid)
    {
        if (padUid is not { } uid || !TryComp<SotRespawnPadComponent>(uid, out var pad))
            return;

        pad.Bound.Remove(user);
        UpdateVisual(new Entity<SotRespawnPadComponent>(uid, pad));
    }

    private void UpdateVisual(Entity<SotRespawnPadComponent> pad)
    {
        if (TerminatingOrDeleted(pad))
            return;

        _appearance.SetData(pad, SotRespawnPadVisuals.Bound, pad.Comp.Bound.Count > 0);
    }

    #endregion

    #region Respawn pad selection

    private bool TryGetPad(EntityUid? uid, out Entity<SotRespawnPadComponent> pad)
    {
        if (uid is { } padUid && !TerminatingOrDeleted(padUid) && TryComp<SotRespawnPadComponent>(padUid, out var comp))
        {
            pad = new Entity<SotRespawnPadComponent>(padUid, comp);
            return true;
        }

        pad = default;
        return false;
    }

    /// <summary>
    ///     Куда воскрешать игрока прямо сейчас: включённая судовая платформа, иначе его статичная платформа,
    ///     иначе любая статичная платформа его фракции. Считается в момент использования, поэтому после конца боя
    ///     воскрешение сразу идёт на базу.
    /// </summary>
    private bool TryGetRespawnPad(EntityUid body, SotRespawnBoundComponent bound, out Entity<SotRespawnPadComponent> pad)
    {
        if (TryGetPad(bound.ShipPad, out var ship) && IsPadActive(ship))
        {
            pad = ship;
            return true;
        }

        if (TryGetPad(bound.Pad, out var home))
        {
            pad = home;
            return true;
        }

        return TryFindFallbackPad(body, out pad);
    }

    /// <summary>
    ///     Запасная точка: самая свободная статичная платформа фракции игрока (платформа без фракции подходит всем).
    ///     Нужна игроку, который привязывался только к судовой платформе, когда бой закончился.
    ///     Лимит MaxBound тут не учитывается: он ограничивает привязку, а не воскрешение.
    /// </summary>
    private bool TryFindFallbackPad(EntityUid body, out Entity<SotRespawnPadComponent> found)
    {
        found = default;
        var best = int.MaxValue;
        TryComp<SotFactionComponent>(body, out var faction);

        var query = EntityQueryEnumerator<SotRespawnPadComponent>();
        while (query.MoveNext(out var uid, out var pad))
        {
            if (pad.PadType != SotRespawnPadType.Static || TerminatingOrDeleted(uid))
                continue;

            if (pad.Side is { } side && faction?.Side != side)
                continue;

            if (pad.Bound.Count >= best)
                continue;

            best = pad.Bound.Count;
            found = new Entity<SotRespawnPadComponent>(uid, pad);
        }

        return best != int.MaxValue;
    }

    #endregion

    #region Death and respawn

    private void OnMobStateChanged(Entity<SotRespawnBoundComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
        {
            ent.Comp.DiedAt = _timing.CurTime;
            ScheduleAutoRespawn(ent.Owner, ent.Comp);
            TryGrantAction(ent.Owner, ent.Comp);
            return;
        }

        // The player was healed earlier (defibrillator etc.): the pad respawn is no longer needed.
        ent.Comp.RespawnAt = null;
        ent.Comp.DiedAt = null;
        RemoveGhostAction(ent.Comp);
    }

    /// <summary>
    ///     Автоматический режим: воскрешение само через Delay платформы, на которую игрок воскреснет сейчас.
    ///     Считается от времени смерти и пересчитывается, если платформа сменилась (отключилась судовая).
    /// </summary>
    private void ScheduleAutoRespawn(EntityUid body, SotRespawnBoundComponent bound)
    {
        bound.RespawnAt = null;

        if (bound.DiedAt is not { } diedAt)
            return;

        if (TryGetRespawnPad(body, bound, out var pad) && pad.Comp.AutoRespawn)
            bound.RespawnAt = diedAt + pad.Comp.Delay;
    }

    /// <summary>
    ///     Выдаёт призраку привязанного игрока действие воскрешения. Игрок должен быть мёртв, а его душа - в роли
    ///     призрака-посетителя (может вернуться). Действие недоступно до DiedAt + ActionDelay (кулдаун).
    /// </summary>
    private void TryGrantAction(EntityUid body, SotRespawnBoundComponent bound)
    {
        if (bound.DiedAt is not { } diedAt
            || !TryGetRespawnPad(body, bound, out var pad)
            || !_mind.TryGetMind(body, out _, out var mind)
            || mind.OwnedEntity != body
            || mind.VisitingEntity is not { } ghost
            || TerminatingOrDeleted(ghost)
            || !HasComp<GhostComponent>(ghost))
        {
            return;
        }

        if (bound.Ghost == ghost && bound.GhostAction is { } existing && !TerminatingOrDeleted(existing))
            return;

        RemoveGhostAction(bound);

        EntityUid? action = null;
        if (!_actions.AddAction(ghost, ref action, pad.Comp.ActionPrototype) || action == null)
            return;

        bound.Ghost = ghost;
        bound.GhostAction = action;

        // The delay counts from death: if the ghost appeared later, part of the time has already passed.
        var now = _timing.CurTime;
        var availableAt = diedAt + pad.Comp.ActionDelay;
        if (availableAt > now)
            _actions.SetCooldown(action, now, availableAt);
    }

    private void RemoveGhostAction(SotRespawnBoundComponent bound)
    {
        if (bound.GhostAction is { } action && !TerminatingOrDeleted(action))
        {
            if (bound.Ghost is { } ghost && !TerminatingOrDeleted(ghost))
                _actions.RemoveAction(ghost, action);

            QueueDel(action);
        }

        bound.Ghost = null;
        bound.GhostAction = null;
    }

    /// <summary>
    ///     Игрок подключился к сущности. Если это призрак привязанного погибшего игрока, выдаём ему действие воскрешения.
    /// </summary>
    private void OnPlayerAttached(PlayerAttachedEvent ev)
    {
        var ghost = ev.Entity;
        if (TerminatingOrDeleted(ghost) || !HasComp<GhostComponent>(ghost))
            return;

        if (!_mind.TryGetMind(ghost, out _, out var mind)
            || mind.VisitingEntity is not { } visiting
            || visiting != ghost
            || mind.OwnedEntity is not { } body
            || !TryComp<SotRespawnBoundComponent>(body, out var bound)
            || bound.DiedAt == null)
        {
            return;
        }

        if (bound.Ghost != ghost || bound.GhostAction is not { } action || TerminatingOrDeleted(action))
            RemoveGhostAction(bound);

        TryGrantAction(body, bound);
    }

    /// <summary>Нажатие действия "Воскреснуть на платформе" призраком.</summary>
    private void OnRespawnAction(EntityUid uid, GhostComponent component, SotRespawnActionEvent args)
    {
        if (args.Handled)
            return;

        // The body comes from the ghost's mind: the ghost is only a visitor, the mind owner is the body.
        if (!_mind.TryGetMind(uid, out _, out var mind)
            || mind.OwnedEntity is not { } body
            || !TryComp<SotRespawnBoundComponent>(body, out var bound)
            || !TryGetRespawnPad(body, bound, out var pad))
        {
            _popup.PopupEntity(Loc.GetString(ActionNoBodyPopup), uid, uid);
            return;
        }

        // Cooldown bypass protection: re-check the time on the server.
        if (bound.DiedAt is { } diedAt && _timing.CurTime < diedAt + pad.Comp.ActionDelay)
        {
            var left = (int) Math.Ceiling((diedAt + pad.Comp.ActionDelay - _timing.CurTime).TotalSeconds);
            _popup.PopupEntity(Loc.GetString(ActionWaitPopup, ("seconds", left)), uid, uid);
            return;
        }

        args.Handled = true;
        Respawn(body, bound);
    }

    /// <summary>Телепортирует тело на платформу, лечит его и возвращает душу. Сразу, без задержек.</summary>
    private void Respawn(EntityUid uid, SotRespawnBoundComponent bound)
    {
        bound.RespawnAt = null;

        // Тело уже удаляется (гиб, конец раунда): воскрешать нечего, а перемещение удаляемой сущности бросит исключение.
        if (TerminatingOrDeleted(uid))
            return;

        // The pad is chosen at respawn time: after the battle ends this is already a static pad at base.
        if (!TryGetRespawnPad(uid, bound, out var pad))
        {
            var recipient = bound.Ghost is { } ghost && !TerminatingOrDeleted(ghost) ? ghost : uid;
            _popup.PopupEntity(Loc.GetString(NoPadPopup), uid, recipient);
            return;
        }

        if (!_mobState.IsDead(uid))
            return;

        var origin = Transform(uid).Coordinates;
        var target = Transform(pad).Coordinates;

        // Free the body: pulling and containers (locker, body bag) would interfere with teleportation.
        if (TryComp<PullableComponent>(uid, out var pullable) && pullable.BeingPulled)
            _pulling.TryStopPull(uid, pullable, ignoreGrab: true);

        if (TryComp<PullerComponent>(uid, out var puller)
            && puller.Pulling is { } pulledUid
            && TryComp<PullableComponent>(pulledUid, out var pulled))
        {
            _pulling.TryStopPull(pulledUid, pulled, ignoreGrab: true);
        }

        if (_container.IsEntityInContainer(uid) && _container.TryRemoveFromContainer(uid))
            _physics.SetCanCollide(uid, true);

        _audio.PlayPvs(pad.Comp.DepartureSound, origin);
        _transform.SetCoordinates(uid, target);

        // Full heal: damage, state (Dead -> Alive), bleeding, etc.
        _rejuvenate.PerformRejuvenate(uid);

        // Return the soul: the visiting ghost disappears and the player is back in the body.
        ReturnMind(uid);

        // The ghost action is no longer needed (the ghost itself disappears when the soul returns).
        RemoveGhostAction(bound);
        bound.DiedAt = null;

        _audio.PlayPvs(pad.Comp.ArrivalSound, uid);
        _popup.PopupEntity(Loc.GetString(RevivedPopup), uid, uid, PopupType.Large);
    }

    /// <summary>
    ///     Если игрок после смерти превратился в призрака-посетителя (может вернуться), возвращаем его в тело.
    ///     Тем, кто окончательно покинул тело, воскрешение платформой душу не вернёт.
    /// </summary>
    private void ReturnMind(EntityUid body)
    {
        if (!_mind.TryGetMind(body, out var mindId, out var mind))
            return;

        if (mind.OwnedEntity == body && mind.VisitingEntity != null)
            _mind.UnVisit(mindId, mind);
    }

    #endregion
}

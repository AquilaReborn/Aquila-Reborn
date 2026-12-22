// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Events;
using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared.Actions;
using Content.Shared.Popups;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Проклятие SoT (серверная часть).
///     - SotCurseCaster: при появлении выдаёт действие "Проклясть".
///     - Действие "Проклясть": цель должна иметь SotFaction нужной стороны (Афина), на неё накладывается SotCurse.
///     - SotCurse: при появлении выдаёт проклятому действие "Снять проклятие", при исчезновении забирает его.
///     - Действие "Снять проклятие": убирает SotCurse с исполнителя.
///     Действия выдаются двумя путями: при MapInit (компонент задан в прототипе) и при ComponentStartup,
///     если сущность уже инициализирована (компонент добавлен позже: AddComponentSpecial, addcomp, наше же проклятие).
/// </summary>
public sealed class SotCurseSystem : SharedSotCurseSystem
{
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private static readonly LocId NoZoneCasterMessage = "sot-curse-no-zone-caster";
    private static readonly LocId NoZoneTargetMessage = "sot-curse-no-zone-target";
    private static readonly LocId BadTargetMessage = "sot-curse-bad-target";
    private static readonly LocId AlreadyCursedMessage = "sot-curse-already";
    private static readonly LocId CastMessage = "sot-curse-cast";
    private static readonly LocId ReceivedMessage = "sot-curse-received";
    private static readonly LocId RemovedMessage = "sot-curse-removed";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotCurseCasterComponent, MapInitEvent>(OnCasterMapInit);
        SubscribeLocalEvent<SotCurseCasterComponent, ComponentStartup>(OnCasterStartup);
        SubscribeLocalEvent<SotCurseCasterComponent, ComponentShutdown>(OnCasterShutdown);
        SubscribeLocalEvent<SotCurseCasterComponent, SotCurseActionEvent>(OnCurseAction);

        SubscribeLocalEvent<SotCurseComponent, MapInitEvent>(OnCurseMapInit);
        SubscribeLocalEvent<SotCurseComponent, ComponentStartup>(OnCurseStartup);
        SubscribeLocalEvent<SotCurseComponent, ComponentShutdown>(OnCurseShutdown);
        SubscribeLocalEvent<SotCurseComponent, SotUncurseActionEvent>(OnUncurseAction);
    }

    #region Caster

    private void OnCasterMapInit(Entity<SotCurseCasterComponent> ent, ref MapInitEvent args)
    {
        GrantCasterAction(ent);
    }

    private void OnCasterStartup(Entity<SotCurseCasterComponent> ent, ref ComponentStartup args)
    {
        if (LifeStage(ent) >= EntityLifeStage.MapInitialized)
            GrantCasterAction(ent);
    }

    private void GrantCasterAction(Entity<SotCurseCasterComponent> ent)
    {
        if (ent.Comp.ActionEntity != null)
            return;

        _actions.AddAction(ent.Owner, ref ent.Comp.ActionEntity, ent.Comp.Action);
    }

    private void OnCasterShutdown(Entity<SotCurseCasterComponent> ent, ref ComponentShutdown args)
    {
        RemoveAndDelete(ent.Owner, ref ent.Comp.ActionEntity);
    }

    private void OnCurseAction(EntityUid uid, SotCurseCasterComponent comp, SotCurseActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = TryCurse((uid, comp), args.Target);
    }

    private bool TryCurse(Entity<SotCurseCasterComponent> caster, EntityUid target)
    {
        if (!CanCurse(caster, target))
            return false;

        DoCurse(caster, target);
        return true;
    }

    private bool CanCurse(Entity<SotCurseCasterComponent> caster, EntityUid target, bool quiet = false)
    {
        if (TerminatingOrDeleted(target))
            return false;

        var comp = caster.Comp;

        // Check the curse zone first so the player immediately understands that the location is the problem.
        if ((comp.ZoneRule is SotCurseZoneRule.Caster or SotCurseZoneRule.Both) && !InZone(caster.Owner))
        {
            if (!quiet)
                _popup.PopupEntity(Loc.GetString(NoZoneCasterMessage), caster.Owner, caster.Owner);

            return false;
        }

        if ((comp.ZoneRule is SotCurseZoneRule.Target or SotCurseZoneRule.Both) && !InZone(target))
        {
            if (!quiet)
                _popup.PopupEntity(Loc.GetString(NoZoneTargetMessage), caster.Owner, caster.Owner);

            return false;
        }

        // Only members of the required faction can be cursed: TargetSide or, by default, the caster's own faction.
        SotSide? allowedSide = comp.TargetSide;
        if (allowedSide == null && TryComp<SotFactionComponent>(caster.Owner, out var ownFaction))
            allowedSide = ownFaction.Side;

        if (allowedSide == null
            || !TryComp<SotFactionComponent>(target, out var faction)
            || faction.Side != allowedSide)
        {
            if (!quiet)
                _popup.PopupEntity(Loc.GetString(BadTargetMessage), caster.Owner, caster.Owner);

            return false;
        }

        if (HasComp<SotCurseComponent>(target))
        {
            if (!quiet)
                _popup.PopupEntity(Loc.GetString(AlreadyCursedMessage, ("target", target)), caster.Owner, caster.Owner);

            return false;
        }

        return true;
    }

    private void DoCurse(Entity<SotCurseCasterComponent> caster, EntityUid target)
    {
        var curse = AddComp<SotCurseComponent>(target);
        curse.Color = caster.Comp.CurseColor;
        DirtyField(target, curse, nameof(SotCurseComponent.Color));

        _popup.PopupEntity(Loc.GetString(CastMessage, ("target", target)), caster.Owner, caster.Owner);
        _popup.PopupEntity(Loc.GetString(ReceivedMessage), target, target, PopupType.LargeCaution);
    }

    /// <summary>
    ///     Стоит ли сущность на плитке с маркером зоны проклятия. Сравнивается сетка и индексы плитки
    ///     (так же, как у AtmosFix-маркеров), поэтому зона не зависит от поворота и движения корабля.
    /// </summary>
    private bool InZone(EntityUid subject)
    {
        var subjectXform = Transform(subject);
        var subjectTile = _transform.GetGridOrMapTilePosition(subject, subjectXform);

        var query = EntityQueryEnumerator<SotCurseZoneComponent, TransformComponent>();
        while (query.MoveNext(out var zoneUid, out _, out var zoneXform))
        {
            if (zoneXform.MapID != subjectXform.MapID || zoneXform.GridUid != subjectXform.GridUid)
                continue;

            if (_transform.GetGridOrMapTilePosition(zoneUid, zoneXform) == subjectTile)
                return true;
        }

        return false;
    }

    #endregion

    #region Cursed

    private void OnCurseMapInit(Entity<SotCurseComponent> ent, ref MapInitEvent args)
    {
        GrantUncurseAction(ent);
    }

    private void OnCurseStartup(Entity<SotCurseComponent> ent, ref ComponentStartup args)
    {
        if (LifeStage(ent) >= EntityLifeStage.MapInitialized)
            GrantUncurseAction(ent);
    }

    private void GrantUncurseAction(Entity<SotCurseComponent> ent)
    {
        if (ent.Comp.UncurseActionEntity != null)
            return;

        _actions.AddAction(ent.Owner, ref ent.Comp.UncurseActionEntity, ent.Comp.UncurseAction);
    }

    private void OnCurseShutdown(Entity<SotCurseComponent> ent, ref ComponentShutdown args)
    {
        RemoveAndDelete(ent.Owner, ref ent.Comp.UncurseActionEntity);
    }

    private void OnUncurseAction(EntityUid uid, SotCurseComponent comp, SotUncurseActionEvent args)
    {
        if (args.Handled)
            return;

        // The action is deleted via QueueDel (deferred), so removing it inside its own handler is safe.
        RemComp<SotCurseComponent>(uid);

        _popup.PopupEntity(Loc.GetString(RemovedMessage), uid, uid, PopupType.Large);
        args.Handled = true;
    }

    #endregion

    /// <summary>
    ///     RemoveAction только отсоединяет действие от владельца и не удаляет его, поэтому удаляем сами.
    /// </summary>
    private void RemoveAndDelete(EntityUid owner, ref EntityUid? actionEntity)
    {
        if (actionEntity is not { } action)
            return;

        actionEntity = null;

        if (TerminatingOrDeleted(action))
            return;

        if (!TerminatingOrDeleted(owner))
            _actions.RemoveAction(owner, action);

        QueueDel(action);
    }
}

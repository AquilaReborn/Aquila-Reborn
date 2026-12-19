// Работа выполнена Claude (Anthropic).
//
// Загрузка грида на отдельную карту и стыковка (TryLoadGrid + FTLDock) повторяют подход верфи Frontier Station 14
// (Content.Server/_NF/Shipyard/Systems/ShipyardSystem.cs, лицензия AGPL-3.0,
// https://github.com/new-frontiers-14/frontier-station-14). Остальное (счёт фракции, голосование) написано под SoT.

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.Shuttles;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Events;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Prototypes;
using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared._Aquila.EventContent.Atlas739.UI;
using Content.Shared.Access.Systems;
using Content.Shared.Cargo;
using Content.Shared.Cargo.Components;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Shuttles.Components;
using Robust.Server.GameObjects;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Верфь SoT: покупка кораблей фракцией за общий счёт, пересоздание и продажа.
///
///     Покупка: корабль грузится на скрытую карту и стыкуется с отдельным шлюзом верфи (SotShipyardDock) своей стороны.
///     Если шлюз занят, покупка запрещена. Лимита на число кораблей нет, но каждому нужен свой ID из пула
///     фракции (ShipIds): он записывается в ShuttleLink песочных часов корабля, поэтому ID не повторяются.
///     Если корабль уничтожен, ничего не возвращается и не пересоздаётся.
///     Продать корабль (за долю цены) можно, где бы он ни был, пока на борту нет живых и он не в бою или прыжке.
///     Пересоздать (за небольшую плату) можно только корабль, стоящий в доке верфи.
///
///     Кто решает: лидер фракции (доступ SotFactionLeader) выполняет действие сразу, остальные запускают голосование
///     (как у песочных часов): нужно большинство живых членов фракции на гриде консоли.
/// </summary>
public sealed class SotShipyardSystem : SharedSotShipyardSystem
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly AccessReaderSystem _accessReader = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly DockingSystem _docking = default!;
    [Dependency] private readonly MapLoaderSystem _mapLoader = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedCargoSystem _cargo = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly ShuttleLinkSystem _links = default!;
    [Dependency] private readonly ShuttleSystem _shuttle = default!;
    [Dependency] private readonly SotRoundSystem _round = default!;
    [Dependency] private readonly SotRuleSystem _rule = default!;
    [Dependency] private readonly StationSystem _station = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    private static readonly LocId PopupProposalActive = "sot-shipyard-popup-proposal-active";
    private static readonly LocId PopupNoProposal = "sot-shipyard-popup-no-proposal";
    private static readonly LocId PopupCannotVote = "sot-shipyard-popup-cannot-vote";
    private static readonly LocId PopupCannotCancel = "sot-shipyard-popup-cannot-cancel";
    private static readonly LocId SayProposal = "sot-shipyard-say-proposal";
    private static readonly LocId SayProposalCancelled = "sot-shipyard-say-proposal-cancelled";
    private static readonly LocId SayProposalExpired = "sot-shipyard-say-proposal-expired";
    private static readonly LocId SayProposalPassed = "sot-shipyard-say-proposal-passed";
    private static readonly LocId SayBought = "sot-shipyard-say-bought";
    private static readonly LocId SaySold = "sot-shipyard-say-sold";
    private static readonly LocId SayRecreating = "sot-shipyard-say-recreating";
    private static readonly LocId SayRecreated = "sot-shipyard-say-recreated";
    private static readonly LocId SayRecreateFailed = "sot-shipyard-say-recreate-failed";
    private static readonly LocId ActionBuy = "sot-shipyard-action-buy";
    private static readonly LocId ActionRecreate = "sot-shipyard-action-recreate";
    private static readonly LocId ActionSell = "sot-shipyard-action-sell";
    private static readonly LocId ErrorNoAccount = "sot-shipyard-error-no-account";
    private static readonly LocId ErrorNoDock = "sot-shipyard-error-no-dock";
    private static readonly LocId ErrorNoVessel = "sot-shipyard-error-no-vessel";
    private static readonly LocId ErrorBadId = "sot-shipyard-error-bad-id";
    private static readonly LocId ErrorDockOccupied = "sot-shipyard-error-dock-occupied";
    private static readonly LocId ErrorNoFunds = "sot-shipyard-error-no-funds";
    private static readonly LocId ErrorNoShip = "sot-shipyard-error-no-ship";
    private static readonly LocId ErrorShipAway = "sot-shipyard-error-ship-away";
    private static readonly LocId ErrorShipBusy = "sot-shipyard-error-ship-busy";
    private static readonly LocId ErrorCrewAboard = "sot-shipyard-error-crew-aboard";
    private static readonly LocId ErrorLoadFailed = "sot-shipyard-error-load-failed";
    private static readonly LocId ErrorDockFailed = "sot-shipyard-error-dock-failed";
    private static readonly LocId ErrorShipNoDock = "sot-shipyard-error-ship-no-dock";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotShipyardConsoleComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<SotShipyardConsoleComponent, SotShipyardRequestMessage>(OnRequest);
        SubscribeLocalEvent<SotShipyardConsoleComponent, SotShipyardVoteMessage>(OnVote);
        SubscribeLocalEvent<SotShipyardConsoleComponent, SotShipyardCancelMessage>(OnCancel);
        SubscribeLocalEvent<DockEvent>(OnDock);
        SubscribeLocalEvent<UndockEvent>(OnUndock);
        SubscribeLocalEvent<SotPurchasedShipComponent, EntityTerminatingEvent>(OnShipTerminating);
        SubscribeLocalEvent<SotFactionComponent, MobStateChangedEvent>(OnFactionMobStateChanged);
        SubscribeLocalEvent<SotFactionComponent, EntParentChangedMessage>(OnFactionParentChanged);

        // Широковещательные события, а не <ActorComponent, ComponentShutdown>: на эту пару уже подписан ActorSystem,
        // а движок разрешает на одну направленную подписку только одну систему (вторая роняет сервер при запуске).
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<PlayerDetachedEvent>(OnPlayerDetached);
    }

    private void OnDock(DockEvent args)
    {
        UpdateConsolesOnGrid(args.GridAUid);
        UpdateConsolesOnGrid(args.GridBUid);
    }

    private void OnUndock(UndockEvent args)
    {
        UpdateConsolesOnGrid(args.GridAUid);
        UpdateConsolesOnGrid(args.GridBUid);
    }

    private void UpdateConsolesOnGrid(EntityUid grid)
    {
        var query = EntityQueryEnumerator<SotShipyardConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (TerminatingOrDeleted(uid) || Transform(uid).GridUid != grid)
                continue;

            UpdateUi(uid, comp);
        }
    }

    private void OnShipTerminating(EntityUid uid, SotPurchasedShipComponent comp, ref EntityTerminatingEvent args)
    {
        var query = EntityQueryEnumerator<SotShipyardConsoleComponent>();
        while (query.MoveNext(out var consoleUid, out var console))
        {
            if (TerminatingOrDeleted(consoleUid) || console.Side != comp.Side)
                continue;

            UpdateUi(consoleUid, console);
        }
    }

    private void OnFactionMobStateChanged(EntityUid uid, SotFactionComponent comp, ref MobStateChangedEvent args)
    {
        if (TerminatingOrDeleted(uid))
            return;

        ScheduleEvaluateForSide(comp.Side);
    }

    private void OnFactionParentChanged(EntityUid uid, SotFactionComponent comp, ref EntParentChangedMessage args)
    {
        if (TerminatingOrDeleted(uid))
            return;

        ScheduleEvaluateForSide(comp.Side);
    }

    /// <summary>Игрок сел в тело члена фракции: число голосующих изменилось, пересчитываем голосование.</summary>
    private void OnPlayerAttached(PlayerAttachedEvent ev)
    {
        ScheduleEvaluateForPlayer(ev.Entity);
    }

    /// <summary>Игрок вышел из тела члена фракции (отключился или перешёл в призрака): число голосующих изменилось.</summary>
    private void OnPlayerDetached(PlayerDetachedEvent ev)
    {
        ScheduleEvaluateForPlayer(ev.Entity);
    }

    private void ScheduleEvaluateForPlayer(EntityUid uid)
    {
        if (!TerminatingOrDeleted(uid) && TryComp<SotFactionComponent>(uid, out var faction))
            ScheduleEvaluateForSide(faction.Side);
    }

    private void ScheduleEvaluateForSide(SotSide side)
    {
        var query = EntityQueryEnumerator<SotShipyardConsoleComponent>();
        while (query.MoveNext(out var consoleUid, out var console))
        {
            if (TerminatingOrDeleted(consoleUid) || console.Side != side)
                continue;

            var uid = consoleUid;
            Timer.Spawn(_timing.TickPeriod, () =>
            {
                if (!TerminatingOrDeleted(uid) && TryComp<SotShipyardConsoleComponent>(uid, out var comp))
                    Evaluate(uid, comp);
            });
        }
    }

    #region UI

    private void OnUiOpened(EntityUid uid, SotShipyardConsoleComponent comp, BoundUIOpenedEvent args)
    {
        UpdateUi(uid, comp, force: true);
    }

    private bool IsInRange(EntityUid console, EntityUid actor)
    {
        return !TerminatingOrDeleted(actor) && _interaction.InRangeUnobstructed(actor, console);
    }

    private void OnRequest(EntityUid uid, SotShipyardConsoleComponent comp, SotShipyardRequestMessage args)
    {
        var actor = args.Actor;

        if (!IsInRange(uid, actor))
            return;

        if (!IsOwnFaction(actor, comp.Side))
        {
            _popup.PopupEntity(Loc.GetString(WrongFactionMessage), uid, actor);
            return;
        }

        if (Validate(uid, comp, args.Action, args.Vessel, args.ShipId) is { } error)
        {
            _popup.PopupEntity(Loc.GetString(error), uid, actor);
            UpdateUi(uid, comp, force: true);
            return;
        }

        if (IsLeader(actor, comp))
        {
            comp.Proposal = null;
            Execute(uid, comp, args.Action, args.Vessel, args.ShipId, actor);
            UpdateUi(uid, comp, force: true);
            return;
        }

        if (comp.Proposal != null)
        {
            _popup.PopupEntity(Loc.GetString(PopupProposalActive), uid, actor);
            return;
        }

        var now = _timing.CurTime;
        var proposal = new SotShipyardProposal
        {
            Action = args.Action,
            Vessel = args.Vessel,
            ShipId = args.ShipId,
            Proposer = actor,
            Created = now,
            Expires = now + comp.ProposalTimeout
        };
        proposal.Voters.Add(actor);
        comp.Proposal = proposal;

        ScheduleProposalCheck(uid, proposal, proposal.Created + comp.MinVoteTime);
        ScheduleProposalCheck(uid, proposal, proposal.Expires);

        Announce(uid, Loc.GetString(SayProposal,
            ("name", Name(actor)),
            ("action", DescribeAction(args.Action, args.Vessel, args.ShipId))));

        Evaluate(uid, comp);
    }

    private void OnVote(EntityUid uid, SotShipyardConsoleComponent comp, SotShipyardVoteMessage args)
    {
        var actor = args.Actor;

        if (comp.Proposal is not { } proposal)
        {
            _popup.PopupEntity(Loc.GetString(PopupNoProposal), uid, actor);
            UpdateUi(uid, comp, force: true);
            return;
        }

        if (!IsInRange(uid, actor) || !GetEligible(uid, comp.Side).Contains(actor))
        {
            _popup.PopupEntity(Loc.GetString(PopupCannotVote), uid, actor);
            return;
        }

        if (!proposal.Voters.Add(actor))
            proposal.Voters.Remove(actor);

        Evaluate(uid, comp);
    }

    private void OnCancel(EntityUid uid, SotShipyardConsoleComponent comp, SotShipyardCancelMessage args)
    {
        var actor = args.Actor;

        if (!IsInRange(uid, actor))
            return;

        if (comp.Proposal is not { } proposal)
            return;

        if (!IsOwnFaction(actor, comp.Side))
        {
            _popup.PopupEntity(Loc.GetString(WrongFactionMessage), uid, actor);
            return;
        }

        if (!IsLeader(actor, comp) && actor != proposal.Proposer)
        {
            _popup.PopupEntity(Loc.GetString(PopupCannotCancel), uid, actor);
            return;
        }

        comp.Proposal = null;
        Announce(uid, Loc.GetString(SayProposalCancelled));
        UpdateUi(uid, comp, force: true);
    }

    private void ScheduleProposalCheck(EntityUid uid, SotShipyardProposal proposal, TimeSpan at)
    {
        var delay = at - _timing.CurTime;
        if (delay < TimeSpan.Zero)
            delay = TimeSpan.Zero;

        Timer.Spawn(delay, () => CheckProposal(uid, proposal, at));
    }

    private void CheckProposal(EntityUid uid, SotShipyardProposal proposal, TimeSpan at)
    {
        if (TerminatingOrDeleted(uid) || !TryComp<SotShipyardConsoleComponent>(uid, out var comp))
            return;

        if (!ReferenceEquals(comp.Proposal, proposal))
            return;

        if (_timing.CurTime < at)
        {
            ScheduleProposalCheck(uid, proposal, at);
            return;
        }

        Evaluate(uid, comp);
    }

    private void UpdateUi(EntityUid uid, SotShipyardConsoleComponent comp, bool force = false)
    {
        var state = BuildState(uid, comp);
        var hashCode = ComputeHash(state);
        if (!force && hashCode == comp.LastUiHash)
            return;

        comp.LastUiHash = hashCode;
        _ui.SetUiState(uid, SotShipyardUiKey.Key, state);
    }

    private static int ComputeHash(SotShipyardBuiState state)
    {
        var hash = new HashCode();
        hash.Add(state.Side);
        hash.Add(state.HasAccount);
        hash.Add(state.Balance);
        hash.Add(state.Dock);
        hash.Add(state.Busy);
        hash.Add(state.SellRate);
        hash.Add(state.RecreateFeeRate);
        hash.Add(state.ProposalAction);
        hash.Add(state.ProposalVessel);
        hash.Add(state.ProposalShipId);
        hash.Add(state.ProposerName);
        hash.Add(state.Votes);
        hash.Add(state.Required);
        hash.Add(state.ProposalExpires);
        hash.Add(state.ProposalReadyAt);

        foreach (var ship in state.Ships)
        {
            hash.Add(ship.ShipId);
            hash.Add(ship.Vessel);
            hash.Add(ship.Price);
            hash.Add(ship.Docked);
        }

        foreach (var id in state.FreeShipIds)
            hash.Add(id);

        foreach (var voter in state.Voters)
            hash.Add(voter.Id);

        return hash.ToHashCode();
    }

    private SotShipyardBuiState BuildState(EntityUid uid, SotShipyardConsoleComponent comp)
    {
        var state = new SotShipyardBuiState
        {
            Side = comp.Side,
            SellRate = comp.SellRate,
            RecreateFeeRate = comp.RecreateFeeRate
        };

        if (TryGetBank(uid, out var station, out var bank) && _cargo.TryGetAccount((station, bank), comp.Account, out var money))
        {
            state.HasAccount = true;
            state.Balance = money;
        }

        DockingComponent? dock;
        state.Dock = TryGetDock(uid, comp, out _, out dock)
            ? dock.DockedWith == null ? SotShipyardDockStatus.Free : SotShipyardDockStatus.Occupied
            : SotShipyardDockStatus.Missing;

        foreach (var (grid, purchased) in GetShips(comp.Side))
        {
            state.Ships.Add(new SotShipyardShipInfo
            {
                ShipId = purchased.ShipId,
                Vessel = purchased.Vessel.Id,
                Price = purchased.Price,
                Docked = dock != null && IsDockedTo(dock, grid)
            });
        }

        state.Ships.Sort((a, b) => string.CompareOrdinal(a.ShipId, b.ShipId));
        state.FreeShipIds = GetFreeShipIds(comp);

        if (comp.Proposal is { } proposal)
        {
            state.ProposalAction = proposal.Action;
            state.ProposalVessel = proposal.Vessel;
            state.ProposalShipId = proposal.ShipId;
            state.ProposerName = Exists(proposal.Proposer) ? Name(proposal.Proposer) : string.Empty;
            state.Votes = proposal.Voters.Count;
            state.Required = RequiredVotes(GetEligible(uid, comp.Side).Count);
            state.ProposalExpires = proposal.Expires;
            state.ProposalReadyAt = proposal.Created + comp.MinVoteTime;
            foreach (var voter in proposal.Voters)
                state.Voters.Add(GetNetEntity(voter));
        }

        return state;
    }

    #endregion

    #region Голосование

    private static int RequiredVotes(int eligible) => Math.Max(1, eligible / 2 + 1);

    private bool IsLeader(EntityUid actor, SotShipyardConsoleComponent comp)
    {
        return _accessReader.FindAccessTags(actor).Contains(comp.LeaderAccess);
    }

    /// <summary>Живые подключённые члены фракции, стоящие на том же гриде, что и консоль.</summary>
    private List<EntityUid> GetEligible(EntityUid console, SotSide side)
    {
        var result = new List<EntityUid>();
        var grid = Transform(console).GridUid;
        if (grid == null)
            return result;

        var query = EntityQueryEnumerator<SotFactionComponent, ActorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var faction, out _, out var xform))
        {
            if (faction.Side != side || xform.GridUid != grid || !_mobState.IsAlive(uid))
                continue;

            result.Add(uid);
        }

        return result;
    }

    /// <summary>
    ///     Сгоревшие предложения снимаются, голоса пересчитываются. Большинство должно продержаться
    ///     не меньше MinVoteTime с создания предложения, только потом действие выполняется.
    /// </summary>
    private void Evaluate(EntityUid uid, SotShipyardConsoleComponent comp)
    {
        if (comp.Proposal is { } proposal)
        {
            var now = _timing.CurTime;
            if (now >= proposal.Expires)
            {
                comp.Proposal = null;
                Announce(uid, Loc.GetString(SayProposalExpired));
            }
            else
            {
                var eligible = GetEligible(uid, comp.Side);
                proposal.Voters.RemoveWhere(v => !eligible.Contains(v));

                if (proposal.Voters.Count >= RequiredVotes(eligible.Count)
                    && now >= proposal.Created + comp.MinVoteTime)
                {
                    comp.Proposal = null;
                    Announce(uid, Loc.GetString(SayProposalPassed));

                    if (Validate(uid, comp, proposal.Action, proposal.Vessel, proposal.ShipId) is { } error)
                        Announce(uid, Loc.GetString(error));
                    else
                        Execute(uid, comp, proposal.Action, proposal.Vessel, proposal.ShipId, proposal.Proposer);
                }
            }
        }

        UpdateUi(uid, comp);
    }

    #endregion

    #region Проверки

    /// <summary>Возвращает ключ локализации причины отказа или null, если действие допустимо.</summary>
    private LocId? Validate(EntityUid console, SotShipyardConsoleComponent comp, SotShipyardAction action, string? vesselId, string? shipId)
    {
        if (!TryGetBank(console, out var station, out var bank)
            || !_cargo.TryGetAccount((station, bank), comp.Account, out var balance))
        {
            return ErrorNoAccount;
        }

        if (!TryGetDock(console, comp, out _, out var dock))
            return ErrorNoDock;

        switch (action)
        {
            case SotShipyardAction.Buy:
            {
                if (vesselId == null
                    || !_proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel)
                    || vessel.Side != comp.Side)
                {
                    return ErrorNoVessel;
                }

                if (shipId == null || !GetFreeShipIds(comp).Contains(shipId))
                    return ErrorBadId;

                if (dock.DockedWith != null)
                    return ErrorDockOccupied;

                if (balance < vessel.Price)
                    return ErrorNoFunds;

                return null;
            }

            case SotShipyardAction.Sell:
            case SotShipyardAction.Recreate:
            {
                if (shipId == null || !TryGetShip(comp.Side, shipId, out var ship, out var purchased))
                    return ErrorNoShip;

                if (GetShipBlocker(ship) is { } blocker)
                    return blocker;

                if (action == SotShipyardAction.Recreate)
                {
                    if (!IsDockedTo(dock, ship))
                        return ErrorShipAway;

                    if (!_proto.HasIndex<SotVesselPrototype>(purchased.Vessel))
                        return ErrorNoVessel;

                    if (balance < RecreateFee(comp, purchased.Price))
                        return ErrorNoFunds;
                }

                return null;
            }
        }

        return null;
    }

    /// <summary>Что мешает продать или пересоздать корабль: живые существа на борту, бой или прыжок.</summary>
    private LocId? GetShipBlocker(EntityUid ship)
    {
        if (HasComp<FTLComponent>(ship) || _round.IsHeld(ship) || _rule.IsGridInActiveBattle(ship))
            return ErrorShipBusy;

        var query = EntityQueryEnumerator<MobStateComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var mob, out var xform))
        {
            if (xform.GridUid == ship && !_mobState.IsDead(uid, mob))
                return ErrorCrewAboard;
        }

        return null;
    }

    private static int RecreateFee(SotShipyardConsoleComponent comp, int price)
    {
        return (int) Math.Ceiling(price * comp.RecreateFeeRate);
    }

    #endregion

    #region Действия

    private void Execute(
        EntityUid console,
        SotShipyardConsoleComponent comp,
        SotShipyardAction action,
        string? vesselId,
        string? shipId,
        EntityUid actor)
    {
        if (shipId == null)
            return;

        switch (action)
        {
            case SotShipyardAction.Buy:
                if (vesselId != null && _proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel))
                    Buy(console, comp, vessel, shipId, actor);
                break;
            case SotShipyardAction.Recreate:
                Recreate(console, comp, shipId, actor);
                break;
            case SotShipyardAction.Sell:
                Sell(console, comp, shipId, actor);
                break;
        }
    }

    private void Buy(EntityUid console, SotShipyardConsoleComponent comp, SotVesselPrototype vessel, string shipId, EntityUid actor)
    {
        if (!TryChangeBalance(console, comp, -vessel.Price))
        {
            Announce(console, Loc.GetString(ErrorNoFunds));
            return;
        }

        if (SpawnAndDock(console, comp, vessel, shipId, out var error) is null)
        {
            if (!TryChangeBalance(console, comp, vessel.Price))
                Log.Error($"SoT: не удалось вернуть {vessel.Price} за не купленный корабль {vessel.ID}");
            Announce(console, Loc.GetString(error));
            return;
        }

        _adminLogger.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} bought SoT ship {vessel.ID} as {shipId} for {vessel.Price} ({comp.Side})");

        Announce(console, Loc.GetString(SayBought,
            ("vessel", Loc.GetString(vessel.Name)),
            ("id", shipId),
            ("price", vessel.Price)));
    }

    private void Sell(EntityUid console, SotShipyardConsoleComponent comp, string shipId, EntityUid actor)
    {
        if (!TryGetShip(comp.Side, shipId, out var ship, out var purchased))
            return;

        var refund = (int) (purchased.Price * comp.SellRate);
        var vessel = purchased.Vessel;

        if (!TryChangeBalance(console, comp, refund))
        {
            Announce(console, Loc.GetString(ErrorNoAccount));
            return;
        }

        _docking.UndockDocks(ship);
        Del(ship);

        _adminLogger.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} sold SoT ship {vessel} ({shipId}) for {refund} ({comp.Side})");

        Announce(console, Loc.GetString(SaySold, ("id", shipId), ("price", refund)));
    }

    private void Recreate(EntityUid console, SotShipyardConsoleComponent comp, string shipId, EntityUid actor)
    {
        if (!TryGetShip(comp.Side, shipId, out var ship, out var purchased))
            return;

        var fee = RecreateFee(comp, purchased.Price);
        if (!TryChangeBalance(console, comp, -fee))
        {
            Announce(console, Loc.GetString(ErrorNoFunds));
            return;
        }

        var vesselId = purchased.Vessel;
        var price = purchased.Price;

        _docking.UndockDocks(ship);
        Del(ship);

        Announce(console, Loc.GetString(SayRecreating, ("id", shipId), ("price", fee)));

        if (!_proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel)
            || SpawnAndDock(console, comp, vessel, shipId, out var error) is null)
        {
            var refund = fee + price;
            if (!TryChangeBalance(console, comp, refund))
                Log.Error($"SoT: не удалось вернуть {refund} за не пересозданный корабль {vesselId} ({shipId})");
            Announce(console, Loc.GetString(SayRecreateFailed, ("price", refund)));
            Log.Error($"SoT: не удалось пересоздать корабль {vesselId} ({shipId})");
            return;
        }

        _adminLogger.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} recreated SoT ship {vessel.ID} ({shipId}) for {fee} ({comp.Side})");

        Announce(console, Loc.GetString(SayRecreated,
            ("vessel", Loc.GetString(vessel.Name)),
            ("id", shipId)));
    }

    #endregion

    #region Корабли и док

    /// <summary>
    ///     Грузит корабль на скрытую карту и стыкует его со шлюзом верфи. При неудаче грид удаляется.
    /// </summary>
    /// <returns>Грид корабля или null (тогда в error ключ локализации причины).</returns>
    private EntityUid? SpawnAndDock(EntityUid console, SotShipyardConsoleComponent comp, SotVesselPrototype vessel, string shipId, out LocId error)
    {
        error = ErrorLoadFailed;

        if (!TryGetDock(console, comp, out var dockUid, out var dock) || Transform(console).GridUid is not { } baseGrid)
        {
            error = ErrorNoDock;
            return null;
        }

        if (dock.DockedWith != null)
        {
            error = ErrorDockOccupied;
            return null;
        }

        _map.CreateMap(out var mapId);
        if (!_mapLoader.TryLoadGrid(mapId, vessel.ShuttlePath, out var loaded))
        {
            Log.Error($"SoT: не удалось загрузить корабль {vessel.ID} из {vessel.ShuttlePath}");
            _map.DeleteMap(mapId);
            return null;
        }

        var grid = loaded.Value.Owner;

        if (!HasComp<ShuttleComponent>(grid))
        {
            Log.Error($"SoT: у корабля {vessel.ID} нет компонента Shuttle");
            _map.DeleteMap(mapId);
            return null;
        }

        var shuttleDocks = _docking.GetDocks(grid);
        if (shuttleDocks.Count == 0)
        {
            Log.Error($"SoT: на корабле {vessel.ID} нет ни одного стыковочного шлюза (нужен AirlockShuttle на краю корпуса)");
            error = ErrorShipNoDock;
            _map.DeleteMap(mapId);
            return null;
        }

        DockingConfig? config = null;
        foreach (var shuttleDock in shuttleDocks)
        {
            config = _docking.GetDockingConfig(grid, baseGrid, shuttleDock.Owner, shuttleDock.Comp, dockUid, dock);
            if (config != null)
                break;
        }

        if (config == null)
        {
            var dockXform = Transform(dockUid);
            var shipDocksInfo = string.Join(", ", shuttleDocks.Select(d => $"{ToPrettyString(d.Owner)} закреплён={Transform(d.Owner).Anchored}"));
            Log.Error($"SoT: корабль {vessel.ID} не стыкуется со шлюзом верфи {ToPrettyString(dockUid)} " +
                      $"(закреплён={dockXform.Anchored}, поворот={dockXform.LocalRotation}, занят={dock.Docked}). " +
                      $"Шлюзы корабля: {shipDocksInfo}. Размер корпуса: {loaded.Value.Comp.LocalAABB.Size}. " +
                      "Если все шлюзы закреплены, значит корпус при стыковке задел бы тайлы базы: освободите место по всей ширине и длине корабля.");
            error = ErrorDockFailed;
            _map.DeleteMap(mapId);
            return null;
        }

        _shuttle.FTLDock((grid, Transform(grid)), config);

        if (dock.DockedWith == null)
        {
            error = ErrorDockFailed;
            Del(grid);
            _map.DeleteMap(mapId);
            return null;
        }

        _map.DeleteMap(mapId);

        var linked = false;
        var links = EntityQueryEnumerator<ShuttleLinkComponent, TransformComponent>();
        while (links.MoveNext(out var linkUid, out var link, out var linkXform))
        {
            if (linkUid != grid && linkXform.GridUid != grid)
                continue;

            link.Id = shipId;
            linked = true;
        }

        if (!linked)
            Log.Warning($"SoT: на корабле {vessel.ID} нет ShuttleLink (песочных часов), бой не найдёт его по ID {shipId}");

        var purchased = EnsureComp<SotPurchasedShipComponent>(grid);
        purchased.Side = comp.Side;
        purchased.ShipId = shipId;
        purchased.Vessel = vessel.ID;
        purchased.Price = vessel.Price;

        return grid;
    }

    /// <summary>Шлюз верфи своей стороны на том же гриде, что и консоль.</summary>
    private bool TryGetDock(
        EntityUid console,
        SotShipyardConsoleComponent comp,
        out EntityUid dockUid,
        [NotNullWhen(true)] out DockingComponent? dock)
    {
        var grid = Transform(console).GridUid;
        if (grid == null)
        {
            dockUid = default;
            dock = null;
            return false;
        }

        var query = EntityQueryEnumerator<SotShipyardDockComponent, DockingComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var marker, out var docking, out var xform))
        {
            if (marker.Side != comp.Side || xform.GridUid != grid)
                continue;

            dockUid = uid;
            dock = docking;
            return true;
        }

        dockUid = default;
        dock = null;
        return false;
    }

    private bool IsDockedTo(DockingComponent dock, EntityUid shipGrid)
    {
        return dock.DockedWith is { } other && Transform(other).GridUid == shipGrid;
    }

    /// <summary>Все существующие купленные корабли фракции (метка SotPurchasedShip).</summary>
    private List<(EntityUid Grid, SotPurchasedShipComponent Ship)> GetShips(SotSide side)
    {
        var result = new List<(EntityUid Grid, SotPurchasedShipComponent Ship)>();
        var query = EntityQueryEnumerator<SotPurchasedShipComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Side != side || TerminatingOrDeleted(uid) || EntityManager.IsQueuedForDeletion(uid))
                continue;

            result.Add((uid, comp));
        }

        return result;
    }

    private bool TryGetShip(SotSide side, string shipId, out EntityUid grid, [NotNullWhen(true)] out SotPurchasedShipComponent? purchased)
    {
        foreach (var (uid, ship) in GetShips(side))
        {
            if (ship.ShipId != shipId)
                continue;

            grid = uid;
            purchased = ship;
            return true;
        }

        grid = default;
        purchased = null;
        return false;
    }

    /// <summary>ID из пула фракции, которые не заняты ни одним кораблём (ни купленным, ни стоящим на карте).</summary>
    private List<string> GetFreeShipIds(SotShipyardConsoleComponent comp)
    {
        var used = new HashSet<string>();
        foreach (var (_, ship) in GetShips(comp.Side))
            used.Add(ship.ShipId);

        var free = new List<string>();
        foreach (var id in comp.ShipIds)
        {
            if (!used.Contains(id) && !_links.TryGetShuttle(id, out _))
                free.Add(id);
        }

        return free;
    }

    #endregion

    #region Счёт

    /// <summary>Станция консоли и её банк. Счёт берётся со станции, на которой стоит консоль верфи.</summary>
    private bool TryGetBank(
        EntityUid console,
        out EntityUid station,
        [NotNullWhen(true)] out StationBankAccountComponent? bank)
    {
        station = default;
        bank = null;

        if (_station.GetOwningStation(console) is not { } owner || !TryComp(owner, out bank))
            return false;

        station = owner;
        return true;
    }

    /// <summary>Меняет баланс счёта фракции (отрицательное значение списывает). false, если нет счёта или денег.</summary>
    private bool TryChangeBalance(EntityUid console, SotShipyardConsoleComponent comp, int delta)
    {
        if (!TryGetBank(console, out var station, out var bank)
            || !_cargo.TryGetAccount((station, bank), comp.Account, out var balance))
        {
            return false;
        }

        if (balance + delta < 0)
            return false;

        return _cargo.TryAdjustBankAccount((station, bank), comp.Account, delta);
    }

    #endregion

    private string DescribeAction(SotShipyardAction action, string? vesselId, string? shipId)
    {
        var id = shipId ?? string.Empty;
        switch (action)
        {
            case SotShipyardAction.Buy when vesselId != null && _proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel):
                return Loc.GetString(ActionBuy, ("vessel", Loc.GetString(vessel.Name)), ("id", id));
            case SotShipyardAction.Recreate:
                return Loc.GetString(ActionRecreate, ("id", id));
            case SotShipyardAction.Sell:
                return Loc.GetString(ActionSell, ("id", id));
            default:
                return string.Empty;
        }
    }

    /// <summary>Консоль говорит в местный чат (как песочные часы).</summary>
    private void Announce(EntityUid uid, string message)
    {
        _chat.TrySendInGameICMessage(
            uid,
            message,
            InGameICChatType.Speak,
            hideChat: false,
            hideLog: true,
            checkRadioPrefix: false,
            ignoreActionBlocker: true);
    }
}

// Работа выполнена Claude (Anthropic).

using Content.Server._Aquila.EventContent.Atlas739.Components;
using Content.Server._Aquila.EventContent.Atlas739.Events;
using Content.Server._Aquila.EventContent.Atlas739.Types;
using Content.Server.Chat.Systems;
using Content.Server.Destructible;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Rules;
using Content.Server.RoundEnd;
using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared.Damage.Components;
using Content.Shared.Destructible;
using Content.Shared.FixedPoint;
using Content.Shared.GameTicking.Components;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Учёт битв SoT: кто с кем воюет, автоматическое завершение битвы при уничтожении часов,
///     принудительное завершение, завершение раунда и итоговая статистика.
/// </summary>
public sealed class SotRuleSystem : GameRuleSystem<SotRuleComponent>
{
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly DestructibleSystem _destructible = default!;
    [Dependency] private readonly RoundEndSystem _roundEnd = default!;
    [Dependency] private readonly SotPayoutSystem _payout = default!;
    [Dependency] private readonly ShuttleLinkSystem _shuttleLink = default!;

    private static readonly LocId AnnouncementSender = "sot-announcement-sender";
    private static readonly LocId SideAthenaName = "sot-side-athena";
    private static readonly LocId SideReapersName = "sot-side-reapers";
    private static readonly LocId SideUnknownName = "sot-side-unknown";
    private static readonly LocId ReasonDestroyed = "sot-battle-reason-destroyed";
    private static readonly LocId ReasonForced = "sot-battle-reason-forced";
    private static readonly LocId ReasonRoundEnd = "sot-battle-reason-round-end";
    private static readonly LocId BattleEndWin = "sot-battle-end-win";
    private static readonly LocId BattleEndDraw = "sot-battle-end-draw";
    private static readonly LocId RoundEndHeader = "sot-round-end-header";
    private static readonly LocId RoundEndNoBattles = "sot-round-end-no-battles";
    private static readonly LocId RoundEndBattle = "sot-round-end-battle";
    private static readonly LocId RoundEndResultWin = "sot-round-end-result-win";
    private static readonly LocId RoundEndResultDraw = "sot-round-end-result-draw";
    private static readonly LocId RoundEndResultInterrupted = "sot-round-end-result-interrupted";
    private static readonly LocId RoundEndTotals = "sot-round-end-totals";
    private static readonly LocId RoundEndWinner = "sot-round-end-winner";
    private static readonly LocId RoundEndWinnerNone = "sot-round-end-winner-none";
    private static readonly LocId ErrorNotActive = "sot-rule-error-not-active";
    private static readonly LocId ErrorNotActiveShort = "sot-rule-error-not-active-short";
    private static readonly LocId ErrorRoundNotRunning = "sot-rule-error-round-not-running";
    private static readonly LocId ErrorHourglassNotFound = "sot-rule-error-hourglass-not-found";
    private static readonly LocId ErrorSameSide = "sot-rule-error-same-side";
    private static readonly LocId ErrorAlreadyInBattle = "sot-rule-error-already-in-battle";
    private static readonly LocId ErrorBattleNotFound = "sot-rule-error-battle-not-found";
    private static readonly LocId ErrorInvalidWinner = "sot-rule-error-invalid-winner";
    private static readonly LocId ErrorNegativeCoefficient = "sot-rule-error-negative-coefficient";

    private const string DrawArgument = "draw";
    private const string DurationFormat = @"hh\:mm\:ss";
    private const float HealthTieEpsilon = 0.001f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotHourglassComponent, DestructionEventArgs>(OnHourglassDestroyed);
    }

    #region Lookup

    private bool TryGetActiveRule(out Entity<SotRuleComponent> rule)
    {
        var query = EntityQueryEnumerator<SotRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var uid, out var comp, out var gameRule))
        {
            if (!GameTicker.IsGameRuleActive(uid, gameRule))
                continue;

            rule = new Entity<SotRuleComponent>(uid, comp);
            return true;
        }

        rule = default;
        return false;
    }

    /// <summary>Ищет живые песочные часы по ID привязки (часы, которые уже уничтожаются, пропускаются).</summary>
    private bool TryFindHourglass(string id, out EntityUid uid, out SotSide side)
    {
        var query = EntityQueryEnumerator<ShuttleLinkComponent, SotHourglassComponent>();
        while (query.MoveNext(out var ent, out var link, out var hourglass))
        {
            if (link.Id != id || TerminatingOrDeleted(ent))
                continue;

            uid = ent;
            side = hourglass.Side;
            return true;
        }

        uid = default;
        side = default;
        return false;
    }

    private static SotBattle? FindActiveBattle(SotRuleComponent rule, string id)
    {
        foreach (var battle in rule.Battles)
        {
            if (battle.Status == SotBattleStatus.Active && battle.Involves(id))
                return battle;
        }

        return null;
    }

    /// <summary>Участвуют ли часы с этим ID в идущей битве.</summary>
    public bool IsInActiveBattle(string id)
    {
        return TryGetActiveRule(out var rule) && FindActiveBattle(rule.Comp, id) != null;
    }

    /// <summary>
    ///     Участвует ли шаттл (грид) в какой-либо идущей битве. Участники битвы определяются по ID привязки их
    ///     часов (ShuttleLink), а шаттл участника - грид, на котором стоят эти часы (см. ShuttleLinkSystem.TryGetShuttle).
    ///     Битва, которая закончилась (любым способом), сюда уже не попадает, поэтому шаттлы только что
    ///     завершённой битвы перестают считаться боевыми сразу, а шаттлы других идущих битв остаются.
    ///     Нужна судовым платформам воскрешения (SotRespawnSystem).
    /// </summary>
    public bool IsGridInActiveBattle(EntityUid grid)
    {
        if (!TryGetActiveRule(out var rule))
            return false;

        foreach (var battle in rule.Comp.Battles)
        {
            if (battle.Status != SotBattleStatus.Active)
                continue;

            if (IsShuttleOf(battle.IdA, grid) || IsShuttleOf(battle.IdB, grid))
                return true;
        }

        return false;
    }

    private bool IsShuttleOf(string id, EntityUid grid)
    {
        return _shuttleLink.TryGetShuttle(id, out var shuttle) && shuttle == grid;
    }

    #endregion

    #region Battle start

    /// <summary>
    ///     Проверяет участников и записывает новую битву. Вызывать до перемещения шаттлов:
    ///     если вернулось false, ничего менять не нужно.
    /// </summary>
    public bool TryBeginBattle(string id1, string id2, out int number, out string error)
    {
        number = 0;
        error = string.Empty;

        if (!TryGetActiveRule(out var rule))
        {
            error = Loc.GetString(ErrorNotActive);
            return false;
        }

        if (GameTicker.RunLevel != GameRunLevel.InRound)
        {
            error = Loc.GetString(ErrorRoundNotRunning);
            return false;
        }

        if (!TryFindHourglass(id1, out _, out var side1))
        {
            error = Loc.GetString(ErrorHourglassNotFound, ("id", id1));
            return false;
        }

        if (!TryFindHourglass(id2, out _, out var side2))
        {
            error = Loc.GetString(ErrorHourglassNotFound, ("id", id2));
            return false;
        }

        if (rule.Comp.RequireDifferentSides && side1 == side2)
        {
            error = Loc.GetString(ErrorSameSide, ("id1", id1), ("id2", id2), ("side", SideName(side1)));
            return false;
        }

        foreach (var id in new[] { id1, id2 })
        {
            if (FindActiveBattle(rule.Comp, id) is { } active)
            {
                error = Loc.GetString(ErrorAlreadyInBattle, ("id", id), ("number", active.Number));
                return false;
            }
        }

        var battle = new SotBattle
        {
            Number = rule.Comp.NextBattleNumber++,
            IdA = id1,
            IdB = id2,
            SideA = side1,
            SideB = side2,
            StartTime = GameTicker.RoundDuration()
        };

        rule.Comp.Battles.Add(battle);
        number = battle.Number;

        // SoT speakers and other systems react to the battle start.
        RaiseLocalEvent(new SotBattleStartedEvent(battle.Number, id1, id2));
        return true;
    }

    #endregion

    #region Battle end

    private void OnHourglassDestroyed(Entity<SotHourglassComponent> ent, ref DestructionEventArgs args)
    {
        if (GameTicker.RunLevel != GameRunLevel.InRound)
            return;

        if (!TryComp<ShuttleLinkComponent>(ent.Owner, out var link))
            return;

        if (!TryGetActiveRule(out var rule))
            return;

        // An hourglass destroyed outside a battle does not count towards the statistics.
        if (FindActiveBattle(rule.Comp, link.Id) is not { } battle)
            return;

        // If both hourglasses fall in one explosion, the side whose hourglass breaks later wins:
        // the first event closes the battle, the second no longer finds an active battle.
        FinishBattle(rule, battle, battle.OpponentOf(link.Id), SotBattleEndReason.HourglassDestroyed);
    }

    /// <summary>
    ///     Принудительно завершает битву, в которой участвуют часы <paramref name="participantId"/>.
    ///     winnerArg: null - победитель по состоянию часов (больше целой прочности), "draw" - ничья,
    ///     либо ID победителя (один из двух участников).
    /// </summary>
    public bool TryEndBattle(string participantId, string? winnerArg, out SotBattle? battle, out string error)
    {
        battle = null;
        error = string.Empty;

        if (!TryGetActiveRule(out var rule))
        {
            error = Loc.GetString(ErrorNotActiveShort);
            return false;
        }

        if (FindActiveBattle(rule.Comp, participantId) is not { } found)
        {
            error = Loc.GetString(ErrorBattleNotFound, ("id", participantId));
            return false;
        }

        string? winner;
        if (winnerArg == null)
        {
            winner = DetermineWinnerByHealth(found);
        }
        else if (winnerArg.Equals(DrawArgument, StringComparison.OrdinalIgnoreCase))
        {
            winner = null;
        }
        else if (found.Involves(winnerArg))
        {
            winner = winnerArg;
        }
        else
        {
            error = Loc.GetString(ErrorInvalidWinner, ("idA", found.IdA), ("idB", found.IdB));
            return false;
        }

        FinishBattle(rule, found, winner, SotBattleEndReason.Forced);
        battle = found;
        return true;
    }

    private void FinishBattle(Entity<SotRuleComponent> rule, SotBattle battle, string? winnerId, SotBattleEndReason reason)
    {
        battle.Status = SotBattleStatus.Finished;
        battle.Reason = reason;
        battle.WinnerId = winnerId;
        battle.WinnerSide = winnerId == null ? null : (winnerId == battle.IdA ? battle.SideA : battle.SideB);
        battle.EndTime = GameTicker.RoundDuration();

        var ended = new SotBattleEndedEvent(battle.Number, battle.WinnerId, reason);
        RaiseLocalEvent(ref ended);

        // Payouts to participants' personal accounts (winners and losers, amounts with coefficients).
        PayBattle(rule.Comp, battle);

        var sender = Loc.GetString(AnnouncementSender);
        var reasonText = Loc.GetString(ReasonKey(reason));

        if (winnerId == null || battle.WinnerSide is not { } winnerSide)
        {
            _chat.DispatchGlobalAnnouncement(
                Loc.GetString(BattleEndDraw, ("number", battle.Number), ("reason", reasonText)),
                sender,
                colorOverride: Color.Gold);
            return;
        }

        _chat.DispatchGlobalAnnouncement(
            Loc.GetString(BattleEndWin,
                ("number", battle.Number),
                ("side", SideName(winnerSide)),
                ("id", winnerId),
                ("reason", reasonText)),
            sender,
            colorOverride: winnerSide == SotSide.Athena ? Color.Blue : Color.Red);
    }

    /// <summary>Побеждает тот, чьи часы целее. Почти равная прочность - ничья (null).</summary>
    private string? DetermineWinnerByHealth(SotBattle battle)
    {
        var hpA = GetHealthFraction(battle.IdA);
        var hpB = GetHealthFraction(battle.IdB);

        if (hpA == null && hpB == null)
            return null;
        if (hpA == null)
            return battle.IdB;
        if (hpB == null)
            return battle.IdA;

        if (Math.Abs(hpA.Value - hpB.Value) < HealthTieEpsilon)
            return null;

        return hpA.Value > hpB.Value ? battle.IdA : battle.IdB;
    }

    /// <summary>Доля оставшейся прочности часов: 1 - целые, 0 - на грани разрушения. null, если часов нет.</summary>
    private float? GetHealthFraction(string id)
    {
        if (!TryFindHourglass(id, out var uid, out _))
            return null;

        if (!TryComp<DamageableComponent>(uid, out var damageable))
            return 1f;

        if (!TryComp<DestructibleComponent>(uid, out var destructible))
            return 1f;

        var threshold = _destructible.DestroyedAt(uid, destructible);
        if (threshold <= FixedPoint2.Zero || threshold == FixedPoint2.MaxValue)
            return 1f;

        return 1f - Math.Clamp(damageable.TotalDamage.Float() / threshold.Float(), 0f, 1f);
    }

    #endregion

    #region Payouts

    private void PayBattle(SotRuleComponent rule, SotBattle battle)
    {
        if (!rule.PayoutEnabled)
            return;

        _payout.PayBattle(
            battle,
            Scale(rule.WinnerPayout, rule.WinnerCoefficient),
            Scale(rule.LoserPayout, rule.LoserCoefficient),
            rule.DrawPayout);
    }

    private static int Scale(int amount, float coefficient)
    {
        return (int) Math.Round(amount * Math.Max(0f, coefficient), MidpointRounding.AwayFromZero);
    }

    /// <summary>Текущие настройки выплат активного правила SoT.</summary>
    public bool TryGetPayoutSettings(out SotPayoutSettings settings)
    {
        if (!TryGetActiveRule(out var rule))
        {
            settings = default;
            return false;
        }

        var c = rule.Comp;
        settings = new SotPayoutSettings(c.PayoutEnabled, c.WinnerPayout, c.LoserPayout, c.DrawPayout,
            c.WinnerCoefficient, c.LoserCoefficient);
        return true;
    }

    /// <summary>Меняет коэффициенты выплат на оставшиеся битвы раунда. loser == null - не менять.</summary>
    public bool TrySetPayoutCoefficients(float winner, float? loser, out string error)
    {
        error = string.Empty;

        if (!TryGetActiveRule(out var rule))
        {
            error = Loc.GetString(ErrorNotActiveShort);
            return false;
        }

        if (winner < 0f || loser < 0f)
        {
            error = Loc.GetString(ErrorNegativeCoefficient);
            return false;
        }

        rule.Comp.WinnerCoefficient = winner;
        if (loser is { } l)
            rule.Comp.LoserCoefficient = l;

        return true;
    }

    #endregion

    #region Round end

    /// <summary>
    ///     Завершает раунд. Идущие битвы помечаются как прерванные и попадают в итоги вместе с остальными.
    /// </summary>
    public bool TryEndRound(TimeSpan? delay, out string error)
    {
        error = string.Empty;

        if (!TryGetActiveRule(out var rule))
        {
            error = Loc.GetString(ErrorNotActiveShort);
            return false;
        }

        if (GameTicker.RunLevel != GameRunLevel.InRound)
        {
            error = Loc.GetString(ErrorRoundNotRunning);
            return false;
        }

        foreach (var battle in rule.Comp.Battles)
        {
            if (battle.Status != SotBattleStatus.Active)
                continue;

            battle.Status = SotBattleStatus.Interrupted;
            battle.Reason = SotBattleEndReason.RoundEnded;
            battle.EndTime = GameTicker.RoundDuration();

            var ended = new SotBattleEndedEvent(battle.Number, battle.WinnerId, SotBattleEndReason.RoundEnded);
            RaiseLocalEvent(ref ended);
        }

        _roundEnd.EndRound(delay ?? rule.Comp.RestartDelay);
        return true;
    }

    protected override void AppendRoundEndText(
        EntityUid uid,
        SotRuleComponent component,
        GameRuleComponent gameRule,
        ref RoundEndTextAppendEvent args)
    {
        base.AppendRoundEndText(uid, component, gameRule, ref args);

        args.AddLine(Loc.GetString(RoundEndHeader));

        if (component.Battles.Count == 0)
        {
            args.AddLine(Loc.GetString(RoundEndNoBattles));
            args.AddLine("");
            return;
        }

        var athenaWins = 0;
        var reapersWins = 0;
        var draws = 0;
        var interrupted = 0;

        foreach (var battle in component.Battles)
        {
            // The round may end without sotroundend: the battle is still marked as active.
            var isActive = battle.Status == SotBattleStatus.Active;
            var status = isActive ? SotBattleStatus.Interrupted : battle.Status;
            var reason = isActive ? SotBattleEndReason.RoundEnded : battle.Reason ?? SotBattleEndReason.RoundEnded;
            var end = isActive ? GameTicker.RoundDuration() : battle.EndTime;

            string result;
            if (status == SotBattleStatus.Interrupted)
            {
                interrupted++;
                result = Loc.GetString(RoundEndResultInterrupted, ("reason", Loc.GetString(ReasonKey(reason))));
            }
            else if (battle.WinnerId == null || battle.WinnerSide is not { } winnerSide)
            {
                draws++;
                result = Loc.GetString(RoundEndResultDraw, ("reason", Loc.GetString(ReasonKey(reason))));
            }
            else
            {
                if (winnerSide == SotSide.Athena)
                    athenaWins++;
                else
                    reapersWins++;

                result = Loc.GetString(RoundEndResultWin,
                    ("side", SideName(winnerSide)),
                    ("id", battle.WinnerId),
                    ("reason", Loc.GetString(ReasonKey(reason))));
            }

            args.AddLine(Loc.GetString(RoundEndBattle,
                ("number", battle.Number),
                ("sideA", SideName(battle.SideA)),
                ("idA", battle.IdA),
                ("sideB", SideName(battle.SideB)),
                ("idB", battle.IdB),
                ("result", result),
                ("duration", (end - battle.StartTime).ToString(DurationFormat))));
        }

        args.AddLine(Loc.GetString(RoundEndTotals,
            ("athena", athenaWins),
            ("reapers", reapersWins),
            ("draws", draws),
            ("interrupted", interrupted)));

        if (athenaWins > reapersWins)
            args.AddLine(Loc.GetString(RoundEndWinner, ("side", SideName(SotSide.Athena))));
        else if (reapersWins > athenaWins)
            args.AddLine(Loc.GetString(RoundEndWinner, ("side", SideName(SotSide.Reapers))));
        else
            args.AddLine(Loc.GetString(RoundEndWinnerNone));

        args.AddLine("");
    }

    #endregion

    #region Utilities

    private string SideName(SotSide side)
    {
        return Loc.GetString(SideKey(side));
    }

    private static LocId SideKey(SotSide side)
    {
        return side switch
        {
            SotSide.Athena => SideAthenaName,
            SotSide.Reapers => SideReapersName,
            _ => SideUnknownName
        };
    }

    private static LocId ReasonKey(SotBattleEndReason reason)
    {
        return reason switch
        {
            SotBattleEndReason.HourglassDestroyed => ReasonDestroyed,
            SotBattleEndReason.Forced => ReasonForced,
            _ => ReasonRoundEnd
        };
    }

    #endregion
}

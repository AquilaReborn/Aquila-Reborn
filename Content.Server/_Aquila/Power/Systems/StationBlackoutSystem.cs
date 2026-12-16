using Content.Server._Aquila.Power.Components;
using Content.Server.Chat.Systems;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Power.NodeGroups;
using Content.Server.Station.Components;
using Content.Server.Station.Systems;
using Content.Shared.Station.Components;
using Robust.Shared.Audio;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Power.Systems;

/// <summary>
/// Управляет блэкаутом станции: отключает энергосети, оповещает игроков и восстанавливает питание.
/// </summary>
public sealed class StationBlackoutSystem : EntitySystem
{
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly PowerNetSystem _powerNet = default!;
    [Dependency] private readonly StationSystem _station = default!;

    private static readonly LocId AnnouncementStart = "station-blackout-announcement-start";
    private static readonly LocId AnnouncementContinue = "station-blackout-announcement-continue";
    private static readonly LocId DurationSeconds = "station-blackout-duration-seconds";

    /// <summary>
    /// Подписывает систему на синхронизацию энергосетей и переключение автоматов.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NetworkBatteryPreSync>(OnPreSync);
        SubscribeLocalEvent<ApcComponent, ApcToggleMainBreakerAttemptEvent>(OnApcToggleAttempt);
        SubscribeLocalEvent<StationBlackoutComponent, ComponentShutdown>(OnShutdown);
    }

    /// <summary>
    /// Завершает истёкшие блэкауты станций.
    /// </summary>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<StationBlackoutComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now >= comp.EndTime)
                RemCompDeferred<StationBlackoutComponent>(uid);
        }
    }

    /// <summary>
    /// Запускает блэкаут станции или задаёт новый срок уже активного.
    /// </summary>
    /// <param name="station">Сущность станции.</param>
    /// <param name="duration">Длительность блэкаута.</param>
    /// <param name="data">Компонент данных станции.</param>
    /// <returns><see langword="true"/>, если блэкаут установлен.</returns>
    public bool TryStartBlackout(EntityUid station, TimeSpan duration, StationDataComponent? data = null)
    {
        if (!Resolve(station, ref data, false))
            return false;

        if (duration <= TimeSpan.Zero)
            return false;

        var now = _timing.CurTime;
        var comp = EnsureComp<StationBlackoutComponent>(station);

        if (IsBlackoutActive(comp, now))
        {
            comp.EndTime = now + duration;
            AnnounceContinue(station, duration);
            return true;
        }

        comp.StartTime = now + comp.WarningTime;
        comp.EndTime = comp.StartTime + duration;
        AnnounceStart(station, data, comp.SirenSound, duration, comp.WarningTime);

        return true;
    }

    /// <summary>
    /// Проверяет, активен ли блэкаут станции.
    /// </summary>
    /// <param name="station">Сущность станции.</param>
    /// <param name="data">Компонент данных станции.</param>
    /// <returns><see langword="true"/>, если блэкаут активен.</returns>
    public bool HasBlackout(EntityUid station, StationDataComponent? data = null)
    {
        if (!Resolve(station, ref data, false))
            return false;

        return TryComp<StationBlackoutComponent>(station, out var comp)
               && IsBlackoutActive(comp, _timing.CurTime);
    }

    /// <summary>
    /// Досрочно завершает блэкаут станции.
    /// </summary>
    /// <param name="station">Сущность станции.</param>
    /// <param name="data">Компонент данных станции.</param>
    /// <returns><see langword="true"/>, если блэкаут был активен и завершён.</returns>
    public bool TryStopBlackout(EntityUid station, StationDataComponent? data = null)
    {
        if (!Resolve(station, ref data, false))
            return false;

        if (!TryComp<StationBlackoutComponent>(station, out var comp)
            || comp.EndTime <= _timing.CurTime)
            return false;

        RemComp<StationBlackoutComponent>(station);
        return true;
    }

    private void OnPreSync(NetworkBatteryPreSync ev)
    {
        _powerNet.ClearNetworkBlackouts();

        var hasActive = false;
        var activeQuery = EntityQueryEnumerator<StationBlackoutComponent>();
        while (activeQuery.MoveNext(out _, out var comp))
        {
            if (!IsBlackoutActive(comp, _timing.CurTime))
                continue;

            hasActive = true;
            break;
        }

        if (!hasActive)
            return;

        var supplierQuery = EntityQueryEnumerator<PowerSupplierComponent, TransformComponent>();
        while (supplierQuery.MoveNext(out _, out var supplier, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(supplier.Net);
        }

        var consumerQuery = EntityQueryEnumerator<PowerConsumerComponent, TransformComponent>();
        while (consumerQuery.MoveNext(out _, out var consumer, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(consumer.Net);
        }

        var chargerQuery = EntityQueryEnumerator<BatteryChargerComponent, TransformComponent>();
        while (chargerQuery.MoveNext(out _, out var charger, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(charger.Net);
        }

        var dischargerQuery = EntityQueryEnumerator<BatteryDischargerComponent, TransformComponent>();
        while (dischargerQuery.MoveNext(out _, out var discharger, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(discharger.Net);
        }

        var apcQuery = EntityQueryEnumerator<ApcComponent, TransformComponent>();
        while (apcQuery.MoveNext(out _, out var apc, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(apc.Net);
        }

        var providerQuery = EntityQueryEnumerator<ApcPowerProviderComponent, TransformComponent>();
        while (providerQuery.MoveNext(out _, out var provider, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(provider.Net);
        }

        var receiverQuery = EntityQueryEnumerator<ApcPowerReceiverComponent, TransformComponent>();
        while (receiverQuery.MoveNext(out _, out var receiver, out var xform))
        {
            if (IsStationBlackedOut(xform))
                MarkNetwork(receiver.Provider?.Net);
        }
    }

    private void OnApcToggleAttempt(Entity<ApcComponent> ent, ref ApcToggleMainBreakerAttemptEvent args)
    {
        if (IsStationBlackedOut(Transform(ent.Owner)))
            args.Cancelled = true;
    }

    private void OnShutdown(Entity<StationBlackoutComponent> ent, ref ComponentShutdown args)
    {
        var hasOtherActive = false;
        var query = EntityQueryEnumerator<StationBlackoutComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (uid == ent.Owner || !IsBlackoutActive(comp, _timing.CurTime))
                continue;

            hasOtherActive = true;
            break;
        }

        if (!hasOtherActive)
            _powerNet.ClearNetworkBlackouts();
    }

    private void AnnounceStart(EntityUid station,
        StationDataComponent data,
        SoundSpecifier siren,
        TimeSpan duration,
        TimeSpan warningTime)
    {
        var delay = FormatDuration(warningTime);
        var time = FormatDuration(duration);
        _chat.DispatchStationAnnouncement(
            station,
            Loc.GetString(AnnouncementStart, ("delay", delay), ("time", time)),
            playDefaultSound: false,
            colorOverride: Color.Orange);
        _chat.SendGlobalSound(siren, _station.GetInStation(data));
    }

    private void AnnounceContinue(EntityUid station, TimeSpan duration)
    {
        var time = FormatDuration(duration);
        _chat.DispatchStationAnnouncement(station,
            Loc.GetString(AnnouncementContinue, ("time", time)),
            colorOverride: Color.Orange);
    }

    private string FormatDuration(TimeSpan duration)
    {
        var seconds = Math.Max(0L, (long) Math.Ceiling(duration.TotalSeconds));
        return Loc.GetString(DurationSeconds, ("seconds", seconds));
    }

    private void MarkNetwork(IBasePowerNet? net)
    {
        if (net == null)
            return;

        _powerNet.SetNetworkBlackout(net.NetworkNode, true);
    }

    private bool IsStationBlackedOut(TransformComponent xform)
    {
        if (xform.GridUid is not { } grid
            || !HasComp<BecomesStationComponent>(grid)
            || !TryComp<StationMemberComponent>(grid, out var member))
            return false;

        return TryComp<StationBlackoutComponent>(member.Station, out var comp)
               && IsBlackoutActive(comp, _timing.CurTime);
    }

    private static bool IsBlackoutActive(StationBlackoutComponent comp, TimeSpan now)
    {
        return now >= comp.StartTime && now < comp.EndTime;
    }
}

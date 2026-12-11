using Content.Server._Aquila.AtmosPower.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Power.Components;
using Content.Shared.Popups;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.AtmosPower.Systems;

/// <summary>
/// Периодически проверяет атмосферу вокруг машины и отключает или возвращает ей питание,
/// когда давление, температура или содержание выбранного газа выходят за допустимые границы.
/// </summary>
public sealed class AtmospherePowerGateSystem : EntitySystem
{
    [Dependency] private readonly AtmosphereSystem _atmosphere = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<AtmospherePowerGateComponent, ApcPowerReceiverComponent>();

        while (query.MoveNext(out var uid, out var gate, out var power))
        {
            if (now < gate.NextCheck)
                continue;

            gate.NextCheck = now + gate.UpdateInterval;
            UpdateGate(uid, gate, power);
        }
    }

    private void UpdateGate(EntityUid uid, AtmospherePowerGateComponent gate, ApcPowerReceiverComponent power)
    {
        if (IsEnvironmentOk(uid, gate))
        {
            if (!gate.DisabledByEnvironment)
                return;

            gate.DisabledByEnvironment = false;

            if (power.PowerDisabled)
                power.PowerDisabled = false;

            _audio.PlayPvs(gate.EnabledSound, uid);
            _popup.PopupEntity(Loc.GetString(gate.EnabledMessage), uid, PopupType.Medium);
            return;
        }

        if (power.PowerDisabled)
            return;

        gate.DisabledByEnvironment = true;
        power.PowerDisabled = true;

        _audio.PlayPvs(gate.DisabledSound, uid);
        _popup.PopupEntity(Loc.GetString(gate.DisabledMessage), uid, PopupType.MediumCaution);
    }

    private bool IsEnvironmentOk(EntityUid uid, AtmospherePowerGateComponent gate)
    {
        var mixture = _atmosphere.GetContainingMixture(uid);
        var pressure = mixture?.Pressure ?? 0f;
        var moles = mixture?.GetMoles(gate.Gas) ?? 0f;
        var temperature = mixture?.Temperature ?? 0f;

        return pressure >= gate.MinPressure
            && pressure <= gate.MaxPressure
            && moles >= gate.MinGasMoles
            && moles <= gate.MaxGasMoles
            && temperature >= gate.MinTemperature
            && temperature <= gate.MaxTemperature;
    }
}

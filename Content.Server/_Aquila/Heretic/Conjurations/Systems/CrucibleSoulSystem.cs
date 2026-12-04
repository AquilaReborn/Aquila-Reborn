using Content.Goobstation.Shared.PhaseShift;
using Content.Server._Aquila.Heretic.Conjurations.Components;
using Content.Shared.Eye;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.StatusEffectNew;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Server._Aquila.Heretic.Conjurations.Systems;

/// <summary>
/// Обрабатывает душу тигля: уводит носителя в фазовый сдвиг, возвращает его на место и выдаёт кулдаун.
/// </summary>
public sealed class CrucibleSoulSystem : EntitySystem
{
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly StatusEffectsSystem _status = default!;
    [Dependency] private readonly VisibilitySystem _visibility = default!;
    [Dependency] private readonly SharedStealthSystem _stealth = default!;

    private const float SoulVisibility = 0.5f;

    private static readonly EntProtoId CooldownStatusEffect = "StatusEffectCrucibleSoulCooldown";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CrucibleSoulComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<CrucibleSoulComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<CrucibleSoulComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.ReturnCoordinates = _transform.GetMapCoordinates(ent);
        EnsureComp<PhaseShiftedComponent>(ent);
        ApplySoulVisibility(ent);
    }

    private void ApplySoulVisibility(EntityUid uid)
    {
        if (TryComp<VisibilityComponent>(uid, out var visibility))
        {
            _visibility.RemoveLayer((uid, visibility), (int) VisibilityFlags.Ghost, false);
            _visibility.AddLayer((uid, visibility), (int) VisibilityFlags.Normal, false);
            _visibility.RefreshVisibility(uid);
        }

        var stealth = EnsureComp<StealthComponent>(uid);
        _stealth.SetVisibility(uid, SoulVisibility, stealth);
    }

    private void OnShutdown(Entity<CrucibleSoulComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        RemComp<StealthComponent>(ent);
        RemComp<PhaseShiftedComponent>(ent);
        _transform.SetMapCoordinates(ent, ent.Comp.ReturnCoordinates);
        _status.TryAddStatusEffectDuration(ent, CooldownStatusEffect, ent.Comp.CooldownDuration);
    }
}

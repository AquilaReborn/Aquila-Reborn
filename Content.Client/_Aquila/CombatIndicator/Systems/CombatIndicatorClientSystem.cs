using Content.Client._Aquila.CombatIndicator.Components;
using Content.Client._Aquila.CombatIndicator.Overlays;
using Content.Shared._Aquila.CombatIndicator.Components;
using Content.Shared.StatusIcon.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Aquila.CombatIndicator.Systems;

/// <summary>
/// Показывает временную иконку над головой и статус-иконку индикатора боя на клиенте.
/// </summary>
public sealed class CombatIndicatorClientSystem : EntitySystem
{
    [Dependency] private readonly IOverlayManager _overlay = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay.AddOverlay(new CombatIndicatorOverlay(EntityManager, _timing));

        SubscribeLocalEvent<CombatIndicatorComponent, AppearanceChangeEvent>(OnAppearanceChange);
        SubscribeLocalEvent<CombatIndicatorComponent, AfterAutoHandleStateEvent>(OnAfterAutoHandleState);
        SubscribeLocalEvent<CombatIndicatorComponent, GetStatusIconsEvent>(OnGetStatusIcons);
        SubscribeLocalEvent<CombatIndicatorComponent, ComponentRemove>(OnRemove);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlay.RemoveOverlay<CombatIndicatorOverlay>();
    }

    private void OnAppearanceChange(Entity<CombatIndicatorComponent> ent, ref AppearanceChangeEvent args)
    {
        RefreshVisuals(ent);
    }

    private void OnAfterAutoHandleState(Entity<CombatIndicatorComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        RefreshVisuals(ent);
    }

    private void OnGetStatusIcons(Entity<CombatIndicatorComponent> ent, ref GetStatusIconsEvent args)
    {
        if (!ent.Comp.IsActive)
            return;

        if (_prototypeManager.TryIndex(ent.Comp.StatusIcon, out var icon))
            args.StatusIcons.Add(icon);
    }

    private void OnRemove(Entity<CombatIndicatorComponent> ent, ref ComponentRemove args)
    {
        if (!TryComp<CombatIndicatorVisualsComponent>(ent, out var visuals))
            return;

        visuals.LastActive = false;
        visuals.EffectEnd = TimeSpan.Zero;
    }

    private void RefreshVisuals(Entity<CombatIndicatorComponent> ent)
    {
        var visuals = EnsureComp<CombatIndicatorVisualsComponent>(ent);
        if (visuals.LastActive == ent.Comp.IsActive)
            return;

        visuals.LastActive = ent.Comp.IsActive;

        if (ent.Comp.IsActive)
            visuals.EffectEnd = _timing.RealTime + ent.Comp.ActivationOverlayDuration;
        else
            visuals.EffectEnd = TimeSpan.Zero;
    }
}

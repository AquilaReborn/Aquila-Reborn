using Content.Shared._Aquila.Burrower.Components;
using Content.Shared._Aquila.Burrower.Types;
using Content.Shared._Aquila.Lavaland.Bileworm.Types;
using Content.Shared.Mobs;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;

namespace Content.Client._Aquila.Lavaland.Bileworm.Systems;

/// <summary>
/// Обновляет слои спрайта bileworm по фазе зарывания и состоянию моба.
/// </summary>
public sealed class BilewormVisualsSystem : VisualizerSystem<GroundBurrowComponent>
{
    private static readonly RSI.StateId IdleState = new("vileworm");
    private static readonly RSI.StateId DeadState = new("vileworm_dead");
    private static readonly RSI.StateId IdleUnshadedState = new("bileworm_e");
    private static readonly RSI.StateId JumpState = new("vileworm_jump");
    private static readonly RSI.StateId JumpUnshadedState = new("bileworm_e_jump");

    /// <summary>
    /// Подписывает визуализатор на обновление спрайта при старте компонента и получении состояния.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GroundBurrowComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GroundBurrowComponent, AfterAutoHandleStateEvent>(OnAfterAutoHandleState);
    }

    protected override void OnAppearanceChange(EntityUid uid, GroundBurrowComponent component, ref AppearanceChangeEvent args)
    {
        UpdateVisuals(uid, component, args.Sprite);
    }

    private void OnStartup(Entity<GroundBurrowComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        UpdateVisuals(ent, ent.Comp, sprite);
    }

    private void OnAfterAutoHandleState(Entity<GroundBurrowComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        UpdateVisuals(ent, ent.Comp, sprite);
    }

    private void UpdateVisuals(EntityUid uid, GroundBurrowComponent burrow, SpriteComponent? sprite)
    {
        if (sprite == null)
            return;

        var dead = TryComp<AppearanceComponent>(uid, out var appearance)
            && AppearanceSystem.TryGetData<MobState>(uid, MobStateVisuals.State, out var state, appearance)
            && state == MobState.Dead;

        if (dead)
        {
            SetLayer(uid, sprite, BilewormVisualLayers.Base, true, DeadState);
            SetLayer(uid, sprite, BilewormVisualLayers.BaseUnshaded, false, default);
            SetLayer(uid, sprite, BilewormVisualLayers.Jump, false, default);
            SetLayer(uid, sprite, BilewormVisualLayers.JumpUnshaded, false, default);
            return;
        }

        switch (burrow.Phase)
        {
            case GroundBurrowPhase.Burrowing:
            case GroundBurrowPhase.Emerging:
                SetLayer(uid, sprite, BilewormVisualLayers.Base, false, default);
                SetLayer(uid, sprite, BilewormVisualLayers.BaseUnshaded, false, default);
                SetLayer(uid, sprite, BilewormVisualLayers.Jump, true, JumpState, true);
                SetLayer(uid, sprite, BilewormVisualLayers.JumpUnshaded, true, JumpUnshadedState, true);
                break;

            case GroundBurrowPhase.Burrowed:
                SetLayer(uid, sprite, BilewormVisualLayers.Base, false, default);
                SetLayer(uid, sprite, BilewormVisualLayers.BaseUnshaded, false, default);
                SetLayer(uid, sprite, BilewormVisualLayers.Jump, false, default);
                SetLayer(uid, sprite, BilewormVisualLayers.JumpUnshaded, false, default);
                break;

            default:
                SetLayer(uid, sprite, BilewormVisualLayers.Base, true, IdleState);
                SetLayer(uid, sprite, BilewormVisualLayers.BaseUnshaded, true, IdleUnshadedState);
                SetLayer(uid, sprite, BilewormVisualLayers.Jump, false, default);
                SetLayer(uid, sprite, BilewormVisualLayers.JumpUnshaded, false, default);
                break;
        }
    }

    private void SetLayer(EntityUid uid, SpriteComponent sprite, BilewormVisualLayers key, bool visible, RSI.StateId state, bool refresh = false)
    {
        if (!SpriteSystem.TryGetLayer((uid, sprite), key, out var layer, false))
            return;

        SpriteSystem.LayerSetVisible(layer, visible);

        if (visible)
            SpriteSystem.LayerSetRsiState(layer, state, refresh);
    }
}

using System.Numerics;
using Content.Client._Aquila.CombatIndicator.Components;
using Content.Shared._Aquila.CombatIndicator.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Timing;

namespace Content.Client._Aquila.CombatIndicator.Overlays;

/// <summary>
/// Рисует временную иконку индикатора боя над персонажем.
/// </summary>
public sealed class CombatIndicatorOverlay : Overlay
{
    private readonly IEntityManager _entManager;
    private readonly IGameTiming _timing;
    private readonly SpriteSystem _sprite;
    private readonly TransformSystem _transform;

    /// <summary>
    /// Создаёт оверлей временной иконки индикатора боя.
    /// </summary>
    public CombatIndicatorOverlay(IEntityManager entManager, IGameTiming timing)
    {
        _entManager = entManager;
        _timing = timing;
        _sprite = entManager.System<SpriteSystem>();
        _transform = entManager.System<TransformSystem>();
    }

    /// <summary>
    /// Пространство отрисовки оверлея под FOV.
    /// </summary>
    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowFOV;

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var eyeRot = args.Viewport.Eye?.Rotation ?? default;
        var rotationMatrix = Matrix3Helpers.CreateRotation(-eyeRot);
        var curTime = _timing.RealTime;

        var query = _entManager.AllEntityQueryEnumerator<CombatIndicatorVisualsComponent, CombatIndicatorComponent, SpriteComponent, TransformComponent>();
        while (query.MoveNext(out _, out var visuals, out var indicator, out var sprite, out var xform))
        {
            if (xform.MapID != args.MapId || !sprite.Visible || curTime >= visuals.EffectEnd)
                continue;

            var texture = _sprite.GetFrame(indicator.ActivationOverlay, curTime);
            var worldPos = _transform.GetWorldPosition(xform);
            var translationMatrix = Matrix3Helpers.CreateTranslation(worldPos);
            handle.SetTransform(Matrix3x2.Multiply(rotationMatrix, translationMatrix));

            var size = (Vector2) texture.Size / EyeManager.PixelsPerMeter;
            handle.DrawTexture(texture, indicator.ActivationOverlayOffset - size / 2f);
        }

        handle.SetTransform(Matrix3x2.Identity);
    }
}

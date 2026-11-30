using Robust.Client.GameObjects;

namespace Content.Client.Atmos.EntitySystems;

public sealed partial class GasCanisterAppearanceSystem
{
    /// <summary>
    /// Переносит на канистру RSI и состояние первого слоя из прототипа-образца.
    /// </summary>
    private void ApplyCanisterStyle(EntityUid target, EntityUid style)
    {
        if (!TryComp<SpriteComponent>(style, out var sprite) || sprite.LayerData.Count == 0)
            return;

        var layer = sprite.LayerData[0];
        if (layer.RSI is { } rsi)
            SpriteSystem.LayerSetRsi(target, 0, rsi, layer.State);
        else
            SpriteSystem.LayerSetRsiState(target, 0, layer.State);
    }
}

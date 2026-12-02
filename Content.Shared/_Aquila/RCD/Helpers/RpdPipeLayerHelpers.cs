using Content.Shared.Atmos.Components;
using Robust.Shared.Map;

namespace Content.Shared._Aquila.RCD.Helpers;

/// <summary>
/// Определяет слой атмосферной трубы по положению курсора внутри тайла так же, как это делает строительный призрак труб.
/// </summary>
public static class RpdPipeLayerHelpers
{
    /// <summary>
    /// Радиус мёртвой зоны вокруг центра тайла, в которой труба ставится в основной слой.
    /// </summary>
    private const float MouseDeadzoneRadius = 0.25f;

    /// <summary>
    /// Вычисляет слой трубы по точке клика, центру тайла, повороту камеры игрока и повороту грида.
    /// </summary>
    public static AtmosPipeLayer GetPipeLayer(EntityCoordinates click, EntityCoordinates tileCenter, Angle eyeRotation, Angle gridRotation)
    {
        var diff = click.Position - tileCenter.Position;

        if (diff.Length() <= MouseDeadzoneRadius)
            return AtmosPipeLayer.Primary;

        var direction = (new Angle(diff) + eyeRotation + gridRotation + Math.PI / 2).GetCardinalDir();
        return direction == Direction.North || direction == Direction.East
            ? AtmosPipeLayer.Secondary
            : AtmosPipeLayer.Tertiary;
    }
}

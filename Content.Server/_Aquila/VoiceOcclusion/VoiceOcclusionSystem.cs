using System.Numerics;
using Content.Shared._Aquila.VoiceOcclusion;

namespace Content.Server._Aquila.VoiceOcclusion;

public sealed class VoiceOcclusionSystem : EntitySystem
{
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    /// <summary>
    /// Проверяет, перекрывает ли какой-либо объект-глушитель отрезок от говорящего к слушателю.
    /// </summary>
    public bool IsVoiceBlocked(EntityUid source, EntityUid listener)
    {
        var sourceCoords = _transform.GetMapCoordinates(source);
        var listenerCoords = _transform.GetMapCoordinates(listener);

        if (sourceCoords.MapId != listenerCoords.MapId)
            return false;

        var query = EntityQueryEnumerator<VoiceOccluderComponent, TransformComponent>();
        while (query.MoveNext(out var occluder, out _, out var xform))
        {
            if (xform.MapID != sourceCoords.MapId)
                continue;

            var bounds = _lookup.GetWorldAABB(occluder, xform);
            if (IntersectsSegment(bounds, sourceCoords.Position, listenerCoords.Position))
                return true;
        }

        return false;
    }

    private static bool IntersectsSegment(Box2 bounds, Vector2 start, Vector2 end)
    {
        var direction = end - start;
        var tMin = 0f;
        var tMax = 1f;

        return ClipAxis(bounds.Left, bounds.Right, start.X, direction.X, ref tMin, ref tMax)
            && ClipAxis(bounds.Bottom, bounds.Top, start.Y, direction.Y, ref tMin, ref tMax);
    }

    private static bool ClipAxis(float min, float max, float start, float direction, ref float tMin, ref float tMax)
    {
        if (direction == 0f)
            return start >= min && start <= max;

        var enter = (min - start) / direction;
        var exit = (max - start) / direction;

        if (enter > exit)
            (enter, exit) = (exit, enter);

        tMin = MathF.Max(tMin, enter);
        tMax = MathF.Min(tMax, exit);

        return tMin <= tMax;
    }
}

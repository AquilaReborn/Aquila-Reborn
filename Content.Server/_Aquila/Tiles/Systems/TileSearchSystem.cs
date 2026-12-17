using Content.Server.Tiles;
using Content.Shared.Chasm;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.StepTrigger.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Random;

namespace Content.Server._Aquila.Tiles.Systems;

/// <summary>
/// Общий серверный поиск открытых тайлов рядом с сущностью.
/// </summary>
public sealed class TileSearchSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    /// <summary>
    /// Ищет случайный свободный тайл в кольце расстояний от сущности.
    /// </summary>
    /// <param name="center">Сущность, вокруг которой идёт поиск.</param>
    /// <param name="minDistance">Минимальное расстояние от сущности до тайла.</param>
    /// <param name="maxDistance">Максимальное расстояние от сущности до тайла.</param>
    /// <param name="result">Координаты центра найденного тайла.</param>
    /// <param name="attempts">Количество случайных попыток.</param>
    /// <returns>True, если подходящий тайл найден.</returns>
    public bool TryFindOpenTileNear(EntityUid center, float minDistance, float maxDistance, out EntityCoordinates result, int attempts = 32)
    {
        result = default;

        if (attempts <= 0 || maxDistance <= 0f)
            return false;

        if (!TryComp(center, out TransformComponent? xform))
            return false;

        var minDist = MathF.Max(minDistance, 0f);
        if (maxDistance < minDist)
            return false;

        var origin = xform.Coordinates;
        var gridUid = xform.GridUid;
        var mapId = xform.MapID;

        TileRef? centerTile = null;
        if (gridUid is { } grid
            && TryComp<MapGridComponent>(grid, out var gridComp)
            && _map.TryGetTileRef(grid, gridComp, origin, out var originTile))
        {
            centerTile = originTile;
        }

        var found = new HashSet<EntityUid>();
        for (var i = 0; i < attempts; i++)
        {
            var distance = _random.NextFloat(minDist, maxDistance);
            var candidate = origin.Offset(_random.NextAngle().ToVec() * distance);

            if (!_turf.TryGetTileRef(candidate, out var tileRef))
                continue;

            var tile = tileRef.Value;
            if (tile.Tile.IsEmpty || _turf.IsSpace(tile))
                continue;

            if (gridUid != null && tile.GridUid != gridUid)
                continue;

            if (_transform.GetMapId(tile.GridUid) != mapId)
                continue;

            if (minDist > 0f
                && centerTile is { } centerTileRef
                && centerTileRef.GridUid == tile.GridUid
                && centerTileRef.GridIndices == tile.GridIndices)
                continue;

            if (_turf.IsTileBlocked(tile, CollisionGroup.MobMask))
                continue;

            found.Clear();
            _lookup.GetEntitiesInTile(tile, found,
                LookupFlags.Dynamic | LookupFlags.Static | LookupFlags.Sundries | LookupFlags.Sensors);

            var blocked = false;
            foreach (var entity in found)
            {
                if (HasComp<ChasmComponent>(entity)
                    || HasComp<StepTriggerComponent>(entity)
                    || HasComp<TileEntityEffectComponent>(entity))
                {
                    blocked = true;
                    break;
                }
            }

            if (blocked)
                continue;

            result = _turf.GetTileCenter(tile);
            return true;
        }

        return false;
    }
}

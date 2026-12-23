using Content.Server.Administration.Logs;
using Content.Shared.Database;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Placement;
using Robust.Shared.Player;

namespace Content.Server.Placement;

public sealed partial class PlacementLoggerSystem
{
    [Dependency] private readonly SharedMapSystem _maps = default!;

    private void OnEntityPlacement(PlacementEntityEvent ev)
    {
        _player.TryGetSessionById(ev.PlacerNetUserId, out var actor);
        var actorEntity = actor?.AttachedEntity;

        var logType = ev.PlacementEventAction switch
        {
            PlacementEventAction.Create => LogType.EntitySpawn,
            PlacementEventAction.Erase => LogType.EntityDelete,
            _ => LogType.Action
        };

        foreach (var change in ev.Entities)
        {
            if (actorEntity != null)
                _adminLogger.Add(logType, LogImpact.Medium,
                    $"{ToPrettyString(actorEntity.Value):actor} used placement system to {ev.PlacementEventAction.ToString().ToLower()} {ToPrettyString(change.Entity):subject} at {change.Coordinates}");
            else if (actor != null)
                _adminLogger.Add(logType, LogImpact.Medium,
                    $"{actor:actor} used placement system to {ev.PlacementEventAction.ToString().ToLower()} {ToPrettyString(change.Entity):subject} at {change.Coordinates}");
            else
                _adminLogger.Add(logType, LogImpact.Medium,
                    $"Placement system {ev.PlacementEventAction.ToString().ToLower()}ed {ToPrettyString(change.Entity):subject} at {change.Coordinates}");
        }
    }

    private void OnTilePlacement(PlacementTileEvent ev)
    {
        _player.TryGetSessionById(ev.PlacerNetUserId, out var actor);
        var actorEntity = actor?.AttachedEntity;
        var tileName = _tileDefinitionManager[ev.Tile.TypeId].Name;

        foreach (var gridChange in ev.Grids)
        {
            if (!TryComp<MapGridComponent>(gridChange.Grid, out var grid))
                continue;

            foreach (var index in gridChange.Indices)
            {
                var coordinates = _maps.GridTileToLocal(gridChange.Grid, grid, index);

                if (actorEntity != null)
                    _adminLogger.Add(LogType.Tile, LogImpact.Medium,
                        $"{ToPrettyString(actorEntity.Value):actor} used placement system to set tile {tileName} at {coordinates}");
                else if (actor != null)
                    _adminLogger.Add(LogType.Tile, LogImpact.Medium,
                        $"{actor} used placement system to set tile {tileName} at {coordinates}");
                else
                    _adminLogger.Add(LogType.Tile, LogImpact.Medium,
                        $"Placement system set tile {tileName} at {coordinates}");
            }
        }
    }
}

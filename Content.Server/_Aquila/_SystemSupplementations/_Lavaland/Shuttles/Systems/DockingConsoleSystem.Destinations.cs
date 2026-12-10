using Content.Server.Shuttles.Components;
using Content.Shared._Lavaland.Shuttles.Components;
using Content.Shared.Tag;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._Lavaland.Shuttles.Systems;

public sealed partial class DockingConsoleSystem
{
    /// <summary>
    /// Добавляет консоли недостающие пункты назначения.
    /// </summary>
    private void RefreshDestinationsHook(Entity<DockingConsoleComponent> ent)
    {
        if (ent.Comp.Shuttle is { } shuttle)
            EntityManager.System<DockingShuttleSystem>().RefreshDestinations(shuttle);
    }

    /// <summary>
    /// Ищет грид с доком нужного тега, иначе возвращает самый большой грид.
    /// </summary>
    private EntityUid? FindLargestGridForDock(MapId map, ProtoId<TagPrototype>? dockTag)
    {
        if (dockTag is { } tag)
        {
            var dockQuery = EntityQueryEnumerator<PriorityDockComponent, TransformComponent>();
            while (dockQuery.MoveNext(out _, out var priority, out var dockXform))
            {
                if (dockXform.MapID != map || priority.Tag != tag || dockXform.GridUid is not { } dockGrid)
                    continue;

                if (!HasComp<MapGridComponent>(dockGrid))
                    continue;

                return dockGrid;
            }
        }

        return FindLargestGrid(map);
    }
}

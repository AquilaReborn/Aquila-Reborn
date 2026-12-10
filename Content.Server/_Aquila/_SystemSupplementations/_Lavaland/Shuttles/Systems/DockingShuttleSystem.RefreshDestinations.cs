using Content.Shared._Lavaland.Shuttles.Components;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Map.Components;

namespace Content.Server._Lavaland.Shuttles.Systems;

public sealed partial class DockingShuttleSystem
{
    /// <summary>
    /// Добавляет шаттлу все доступные ему пункты назначения, которых ещё нет в списке.
    /// </summary>
    public void RefreshDestinations(EntityUid shuttle)
    {
        if (!TryComp<DockingShuttleComponent>(shuttle, out var docking))
            return;

        var query = EntityQueryEnumerator<FTLDestinationComponent, MapComponent>();
        while (query.MoveNext(out var mapUid, out var dest, out var map))
        {
            if (!dest.Enabled || _whitelist.IsWhitelistFailOrNull(dest.Whitelist, shuttle))
                continue;

            var exists = false;
            foreach (var destination in docking.Destinations)
            {
                if (destination.Map != map.MapId)
                    continue;

                exists = true;
                break;
            }

            if (exists)
                continue;

            docking.Destinations.Add(new DockingDestination()
            {
                Name = Name(mapUid),
                Map = map.MapId
            });
        }
    }
}

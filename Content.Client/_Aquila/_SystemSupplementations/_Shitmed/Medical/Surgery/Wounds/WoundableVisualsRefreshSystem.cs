using Content.Shared._Shitmed.Medical.Surgery.Wounds;
using Robust.Shared.GameObjects;

namespace Content.Client._Shitmed.Medical.Surgery.Wounds;

public sealed class WoundableVisualsRefreshSystem : EntitySystem
{
    [Dependency] private readonly WoundableVisualsSystem _visuals = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WoundableVisualsComponent, WoundRemovedEvent>(OnWoundRemoved);
        SubscribeLocalEvent<WoundableVisualsComponent, WoundAddedEvent>(OnWoundAdded);
    }

    private void OnWoundRemoved(Entity<WoundableVisualsComponent> ent, ref WoundRemovedEvent args)
    {
        _visuals.RefreshWoundableVisuals(ent);
    }

    private void OnWoundAdded(Entity<WoundableVisualsComponent> ent, ref WoundAddedEvent args)
    {
        _visuals.RefreshWoundableVisuals(ent);
    }
}

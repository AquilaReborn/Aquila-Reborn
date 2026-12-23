using Robust.Client.Placement;

namespace Content.Client.Construction.UI;

internal sealed partial class ConstructionMenuPresenter
{
    private PlacementSystem _placementManager = default!;

    private void InitializeAquila()
    {
        _placementManager = _systemManager.GetEntitySystem<PlacementSystem>();
    }
}

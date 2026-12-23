using Content.Client.Gameplay;
using Robust.Client.Placement;

namespace Content.Client.Mapping;

public sealed partial class MappingState : GameplayStateBase
{
    private PlacementSystem _placement = default!;

    private void InitializeAquila()
    {
        _placement = _entityManager.System<PlacementSystem>();
    }
}

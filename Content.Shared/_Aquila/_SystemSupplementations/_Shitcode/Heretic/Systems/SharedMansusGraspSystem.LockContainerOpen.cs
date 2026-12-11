using Content.Shared.Access.Components;
using Content.Shared.Doors.Components;
using Content.Shared.Lock;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract partial class SharedMansusGraspSystem
{
    [Dependency] private readonly SharedEntityStorageSystem _storage = default!;

    private bool TryOpenLockedContainer(EntityUid target, EntityUid performer)
    {
        if (HasComp<DoorComponent>(target)
            || !HasComp<AccessReaderComponent>(target)
            || !HasComp<LockComponent>(target)
            || !HasComp<EntityStorageComponent>(target))
            return false;

        _storage.OpenStorage(target, user: performer);
        return true;
    }
}

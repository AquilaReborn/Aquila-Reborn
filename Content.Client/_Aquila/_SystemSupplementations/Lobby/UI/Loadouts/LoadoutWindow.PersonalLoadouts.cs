using System.Linq;
using Content.Corvax.Interfaces.Shared;
using Content.Shared._Aquila.PersonalLoadouts;
using Content.Shared.Preferences.Loadouts;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby.UI.Loadouts;

public sealed partial class LoadoutWindow
{
    /// <summary>
    /// Событие переключения галочки замены старой вещи в лоадауте группы.
    /// </summary>
    public event Action<ProtoId<LoadoutGroupPrototype>, ProtoId<LoadoutPrototype>, bool>? OnReplaceToggled;

    private static bool IsPersonalGroupEmpty(
        ProtoId<LoadoutGroupPrototype> group,
        RoleLoadout loadout,
        IDependencyCollection collection,
        IPrototypeManager protoManager)
    {
        return group == PersonalLoadoutSystem.Group
               && collection.TryResolveType<ISharedLoadoutsManager>(out var loadoutsManager)
               && !loadoutsManager.GetClientPrototypes()
                   .Any(id => protoManager.TryIndex<LoadoutPrototype>(id, out var personal)
                              && PersonalLoadoutEffect.IsAvailableForRole(personal, loadout.Role));
    }

    private void AttachPersonalReplaceEvents(ProtoId<LoadoutGroupPrototype> group, LoadoutGroupContainer container)
    {
        container.OnReplaceToggled += (proto, replace) => OnReplaceToggled?.Invoke(group, proto, replace);
    }
}

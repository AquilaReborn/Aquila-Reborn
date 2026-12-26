using System.Linq;
using Content.Shared._Aquila.PersonalLoadouts;
using Content.Shared.Preferences.Loadouts;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby.UI.Loadouts;

public sealed partial class LoadoutGroupContainer
{
    /// <summary>
    /// Событие переключения галочки замены старой вещи для лоадаута группы.
    /// </summary>
    public event Action<ProtoId<LoadoutPrototype>, bool>? OnReplaceToggled;

    /// <summary>
    /// Добавляет галочку выбора замены старой вещи для личных лоадаутов, надевающих предметы в слот.
    /// </summary>
    public void SetupPersonalReplaceUI(LoadoutPrototype proto, LoadoutContainer container, RoleLoadout loadout, bool enabled, IDependencyCollection collection)
    {
        if (_groupProto.ID != PersonalLoadoutSystem.Group.Id)
            return;

        if (proto.Equipment.Count == 0)
        {
            var protoManager = collection.Resolve<IPrototypeManager>();
            if (!protoManager.Resolve(proto.StartingGear, out var startingGear))
                return;

            if (startingGear.Equipment.Count == 0)
                return;
        }

        var selected = loadout.SelectedLoadouts[_groupProto.ID];
        var entry = selected.FirstOrDefault(e => e.Prototype == proto.ID);
        var replaceOld = entry?.ReplaceOld ?? proto.Replace;

        container.SetupPersonalReplace(replaceOld, enabled && entry != null);
        container.OnReplaceToggled += replace => OnReplaceToggled?.Invoke(proto.ID, replace);
    }
}

using Content.Shared.Preferences.Loadouts;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private void SetPersonalLoadoutReplace(RoleLoadout roleLoadout, ProtoId<LoadoutGroupPrototype> group, ProtoId<LoadoutPrototype> proto, bool replace)
    {
        if (!roleLoadout.SelectedLoadouts.TryGetValue(group, out var selected))
            return;

        var index = selected.FindIndex(entry => entry.Prototype == proto);
        if (index < 0)
            return;

        var old = selected[index];
        selected[index] = new Loadout
        {
            Prototype = old.Prototype,
            ReplaceOld = replace,
        };

        Profile = Profile?.WithLoadout(roleLoadout);
        SetDirty();
    }
}

using Content.Shared.Inventory;

namespace Content.Goobstation.Shared.ModSuits.Modules;

public sealed partial class ModHatHolderComponent
{
    /// <summary>
    /// Флаги слота, которыми должна обладать одежда для помещения в держатель.
    /// </summary>
    [DataField, AutoNetworkedField]
    [Access(typeof(ModUtilityModuleSystem))]
    public SlotFlags AllowedSlotFlags = SlotFlags.HEAD;
}

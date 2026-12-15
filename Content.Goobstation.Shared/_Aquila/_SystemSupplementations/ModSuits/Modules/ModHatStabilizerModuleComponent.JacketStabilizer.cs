using Content.Shared.Inventory;

namespace Content.Goobstation.Shared.ModSuits.Modules;

public sealed partial class ModHatStabilizerModuleComponent
{
    private static readonly LocId DefaultSlotName = "modsuit-hat-slot";

    /// <summary>
    /// Слот части модсьюта, на которую вешается держатель одежды.
    /// </summary>
    [DataField]
    [Access(typeof(ModUtilityModuleSystem))]
    public string SuitPartSlot = "head";

    /// <summary>
    /// Флаги слота, которыми должна обладать одежда для помещения в держатель.
    /// </summary>
    [DataField]
    [Access(typeof(ModUtilityModuleSystem))]
    public SlotFlags AllowedSlotFlags = SlotFlags.HEAD;

    /// <summary>
    /// Ключ локализации названия слота держателя.
    /// </summary>
    [DataField]
    [Access(typeof(ModUtilityModuleSystem))]
    public LocId SlotName = DefaultSlotName;
}

using Content.Shared.Heretic.Prototypes;
using Content.Shared.Inventory;
using Robust.Shared.Localization;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.Client._Shitcode.Heretic;

/// <summary>
/// Клиентская заглушка для серверного поведения ритуала с требованием к слотам одежды.
/// </summary>
public sealed partial class RitualClothingSlotRequirementBehavior : RitualCustomBehavior
{
    [DataField]
    public SlotFlags Slot = SlotFlags.FEET;

    [DataField]
    public int Count = 1;

    [DataField]
    public LocId FailMessage = "heretic-ritual-fail-shoes";

    public override bool Execute(RitualData args, out string? outstr)
    {
        outstr = null;
        return true;
    }

    public override void Finalize(RitualData args)
    {
    }
}

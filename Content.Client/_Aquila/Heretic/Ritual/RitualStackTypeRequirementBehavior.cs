using Content.Shared.Heretic.Prototypes;
using Content.Shared.Stacks;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.Client._Shitcode.Heretic;

/// <summary>
/// Клиентская заглушка для серверного поведения ритуала с требованием к типу стака.
/// </summary>
public sealed partial class RitualStackTypeRequirementBehavior : RitualCustomBehavior
{
    [DataField]
    public ProtoId<StackPrototype> StackType = "Silver";

    [DataField]
    public int Count = 2;

    [DataField]
    public LocId FailMessage = "heretic-ritual-fail-silver";

    public override bool Execute(RitualData args, out string? outstr)
    {
        outstr = null;
        return true;
    }

    public override void Finalize(RitualData args)
    {
    }
}

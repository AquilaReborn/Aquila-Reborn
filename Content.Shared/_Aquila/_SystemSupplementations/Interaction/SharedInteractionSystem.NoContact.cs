using Content.Shared._Aquila.Interaction.Components;

namespace Content.Shared.Interaction;

public abstract partial class SharedInteractionSystem
{
    private bool IsContactBlocked(EntityUid? used)
    {
        return used is { } uid && HasComp<NoContactInteractionComponent>(uid);
    }
}

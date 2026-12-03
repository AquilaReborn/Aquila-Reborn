using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;

namespace Content.Server.Chat;

public sealed partial class SuicideSystem
{
    private bool TrySuicideByEnvironmentAquila(EntityUid victim, ref SuicideEvent args)
    {
        if (!TryComp<MobStateComponent>(victim, out var mobState))
            return false;

        OnEnvironmentalSuicide((victim, mobState), ref args);

        return args.Handled;
    }
}

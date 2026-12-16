using Content.Goobstation.Shared.AlertLevel;

namespace Content.Server.Communications;

public sealed partial class CommunicationsConsoleSystem
{
    private bool AquilaIsUnlockedAlertLevel(EntityUid station, string level)
    {
        return TryComp<AmberAlertComponent>(station, out var amber)
               && amber.Unlocked
               && level == amber.AmberLevel;
    }
}

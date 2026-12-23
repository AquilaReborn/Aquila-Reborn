using Robust.Shared.Placement;

namespace Content.Server.Sandbox;

public sealed partial class SandboxSystem
{
    private void InitializeAquila()
    {
        SubscribeLocalEvent<PlacementRequestAttemptEvent>(OnPlacementRequestAttempt);
    }

    private void OnPlacementRequestAttempt(ref PlacementRequestAttemptEvent args)
    {
        if (IsSandboxEnabled)
            return;

        if (_conGroupController.CanAdminPlace(args.Session))
            return;

        args.Cancelled = true;
    }
}

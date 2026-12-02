using Content.Server.Shuttles;
using Content.Server.Shuttles.Components;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Events;

namespace Content.Server.Shuttles.Systems;

public sealed partial class ShuttleConsoleSystem
{
    [Dependency] private readonly ThrusterSystem _thruster = default!;

    /// <summary>
    /// Переключает все двигатели на гриде консоли: если включён хотя бы один, отключает все, иначе включает все.
    /// </summary>
    private void OnToggleThrusters(EntityUid uid, ShuttleConsoleComponent component, ShuttleConsoleToggleThrustersMessage args)
    {
        var linkedConsole = GetDroneConsole(uid);
        if (linkedConsole == null && HasComp<DroneConsoleComponent>(uid))
            return;

        var effectiveConsole = linkedConsole ?? uid;
        var gridUid = Transform(effectiveConsole).GridUid;
        if (gridUid == null)
            return;

        var anyEnabled = false;
        var query = AllEntityQuery<ThrusterComponent, TransformComponent>();
        while (query.MoveNext(out _, out var thruster, out var xform))
        {
            if (xform.GridUid != gridUid || !thruster.CanToggle)
                continue;

            anyEnabled |= thruster.Enabled;
        }

        var enable = !anyEnabled;
        var toggleQuery = AllEntityQuery<ThrusterComponent, TransformComponent>();
        while (toggleQuery.MoveNext(out var thrusterUid, out var thruster, out var xform))
        {
            if (xform.GridUid != gridUid || !thruster.CanToggle)
                continue;

            _thruster.SetThrusterEnabled(thrusterUid, thruster, enable, xform);
        }

        DockingInterfaceState? dockState = null;
        UpdateState(uid, ref dockState);
    }

    private bool GetThrustersEnabled(EntityUid? gridUid)
    {
        if (gridUid == null)
            return false;

        var query = AllEntityQuery<ThrusterComponent, TransformComponent>();
        while (query.MoveNext(out _, out var thruster, out var xform))
        {
            if (xform.GridUid != gridUid || !thruster.CanToggle)
                continue;

            if (thruster.Enabled)
                return true;
        }

        return false;
    }
}

using Content.Server._Aquila.Shuttles.AutoDocking.Components;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Components;

namespace Content.Server.Shuttles.Systems;

public sealed partial class ShuttleConsoleSystem
{
    private void SetAquilaConsoleState(EntityUid consoleUid, NavInterfaceState navState, ShuttleMapInterfaceState mapState, DockingInterfaceState dockState, EntityUid? shuttleGridUid)
    {
        _ui.SetUiState(consoleUid, ShuttleConsoleUiKey.Key, new ShuttleBoundUserInterfaceState(navState, mapState, dockState)
        {
            ThrustersEnabled = GetThrustersEnabled(shuttleGridUid),
            AutoDocking = HasComp<ShuttleAutoDockingComponent>(consoleUid),
        });
    }
}

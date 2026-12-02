// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._Aquila.Shuttles.UI; // Aquila Change
using Content.Client.Shuttles.UI;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Events;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Shared.Map;

namespace Content.Client.Shuttles.BUI;

[UsedImplicitly]
public sealed partial class ShuttleConsoleBoundUserInterface : BoundUserInterface // Frontier: added partial
{
    [ViewVariables]
    private CockpitWindow? _window; // Aquila Change

    public ShuttleConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<CockpitWindow>(); // Aquila Change

        _window.RequestFTL += OnFTLRequest;
        _window.RequestBeaconFTL += OnFTLBeaconRequest;
        _window.UndockRequest += OnUndockRequest;
        _window.ToggleThrustersRequested += () => SendMessage(new ShuttleConsoleToggleThrustersMessage()); // Aquila Change
        _window.AutoDockRequested += (own, target) => SendMessage(new ShuttleConsoleAutoDockMessage(own, target)); // Aquila Change
        _window.AutoDockCancelRequested += () => SendMessage(new ShuttleConsoleCancelAutoDockMessage()); // Aquila Change
        NfOpen(); // Frontier
    }

    private void OnUndockRequest(NetEntity entity)
    {
        SendMessage(new UndockRequestMessage()
        {
            DockEntity = entity,
        });
    }

    // Aquila Change start
    // private void OnDockRequest(NetEntity entity, NetEntity target)
    // {
    //     SendMessage(new DockRequestMessage()
    //     {
    //         DockEntity = entity,
    //         TargetDockEntity = target,
    //     });
    // }
    // Aquila Change end

    private void OnFTLBeaconRequest(NetEntity ent, Angle angle)
    {
        SendMessage(new ShuttleConsoleFTLBeaconMessage()
        {
            Beacon = ent,
            Angle = angle,
        });
    }

    private void OnFTLRequest(MapCoordinates obj, Angle angle)
    {
        SendMessage(new ShuttleConsoleFTLPositionMessage()
        {
            Coordinates = obj,
            Angle = angle,
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _window?.Dispose();
        }
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is not ShuttleBoundUserInterfaceState cState)
            return;

        _window?.UpdateState(Owner, cState);
    }
}

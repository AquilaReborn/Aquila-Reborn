using Content.Shared._Aquila.Cyberware.Scanner.Events;
using Content.Shared._Aquila.Cyberware.Scanner.Types;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Aquila.Cyberware.Scanner;

[UsedImplicitly]
public sealed class ImplantScannerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private ImplantScannerWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<ImplantScannerWindow>();
        _window.OnScanRequested += OnScanRequested;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is ImplantScannerConsoleUiState cast)
            _window?.UpdateState(cast);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing || _window == null)
            return;

        _window.OnScanRequested -= OnScanRequested;
        _window = null;
    }

    private void OnScanRequested(bool deep)
    {
        SendMessage(new ImplantScannerStartMessage(deep));
    }
}

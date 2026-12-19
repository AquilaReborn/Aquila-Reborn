// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared._Aquila.EventContent.Atlas739.UI;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Aquila.EventContent.Atlas739.UI;

/// <summary>
///     Связывает окно верфи с консолью: отправляет просьбы на сервер и передаёт состояния окну.
/// </summary>
[UsedImplicitly]
public sealed class SotShipyardBoundUserInterface : BoundUserInterface
{
    [Dependency] private readonly IUserInterfaceManager _ui = default!;

    [ViewVariables]
    private SotShipyardWindow? _window;

    /// <summary>Создаёт интерфейс консоли верфи для сущности и ключа UI.</summary>
    public SotShipyardBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();
        if (_window != null)
            return;

        var window = this.CreateWindowCenteredLeft<SotShipyardWindow>();
        _window = window;
        window.OnRequest += OnRequest;
        window.OnVote += OnVote;
        window.OnCancel += OnCancel;
        _ui.GetUIController<SotShipyardUIController>().Attach(window);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is SotShipyardBuiState bState && _window != null)
            _ui.GetUIController<SotShipyardUIController>().UpdateState(_window, bState);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing || _window == null)
            return;

        var window = _window;
        _window = null;
        window.OnRequest -= OnRequest;
        window.OnVote -= OnVote;
        window.OnCancel -= OnCancel;
        _ui.GetUIController<SotShipyardUIController>().Release(window);
        window.Close();
    }

    private void OnRequest(SotShipyardAction action, string? vessel, string? shipId)
    {
        SendMessage(new SotShipyardRequestMessage(action, vessel, shipId));
    }

    private void OnVote()
    {
        SendMessage(new SotShipyardVoteMessage());
    }

    private void OnCancel()
    {
        SendMessage(new SotShipyardCancelMessage());
    }
}

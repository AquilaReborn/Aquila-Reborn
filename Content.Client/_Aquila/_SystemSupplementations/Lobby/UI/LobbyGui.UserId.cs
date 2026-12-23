using Content.Client._Aquila.UserId;

namespace Content.Client.Lobby.UI;

public sealed partial class LobbyGui
{
    private void InitializeAquilaUserId()
    {
        UserIdButton.OnPressed += _ => UserInterfaceManager.GetUIController<UserIdUIController>().ToggleWindow();
    }
}

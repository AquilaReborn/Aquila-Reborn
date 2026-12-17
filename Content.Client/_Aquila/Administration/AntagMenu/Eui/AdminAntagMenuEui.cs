using Content.Client._Aquila.Administration.AntagMenu.UI;
using Content.Client.Eui;
using Content.Shared._Aquila.Administration.AntagMenu.Eui;
using Content.Shared._Aquila.Administration.AntagMenu.Messages;
using Content.Shared.Eui;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Aquila.Administration.AntagMenu.Eui;

/// <summary>
/// Клиентский интерфейс меню антагонистов, связывающий окно с сервером.
/// </summary>
[UsedImplicitly]
public sealed class AdminAntagMenuEui : BaseEui
{
    [Dependency] private readonly IUserInterfaceManager _uiManager = default!;

    private readonly AdminAntagMenuUIController _controller;

    /// <summary>
    /// Получает контроллер окна и подписывает его события на отправку сообщений серверу.
    /// </summary>
    public AdminAntagMenuEui()
    {
        _controller = _uiManager.GetUIController<AdminAntagMenuUIController>();
        _controller.OnClose += OnWindowClosed;
        _controller.OnRefresh += OnRefresh;
        _controller.OnAddObjective += OnAddObjective;
        _controller.OnRequestObjectives += OnRequestObjectives;
        _controller.OnRemoveObjective += OnRemoveObjective;
        _controller.OnSetObjectiveTarget += OnSetObjectiveTarget;
        _controller.OnAddCustomObjective += OnAddCustomObjective;
        _controller.OnSetObjectiveCompleted += OnSetObjectiveCompleted;
        _controller.OnRemoveAllObjectives += OnRemoveAllObjectives;
        _controller.OnGrantRole += OnGrantRole;
        _controller.OnRemoveRole += OnRemoveRole;
    }

    /// <inheritdoc/>
    public override void Opened()
    {
        base.Opened();

        _controller.Open();
        SendMessage(new AdminAntagMenuRefreshMessage());
    }

    /// <inheritdoc/>
    public override void Closed()
    {
        base.Closed();

        _controller.OnClose -= OnWindowClosed;
        _controller.OnRefresh -= OnRefresh;
        _controller.OnAddObjective -= OnAddObjective;
        _controller.OnRequestObjectives -= OnRequestObjectives;
        _controller.OnRemoveObjective -= OnRemoveObjective;
        _controller.OnSetObjectiveTarget -= OnSetObjectiveTarget;
        _controller.OnAddCustomObjective -= OnAddCustomObjective;
        _controller.OnSetObjectiveCompleted -= OnSetObjectiveCompleted;
        _controller.OnRemoveAllObjectives -= OnRemoveAllObjectives;
        _controller.OnGrantRole -= OnGrantRole;
        _controller.OnRemoveRole -= OnRemoveRole;
        _controller.Close();
    }

    /// <inheritdoc/>
    public override void HandleState(EuiStateBase state)
    {
        if (state is AdminAntagMenuEuiState menuState)
            _controller.UpdateState(menuState);
    }

    /// <inheritdoc/>
    public override void HandleMessage(EuiMessageBase msg)
    {
        switch (msg)
        {
            case AdminAntagMenuErrorMessage error:
                _controller.ShowError(error.MessageKey);
                break;
            case AdminAntagMenuObjectivesMessage objectives:
                _controller.UpdateObjectiveOptions(objectives.Mind, objectives.Prototypes);
                break;
        }
    }

    private void OnRefresh()
    {
        SendMessage(new AdminAntagMenuRefreshMessage());
    }

    private void OnAddObjective(NetEntity mind, string prototype)
    {
        SendMessage(new AdminAntagMenuAddObjectiveMessage(mind, prototype));
    }

    private void OnRequestObjectives(NetEntity mind)
    {
        SendMessage(new AdminAntagMenuRequestObjectivesMessage(mind));
    }

    private void OnRemoveObjective(NetEntity mind, NetEntity objective)
    {
        SendMessage(new AdminAntagMenuRemoveObjectiveMessage(mind, objective));
    }

    private void OnSetObjectiveTarget(NetEntity mind, NetEntity objective, int value)
    {
        SendMessage(new AdminAntagMenuSetObjectiveTargetMessage(mind, objective, value));
    }

    private void OnAddCustomObjective(NetEntity mind, string title, string description)
    {
        SendMessage(new AdminAntagMenuAddCustomObjectiveMessage(mind, title, description));
    }

    private void OnSetObjectiveCompleted(NetEntity mind, NetEntity objective, bool completed)
    {
        SendMessage(new AdminAntagMenuSetObjectiveCompletedMessage(mind, objective, completed));
    }

    private void OnRemoveAllObjectives(NetEntity mind)
    {
        SendMessage(new AdminAntagMenuRemoveAllObjectivesMessage(mind));
    }

    private void OnGrantRole(NetEntity mind, string antag)
    {
        SendMessage(new AdminAntagMenuGrantRoleMessage(mind, antag));
    }

    private void OnRemoveRole(NetEntity mind, string antag)
    {
        SendMessage(new AdminAntagMenuRemoveRoleMessage(mind, antag));
    }

    private void OnWindowClosed()
    {
        SendMessage(new CloseEuiMessage());
    }
}

using System.Linq;
using Content.Shared._Aquila.Administration.AntagMenu.DataDefinitions;
using Content.Shared._Aquila.Administration.AntagMenu.Eui;
using Content.Shared.Roles;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared.Prototypes;
using static Robust.Client.UserInterface.Control;

namespace Content.Client._Aquila.Administration.AntagMenu.UI;

/// <summary>
/// Хранит состояние окна меню антагонистов и связывает элементы окна с запросами к серверу.
/// </summary>
public sealed class AdminAntagMenuUIController : UIController
{
    [Dependency] private readonly IPrototypeManager _prototypes = default!;

    private static readonly LocId CountText = "admin-antag-menu-count";
    private static readonly LocId UsernameText = "admin-antag-menu-username";
    private static readonly LocId RolesText = "admin-antag-menu-roles";
    private static readonly LocId NoRolesText = "admin-antag-menu-no-roles";
    private static readonly LocId EntryText = "admin-antag-menu-entry";
    private static readonly LocId EntryRolesText = "admin-antag-menu-entry-roles";
    private static readonly LocId UnknownNameText = "admin-antag-menu-unknown-name";
    private static readonly LocId ObjectiveCountText = "admin-antag-menu-objective-count";
    private static readonly LocId ObjectiveProgressText = "admin-antag-menu-objective-progress";
    private static readonly LocId ObjectiveSetText = "admin-antag-menu-objective-set";
    private static readonly LocId ObjectiveMinusText = "admin-antag-menu-objective-minus";
    private static readonly LocId ObjectivePlusText = "admin-antag-menu-objective-plus";
    private static readonly LocId ObjectiveRemoveText = "admin-antag-menu-objective-remove";
    private static readonly LocId ObjectiveCompletedText = "admin-antag-menu-objective-completed";
    private static readonly LocId ObjectiveNotCompletedText = "admin-antag-menu-objective-not-completed";
    private static readonly LocId ErrorEmptyCustomObjective = "admin-antag-menu-error-empty-objective";

    private readonly List<string> _grantRoleIds = new();
    private readonly List<string> _objectivePrototypeIds = new();
    private readonly List<string> _removeRoleIds = new();
    private readonly Dictionary<Button, NetEntity> _mindButtons = new();
    private AdminAntagMenuWindow? _window;
    private AdminAntagMenuEuiState? _state;
    private NetEntity? _selectedMind;
    private string? _grantRoleId;
    private string? _removeRoleId;
    private string? _objectivePrototypeId;
    private bool _showAll;

    /// <summary>
    /// Окно меню закрыто пользователем.
    /// </summary>
    public event Action? OnClose;

    /// <summary>
    /// Запрос на повторную сборку состояния.
    /// </summary>
    public event Action? OnRefresh;

    /// <summary>
    /// Просьба прислать цели, которые подходят выбранному разуму.
    /// </summary>
    public event Action<NetEntity>? OnRequestObjectives;

    /// <summary>
    /// Просьба выдать выбранному разуму цель из прототипа.
    /// </summary>
    public event Action<NetEntity, string>? OnAddObjective;

    /// <summary>
    /// Просьба удалить цель разума.
    /// </summary>
    public event Action<NetEntity, NetEntity>? OnRemoveObjective;

    /// <summary>
    /// Просьба задать требуемое значение числовой цели.
    /// </summary>
    public event Action<NetEntity, NetEntity, int>? OnSetObjectiveTarget;

    /// <summary>
    /// Просьба добавить разуму кастомную цель с названием и описанием.
    /// </summary>
    public event Action<NetEntity, string, string>? OnAddCustomObjective;

    /// <summary>
    /// Просьба отметить кастомную цель выполненной или невыполненной.
    /// </summary>
    public event Action<NetEntity, NetEntity, bool>? OnSetObjectiveCompleted;

    /// <summary>
    /// Просьба удалить все цели разума.
    /// </summary>
    public event Action<NetEntity>? OnRemoveAllObjectives;

    /// <summary>
    /// Просьба выдать разуму антагонистскую роль.
    /// </summary>
    public event Action<NetEntity, string>? OnGrantRole;

    /// <summary>
    /// Просьба снять с разума антагонистскую роль.
    /// </summary>
    public event Action<NetEntity, string>? OnRemoveRole;

    /// <summary>
    /// Создаёт окно меню при необходимости, подключает обработчики элементов и открывает окно по центру экрана.
    /// </summary>
    public void Open()
    {
        if (_window is { } openWindow)
        {
            openWindow.OpenCentered();
            return;
        }

        ResetState();

        var window = new AdminAntagMenuWindow();
        _window = window;

        window.OnClose += OnWindowClosed;
        window.ShowAllCheckBox.OnToggled += OnShowAllToggled;
        window.RefreshButton.OnPressed += OnRefreshPressed;
        window.GrantRoleButton.OnPressed += OnGrantRolePressed;
        window.RemoveRoleButton.OnPressed += OnRemoveRolePressed;
        window.RemoveAllObjectivesButton.OnPressed += OnRemoveAllObjectivesPressed;
        window.AddObjectiveButton.OnPressed += OnAddObjectivePressed;
        window.AddCustomObjectiveButton.OnPressed += OnAddCustomObjectivePressed;
        window.AddObjectiveOption.Filterable = true;
        window.AddObjectiveOption.OnItemSelected += OnObjectiveOptionSelected;
        window.GrantRoleOption.OnItemSelected += OnGrantRoleOptionSelected;
        window.RemoveRoleOption.OnItemSelected += OnRemoveRoleOptionSelected;

        window.OpenCentered();
    }

    /// <summary>
    /// Отключает обработчики элементов и закрывает окно меню.
    /// </summary>
    public void Close()
    {
        if (_window is not { } window)
            return;

        window.OnClose -= OnWindowClosed;
        window.ShowAllCheckBox.OnToggled -= OnShowAllToggled;
        window.RefreshButton.OnPressed -= OnRefreshPressed;
        window.GrantRoleButton.OnPressed -= OnGrantRolePressed;
        window.RemoveRoleButton.OnPressed -= OnRemoveRolePressed;
        window.RemoveAllObjectivesButton.OnPressed -= OnRemoveAllObjectivesPressed;
        window.AddObjectiveButton.OnPressed -= OnAddObjectivePressed;
        window.AddCustomObjectiveButton.OnPressed -= OnAddCustomObjectivePressed;
        window.AddObjectiveOption.OnItemSelected -= OnObjectiveOptionSelected;
        window.GrantRoleOption.OnItemSelected -= OnGrantRoleOptionSelected;
        window.RemoveRoleOption.OnItemSelected -= OnRemoveRoleOptionSelected;

        _window = null;
        window.Close();
    }

    /// <summary>
    /// Обновляет список разумов, ролей и целей по новому состоянию.
    /// </summary>
    public void UpdateState(AdminAntagMenuEuiState state)
    {
        if (_window is not { } window)
            return;

        _state = state;

        if (_selectedMind != null && state.Minds.All(mind => mind.Mind != _selectedMind))
            _selectedMind = null;

        PopulateMinds();
        PopulateDetails();

        if (_selectedMind is { } mind)
            OnRequestObjectives?.Invoke(mind);
    }

    /// <summary>
    /// Показывает текст ошибки, полученный с сервера.
    /// </summary>
    public void ShowError(LocId messageKey)
    {
        if (_window is not { } window)
            return;

        window.StatusLabel.Text = Loc.GetString(messageKey);
        window.StatusLabel.Visible = true;
    }

    /// <summary>
    /// Заполняет список доступными целями, которые прислал сервер.
    /// </summary>
    public void UpdateObjectiveOptions(NetEntity mind, IReadOnlyList<string> prototypes)
    {
        if (_window is not { } window || _selectedMind != mind)
            return;

        _objectivePrototypeIds.Clear();
        _objectivePrototypeIds.AddRange(prototypes);

        window.AddObjectiveOption.Clear();
        for (var i = 0; i < prototypes.Count; i++)
            window.AddObjectiveOption.AddItem(GetObjectiveName(prototypes[i]), i);

        var selected = _objectivePrototypeId == null
            ? -1
            : _objectivePrototypeIds.IndexOf(_objectivePrototypeId);

        if (selected >= 0)
            window.AddObjectiveOption.Select(selected);
        else
            _objectivePrototypeId = prototypes.Count > 0 ? prototypes[0] : null;

        var hasOptions = prototypes.Count > 0;
        window.AddObjectiveOption.Disabled = !hasOptions;
        window.AddObjectiveButton.Disabled = !hasOptions;
    }

    private void OnWindowClosed()
    {
        OnClose?.Invoke();
    }

    private void OnShowAllToggled(BaseButton.ButtonToggledEventArgs args)
    {
        ClearError();
        _showAll = args.Pressed;
        PopulateMinds();
    }

    private void OnRefreshPressed(BaseButton.ButtonEventArgs args)
    {
        ClearError();
        OnRefresh?.Invoke();
    }

    private void OnGrantRolePressed(BaseButton.ButtonEventArgs args)
    {
        ClearError();
        GrantSelectedRole();
    }

    private void OnRemoveRolePressed(BaseButton.ButtonEventArgs args)
    {
        ClearError();
        RemoveSelectedRole();
    }

    private void OnRemoveAllObjectivesPressed(BaseButton.ButtonEventArgs args)
    {
        ClearError();
        RemoveAllSelectedObjectives();
    }

    private void OnAddObjectivePressed(BaseButton.ButtonEventArgs args)
    {
        ClearError();
        AddSelectedObjective();
    }

    private void OnAddCustomObjectivePressed(BaseButton.ButtonEventArgs args)
    {
        ClearError();
        AddCustomObjective();
    }

    private void OnObjectiveOptionSelected(OptionButton.ItemSelectedEventArgs args)
    {
        if (_window is not { } window)
            return;

        ClearError();
        window.AddObjectiveOption.SelectId(args.Id);
        if (args.Id >= 0 && args.Id < _objectivePrototypeIds.Count)
            _objectivePrototypeId = _objectivePrototypeIds[args.Id];
    }

    private void OnGrantRoleOptionSelected(OptionButton.ItemSelectedEventArgs args)
    {
        if (_window is not { } window)
            return;

        ClearError();
        window.GrantRoleOption.SelectId(args.Id);
        if (args.Id >= 0 && args.Id < _grantRoleIds.Count)
            _grantRoleId = _grantRoleIds[args.Id];
    }

    private void OnRemoveRoleOptionSelected(OptionButton.ItemSelectedEventArgs args)
    {
        if (_window is not { } window)
            return;

        ClearError();
        window.RemoveRoleOption.SelectId(args.Id);
        if (args.Id >= 0 && args.Id < _removeRoleIds.Count)
            _removeRoleId = _removeRoleIds[args.Id];
    }

    private void ResetState()
    {
        _state = null;
        _selectedMind = null;
        _grantRoleId = null;
        _removeRoleId = null;
        _objectivePrototypeId = null;
        _showAll = false;
        _grantRoleIds.Clear();
        _objectivePrototypeIds.Clear();
        _removeRoleIds.Clear();
        _mindButtons.Clear();
    }

    private void PopulateMinds()
    {
        if (_window is not { } window)
            return;

        window.AntagsList.RemoveAllChildren();
        _mindButtons.Clear();
        if (_state == null)
            return;

        var antags = _state.Minds.Count(mind => mind.Roles.Count > 0);
        window.CountLabel.Text = Loc.GetString(CountText, ("antags", antags), ("total", _state.Minds.Count));

        var shown = _state.Minds.Where(mind => _showAll || mind.Roles.Count > 0).ToList();
        window.NoAntagsLabel.Visible = shown.Count == 0;

        foreach (var mind in shown)
        {
            var text = GetMindLabel(mind);
            var button = new Button
            {
                Text = text,
                ToolTip = text,
                ToggleMode = true,
                Pressed = mind.Mind == _selectedMind,
                ClipText = true,
                HorizontalExpand = true,
            };
            var netMind = mind.Mind;
            button.OnPressed += _ => SelectMind(netMind);
            _mindButtons.Add(button, netMind);
            window.AntagsList.AddChild(button);
        }
    }

    private void SelectMind(NetEntity mind)
    {
        if (_window is not { } window)
            return;

        ClearError();
        var changed = _selectedMind != mind;
        _selectedMind = mind;
        foreach (var (button, netMind) in _mindButtons)
            button.Pressed = netMind == mind;

        if (changed)
        {
            _objectivePrototypeId = null;
            _objectivePrototypeIds.Clear();
            window.AddObjectiveOption.Clear();
            window.AddObjectiveOption.Disabled = true;
            window.AddObjectiveButton.Disabled = true;
            OnRequestObjectives?.Invoke(mind);
        }

        PopulateDetails();
    }

    private void ClearError()
    {
        if (_window is { } window)
            window.StatusLabel.Visible = false;
    }

    private void PopulateDetails()
    {
        if (_window is not { } window)
            return;

        var mind = _selectedMind is { } selected
            ? _state?.Minds.Find(entry => entry.Mind == selected)
            : null;

        window.AddCustomObjectiveButton.Disabled = mind == null;

        if (mind == null)
        {
            window.NoSelectionLabel.Visible = true;
            window.DetailsContainer.Visible = false;
            return;
        }

        window.NoSelectionLabel.Visible = false;
        window.DetailsContainer.Visible = true;

        window.NameLabel.Text = GetMindName(mind);
        window.UsernameLabel.Text = mind.Username.Length > 0
            ? Loc.GetString(UsernameText, ("username", mind.Username))
            : string.Empty;
        window.UsernameLabel.Visible = mind.Username.Length > 0;

        var roles = mind.Roles.Select(GetAntagName).ToList();
        window.RolesLabel.Text = roles.Count > 0
            ? Loc.GetString(RolesText, ("roles", string.Join(", ", roles)))
            : Loc.GetString(NoRolesText);

        PopulateGrantRole(mind);
        PopulateRemoveRole(mind);
        PopulateObjectives(mind);
    }

    private void PopulateGrantRole(AdminAntagMenuMindData mind)
    {
        if (_window is not { } window)
            return;

        window.GrantRoleOption.Clear();
        _grantRoleIds.Clear();

        if (_state != null)
        {
            foreach (var antag in _state.GrantableAntags)
            {
                if (mind.Roles.Contains(antag))
                    continue;

                _grantRoleIds.Add(antag);
                window.GrantRoleOption.AddItem(GetAntagName(antag), _grantRoleIds.Count - 1);
            }
        }

        var selected = _grantRoleId == null ? -1 : _grantRoleIds.IndexOf(_grantRoleId);
        if (selected >= 0)
            window.GrantRoleOption.Select(selected);
        else
            _grantRoleId = _grantRoleIds.Count > 0 ? _grantRoleIds[0] : null;

        var hasOptions = _grantRoleIds.Count > 0;
        window.GrantRoleOption.Disabled = !hasOptions;
        window.GrantRoleButton.Disabled = !hasOptions;
    }

    private void PopulateRemoveRole(AdminAntagMenuMindData mind)
    {
        if (_window is not { } window)
            return;

        window.RemoveRoleOption.Clear();
        _removeRoleIds.Clear();

        foreach (var antag in mind.Roles)
        {
            _removeRoleIds.Add(antag);
            window.RemoveRoleOption.AddItem(GetAntagName(antag), _removeRoleIds.Count - 1);
        }

        var selected = _removeRoleId == null ? -1 : _removeRoleIds.IndexOf(_removeRoleId);
        if (selected >= 0)
            window.RemoveRoleOption.Select(selected);
        else
            _removeRoleId = _removeRoleIds.Count > 0 ? _removeRoleIds[0] : null;

        var hasOptions = _removeRoleIds.Count > 0;
        window.RemoveRoleOption.Disabled = !hasOptions;
        window.RemoveRoleButton.Disabled = !hasOptions;
    }

    private void PopulateObjectives(AdminAntagMenuMindData mind)
    {
        if (_window is not { } window)
            return;

        window.ObjectivesList.RemoveAllChildren();
        window.NoObjectivesLabel.Visible = mind.Objectives.Count == 0;
        window.RemoveAllObjectivesButton.Disabled = mind.Objectives.Count == 0;

        foreach (var objective in mind.Objectives)
            window.ObjectivesList.AddChild(CreateObjectiveRow(mind, objective));
    }

    private Control CreateObjectiveRow(AdminAntagMenuMindData mind, AdminAntagMenuObjectiveData objective)
    {
        var name = objective.Title.Length > 0 ? objective.Title : GetObjectiveName(objective.Prototype);
        var percent = (int) MathF.Round(Math.Clamp(objective.Progress, 0f, 1f) * 100f);

        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };

        row.AddChild(new Label
        {
            Text = name,
            ClipText = true,
            HorizontalExpand = true,
            VerticalAlignment = VAlignment.Center,
            ToolTip = objective.Description.Length > 0 ? objective.Description : name,
        });

        if (objective.IsCustom)
        {
            var completed = objective.Completed;
            var toggle = new Button
            {
                Text = Loc.GetString(completed ? ObjectiveCompletedText : ObjectiveNotCompletedText),
            };
            toggle.OnPressed += _ => OnSetObjectiveCompleted?.Invoke(mind.Mind, objective.Objective, !completed);
            row.AddChild(toggle);
        }
        else if (objective.Target is { } target)
        {
            var current = objective.Current ?? 0;
            row.AddChild(new Label
            {
                Text = Loc.GetString(ObjectiveCountText, ("current", current), ("target", target)),
                MinWidth = 64,
                VerticalAlignment = VAlignment.Center,
            });

            var input = new LineEdit
            {
                Text = target.ToString(),
                MinWidth = 56,
                ToolTip = Loc.GetString(ObjectiveProgressText, ("percent", percent)),
            };
            row.AddChild(input);

            var set = new Button { Text = Loc.GetString(ObjectiveSetText) };
            set.OnPressed += _ =>
            {
                if (int.TryParse(input.Text, out var value))
                    OnSetObjectiveTarget?.Invoke(mind.Mind, objective.Objective, value);
            };
            row.AddChild(set);

            var minus = new Button
            {
                Text = Loc.GetString(ObjectiveMinusText),
                ToolTip = Loc.GetString(ObjectiveProgressText, ("percent", percent)),
            };
            minus.OnPressed += _ =>
                OnSetObjectiveTarget?.Invoke(mind.Mind, objective.Objective, Math.Max(1, target - 1));
            row.AddChild(minus);

            var plus = new Button { Text = Loc.GetString(ObjectivePlusText) };
            plus.OnPressed += _ => OnSetObjectiveTarget?.Invoke(mind.Mind, objective.Objective, target + 1);
            row.AddChild(plus);
        }
        else
        {
            row.AddChild(new Label
            {
                Text = Loc.GetString(ObjectiveProgressText, ("percent", percent)),
                MinWidth = 64,
                VerticalAlignment = VAlignment.Center,
            });
        }

        var remove = new Button { Text = Loc.GetString(ObjectiveRemoveText) };
        remove.OnPressed += _ => OnRemoveObjective?.Invoke(mind.Mind, objective.Objective);
        row.AddChild(remove);

        return row;
    }

    private void AddSelectedObjective()
    {
        if (_selectedMind is not { } mind || _objectivePrototypeId == null)
            return;

        OnAddObjective?.Invoke(mind, _objectivePrototypeId);
    }

    private void AddCustomObjective()
    {
        if (_window is not { } window || _selectedMind is not { } mind)
            return;

        var title = window.CustomObjectiveTitleEdit.Text.Trim();
        var description = window.CustomObjectiveDescriptionEdit.Text.Trim();
        if (title.Length == 0)
        {
            ShowError(ErrorEmptyCustomObjective);
            return;
        }

        OnAddCustomObjective?.Invoke(mind, title, description);
    }

    private void RemoveAllSelectedObjectives()
    {
        if (_selectedMind is { } mind)
            OnRemoveAllObjectives?.Invoke(mind);
    }

    private void GrantSelectedRole()
    {
        if (_selectedMind is not { } mind || _grantRoleId == null)
            return;

        OnGrantRole?.Invoke(mind, _grantRoleId);
    }

    private void RemoveSelectedRole()
    {
        if (_selectedMind is not { } mind || _removeRoleId == null)
            return;

        OnRemoveRole?.Invoke(mind, _removeRoleId);
    }

    private string GetMindLabel(AdminAntagMenuMindData mind)
    {
        var name = GetMindName(mind);
        if (mind.Username.Length > 0)
            name = Loc.GetString(EntryText, ("name", name), ("username", mind.Username));

        if (mind.Roles.Count == 0)
            return name;

        var roles = string.Join(", ", mind.Roles.Select(GetAntagName));
        return Loc.GetString(EntryRolesText, ("name", name), ("roles", roles));
    }

    private static string GetMindName(AdminAntagMenuMindData mind)
    {
        return mind.Name.Length > 0 ? mind.Name : Loc.GetString(UnknownNameText);
    }

    private string GetAntagName(string antag)
    {
        return _prototypes.TryIndex<AntagPrototype>(antag, out var prototype)
            ? Loc.GetString(prototype.Name)
            : antag;
    }

    private string GetObjectiveName(string prototype)
    {
        return _prototypes.TryIndex<EntityPrototype>(prototype, out var entityPrototype)
            ? entityPrototype.Name
            : prototype;
    }
}

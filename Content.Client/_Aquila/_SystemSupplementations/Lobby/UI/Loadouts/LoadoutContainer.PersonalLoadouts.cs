using Robust.Client.UserInterface.Controls;

namespace Content.Client.Lobby.UI.Loadouts;

public sealed partial class LoadoutContainer
{
    private static readonly LocId ReplaceOldLabel = "loadout-personal-replace-old";
    private static readonly LocId ReplaceOldTooltip = "loadout-personal-replace-old-tooltip";

    /// <summary>
    /// Событие переключения галочки замены старой вещи в слоте.
    /// </summary>
    public event Action<bool>? OnReplaceToggled;

    /// <summary>
    /// Добавляет галочку выбора замены старой вещи между кнопкой выбора и спрайтом.
    /// </summary>
    public void SetupPersonalReplace(bool replaceOld, bool enabled)
    {
        var checkBox = new CheckBox
        {
            Text = Loc.GetString(ReplaceOldLabel),
            ToolTip = Loc.GetString(ReplaceOldTooltip),
            Pressed = replaceOld,
            Disabled = !enabled,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0),
        };

        AddChild(checkBox);
        checkBox.SetPositionInParent(1);
        checkBox.OnToggled += args => OnReplaceToggled?.Invoke(args.Pressed);
    }
}

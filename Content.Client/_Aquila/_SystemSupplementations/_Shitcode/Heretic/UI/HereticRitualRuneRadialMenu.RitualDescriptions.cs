using System.Numerics;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared.Heretic.Prototypes;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Shitcode.Heretic.UI;

public sealed partial class HereticRitualRuneRadialMenu
{
    private const float RitualHintOffset = 40f;
    private const float RitualHintSize = 20f;
    private const float RitualTooltipMaxWidth = 400f;

    private void AddRitualDescriptionHint(HereticRitualMenuButton button, HereticRitualPrototype ritual, RadialContainer container)
    {
        if (string.IsNullOrWhiteSpace(ritual.LocDesc))
            return;

        var description = Loc.GetString(ritual.LocDesc);
        if (string.IsNullOrWhiteSpace(description))
            return;

        var name = Loc.GetString(ritual.LocName);
        var direction = GetRitualHintDirection(container, container.ChildCount - 1, container.ChildCount);
        var hintPosition = button.SetSize * 0.5f + direction * RitualHintOffset - new Vector2(RitualHintSize * 0.5f);

        var hint = new PanelContainer
        {
            SetSize = new Vector2(RitualHintSize),
            HorizontalAlignment = Control.HAlignment.Left,
            VerticalAlignment = Control.VAlignment.Top,
            Margin = new Thickness(hintPosition.X, hintPosition.Y, 0f, 0f),
            MouseFilter = Control.MouseFilterMode.Pass,
            TooltipSupplier = _ => CreateRitualDescriptionTooltip(name, description),
        };
        hint.SetOnlyStyleClass(StyleClass.PanelDark);

        var questionMark = new Label
        {
            Text = "?",
            HorizontalAlignment = Control.HAlignment.Center,
            VerticalAlignment = Control.VAlignment.Center,
        };
        questionMark.SetOnlyStyleClass(StyleClass.LabelKeyText);

        hint.AddChild(questionMark);
        button.AddChild(hint);
    }

    private static Vector2 GetRitualHintDirection(RadialContainer container, int index, int count)
    {
        var arc = container.AngularRange.Y - container.AngularRange.X;
        if (arc < 0f)
            arc += MathF.Tau;

        var antiClockwise = container.RadialAlignment == RadialContainer.RAlignment.AntiClockwise;
        if (antiClockwise)
            arc = MathF.Tau - arc;

        var childMod = MathHelper.CloseTo(arc, MathF.Tau, 0.01f) ? 0 : 1;
        var separation = arc / (count - childMod) * (antiClockwise ? -1f : 1f);
        var angle = container.AngularRange.X + separation * (index + 0.5f) + MathF.PI * 0.5f;

        return new Vector2(MathF.Cos(angle), -MathF.Sin(angle));
    }

    private static Control CreateRitualDescriptionTooltip(string name, string description)
    {
        var content = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
        };

        var title = new RichTextLabel
        {
            MaxWidth = RitualTooltipMaxWidth,
        };
        title.SetOnlyStyleClass(StyleClass.TooltipTitle);
        title.SetMessage(FormattedMessage.FromUnformatted(name));
        content.AddChild(title);

        var descriptionLabel = new RichTextLabel
        {
            MaxWidth = RitualTooltipMaxWidth,
        };
        descriptionLabel.SetOnlyStyleClass(StyleClass.TooltipDesc);
        descriptionLabel.SetMessage(FormattedMessage.FromUnformatted(description));
        content.AddChild(descriptionLabel);

        var tooltip = new PanelContainer();
        tooltip.SetOnlyStyleClass(StyleClass.TooltipPanel);
        tooltip.AddChild(content);

        return tooltip;
    }
}

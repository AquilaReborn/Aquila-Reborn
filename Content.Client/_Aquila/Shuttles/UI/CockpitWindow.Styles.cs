using Content.Client.Stylesheets;
using Content.Client.Stylesheets.Palette;
using Content.Client.UserInterface.Controls;
using Content.Shared.Shuttles.Systems;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.StylesheetHelpers;

namespace Content.Client._Aquila.Shuttles.UI;

public sealed partial class CockpitWindow
{
    private static readonly Color BezelColor = Color.FromHex("#171E1D");
    private static readonly Color PanelColor = Color.FromHex("#242C2A");
    private static readonly Color BorderColor = Color.FromHex("#45534D");
    private static readonly Color TextColor = Color.FromHex("#D4E4D8");
    private static readonly Color SectionColor = Color.FromHex("#A8C0AF");
    private static readonly Color ActiveText = Color.InterpolateBetween(Palettes.Green.Base, TextColor, 0.65f);
    private static readonly Color WaitingText = Color.InterpolateBetween(Palettes.Amber.Base, TextColor, 0.4f);
    private static readonly Color WarningText = Color.InterpolateBetween(Palettes.Red.Base, TextColor, 0.6f);

    private readonly StyleBoxFlat _ftlProgressFill = new(Palettes.Green.Base)
    {
        Padding = new Thickness(1),
    };

    private void ApplyStyles()
    {
        var bezel = CreatePanel(BezelColor);
        var panel = CreatePanel(PanelColor);
        var progressTrack = CreatePanel(BezelColor);
        progressTrack.SetContentMarginOverride(StyleBox.Margin.Vertical, 14.5f);

        HeaderBar.PanelOverride = panel;
        LeftPanel.PanelOverride = panel;
        RightPanel.PanelOverride = panel;
        RadarPanel.PanelOverride = bezel;

        var rules = new List<StyleRule>(UserInterfaceManager.Stylesheet?.Rules ?? Array.Empty<StyleRule>())
        {
            Element<PanelContainer>().Class(StyleClass.BackgroundPanel)
                .Prop(PanelContainer.StylePropertyPanel, bezel)
                .Prop(StylePropertyModulateSelf, Color.White),
            Element<PanelContainer>().Class("WindowHeadingBackground")
                .Prop(PanelContainer.StylePropertyPanel, panel),
            Element<PanelContainer>().Class(StyleNano.ClassLowDivider)
                .Prop(PanelContainer.StylePropertyPanel, new StyleBoxFlat(BorderColor)),
            Element<Label>().Prop(Label.StylePropertyFontColor, TextColor),
            Element<Label>().Class("FancyWindowTitle").Prop(Label.StylePropertyFontColor, TextColor),
            Element<Label>().Class(StyleClass.LabelSubText).Prop(Label.StylePropertyFontColor, SectionColor),
            Child().Parent(Element<StripeBack>()).Child(Element<Label>())
                .Prop(Label.StylePropertyFontColor, SectionColor),
            Element<StripeBack>()
                .Prop(StripeBack.StylePropertyBackground, new StyleBoxFlat(PanelColor))
                .Prop(StripeBack.StylePropertyBorderColor, BorderColor),
            Element<ProgressBar>().Prop(ProgressBar.StylePropertyBackground, progressTrack),
            ButtonStyle(ContainerButton.StylePseudoClassNormal, Color.FromHex("#47554F"), Color.FromHex("#66786F")),
            ButtonStyle(ContainerButton.StylePseudoClassHover, Color.FromHex("#55665D"), Color.FromHex("#8FA79A")),
            ButtonStyle(ContainerButton.StylePseudoClassPressed, Palettes.Green.BackgroundLight, Palettes.Green.Base),
            ButtonStyle(ContainerButton.StylePseudoClassDisabled, Color.FromHex("#303936"), BorderColor),
            ButtonStyle(ContainerButton.StylePseudoClassNormal, Palettes.Amber.Background, Palettes.Amber.Base)
                .Class(StyleClass.Highlight),
            ButtonStyle(ContainerButton.StylePseudoClassHover, Palettes.Amber.BackgroundLight, Palettes.Amber.Base)
                .Class(StyleClass.Highlight),
            ButtonStyle(ContainerButton.StylePseudoClassPressed, Palettes.Amber.BackgroundDark, Palettes.Amber.Base)
                .Class(StyleClass.Highlight),
        };

        ((Control) this).Stylesheet = new Stylesheet(rules);
        FTLBar.ForegroundStyleBoxOverride = _ftlProgressFill;
        MapScreen.SetCockpitProgressStyle(_ftlProgressFill);
        NavRadar.UseCockpitPalette();
        MapScreen.UseCockpitPalette();
    }

    private static StyleBoxFlat CreatePanel(Color background)
    {
        return new StyleBoxFlat(background)
        {
            BorderColor = BorderColor,
            BorderThickness = new Thickness(1),
        };
    }

    private static MutableSelectorElement ButtonStyle(string state, Color background, Color border)
    {
        var box = new StyleBoxFlat(background)
        {
            BorderColor = border,
            BorderThickness = new Thickness(1),
        };
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);

        var rule = Element<ContainerButton>().Class(ContainerButton.StyleClassButton).Pseudo(state);
        rule.Prop(ContainerButton.StylePropertyStyleBox, box);
        rule.Prop(StylePropertyModulateSelf, Color.White);
        return rule;
    }

    private void UpdateFTLReadoutStyle(FTLState state)
    {
        var (fill, text) = state switch
        {
            FTLState.Available or FTLState.Travelling => (Palettes.Green.Base, ActiveText),
            FTLState.Starting or FTLState.Arriving or FTLState.Cooldown => (Palettes.Amber.Base, WaitingText),
            _ => (Palettes.Red.Base, WarningText),
        };

        _ftlProgressFill.BackgroundColor = fill;
        FtlStateLabel.FontColorOverride = text;
        FtlStateLabelDetail.FontColorOverride = text;
        MapScreen.SetCockpitFTLReadoutColor(text);
    }

    private void UpdateEngineReadoutStyle(bool enabled)
    {
        var text = enabled ? ActiveText : SectionColor;
        EngineStateLabel.FontColorOverride = text;
        EngineStatusLabel.FontColorOverride = text;
    }

    private void UpdateAutoDockStyle(bool active)
    {
        if (active)
            DockButton.AddStyleClass(StyleClass.Highlight);
        else
            DockButton.RemoveStyleClass(StyleClass.Highlight);
    }
}

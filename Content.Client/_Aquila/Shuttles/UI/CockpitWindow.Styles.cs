using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Client.Stylesheets.Palette;
using Content.Client.UserInterface.Controls;
using Content.Shared.Shuttles.Systems;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.StylesheetHelpers;

namespace Content.Client._Aquila.Shuttles.UI;

public sealed partial class CockpitWindow
{
    [Dependency] private readonly IResourceCache _resourceCache = default!;

    private const string CockpitButtonClass = "CockpitButton";

    private const string ButtonNormalTexturePath = "/Textures/_Aquila/Interface/Cockpit/button_normal.png";
    private const string ButtonHoverTexturePath = "/Textures/_Aquila/Interface/Cockpit/button_hover.png";
    private const string ButtonPressedTexturePath = "/Textures/_Aquila/Interface/Cockpit/button_pressed.png";
    private const string ButtonDisabledTexturePath = "/Textures/_Aquila/Interface/Cockpit/button_disabled.png";

    private const string PixelFontPath = "/Fonts/_Goobstation/Bekoha/Freezeframe-Cond-Bold.ttf";
    private const string CyrillicFontPath = "/Fonts/_CorvaxGoob/Grand9KCyrillic/Grand9KPixelCyrillic.ttf";

    private static readonly Color BezelColor = Color.FromHex("#171E1D");
    private static readonly Color PanelColor = Color.FromHex("#242C2A");
    private static readonly Color BorderColor = Color.FromHex("#45534D");
    private static readonly Color TextColor = Color.FromHex("#D4E4D8");
    private static readonly Color SectionColor = Color.FromHex("#A8C0AF");
    private static readonly Color ActiveText = Color.InterpolateBetween(Palettes.Green.Base, TextColor, 0.65f);
    private static readonly Color WaitingText = Color.InterpolateBetween(Palettes.Amber.Base, TextColor, 0.4f);
    private static readonly Color WarningText = Color.InterpolateBetween(Palettes.Red.Base, TextColor, 0.6f);
    private static readonly Color ButtonTextDark = Color.FromHex("#1B211E");
    private static readonly Color ButtonTextLight = Color.FromHex("#E8E2D0");
    private static readonly Color ButtonTextDisabled = Color.FromHex("#E8E2D0A0");

    private readonly StyleBoxFlat _ftlProgressFill = new(Palettes.Green.Base)
    {
        Padding = new Thickness(1),
    };

    private void ApplyStyles()
    {
        var pixelFont = CreatePixelFont(10);
        var titleFont = CreatePixelFont(14);

        var staticButtons = new[]
        {
            FTLMapButton, DockButton, UndockButton, EngineToggle, IFFToggle,
            IFFShuttleToggle, DockToggle, DampenerOff, DampenerOn, AnchorOn,
            DeviceButton1, DeviceButton2, DeviceButton3, DeviceButton4,
        };

        foreach (var button in staticButtons)
            button.Label.VAlign = Label.VAlignMode.Center;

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
            Element<Label>().Font(pixelFont),
            Element<Label>().Class("FancyWindowTitle").Font(titleFont),
            Element<Label>().Class(StyleNano.StyleClassConsoleHeading).Font(titleFont),
            Element<Label>().Class(StyleNano.StyleClassConsoleText).Font(pixelFont),
            Element<Label>().Class(StyleClass.LabelSubText).Font(pixelFont),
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
            ButtonTextureStyle(ContainerButton.StylePseudoClassNormal, ButtonNormalTexturePath),
            ButtonTextureStyle(ContainerButton.StylePseudoClassHover, ButtonHoverTexturePath),
            ButtonTextureStyle(ContainerButton.StylePseudoClassPressed, ButtonPressedTexturePath),
            ButtonTextureStyle(ContainerButton.StylePseudoClassDisabled, ButtonDisabledTexturePath),
            ButtonTextStyle(ContainerButton.StylePseudoClassNormal, ButtonTextDark),
            ButtonTextStyle(ContainerButton.StylePseudoClassHover, ButtonTextDark),
            ButtonTextStyle(ContainerButton.StylePseudoClassPressed, ButtonTextLight),
            ButtonTextStyle(ContainerButton.StylePseudoClassDisabled, ButtonTextDisabled),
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

    private Font CreatePixelFont(int size)
    {
        var pixel = _resourceCache.GetFont(PixelFontPath, size);
        var cyrillic = _resourceCache.GetFont(CyrillicFontPath, size);
        var fallback = _resourceCache.NotoStack(variation: "Bold", size: 11);
        return new StackedFont(pixel, cyrillic, fallback);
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
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, 10);
        box.SetContentMarginOverride(StyleBox.Margin.Top, 1);
        box.SetContentMarginOverride(StyleBox.Margin.Bottom, 5);

        var rule = Element<ContainerButton>().Class(ContainerButton.StyleClassButton).Pseudo(state);
        rule.Prop(ContainerButton.StylePropertyStyleBox, box);
        rule.Prop(StylePropertyModulateSelf, Color.White);
        return rule;
    }

    private MutableSelectorElement ButtonTextureStyle(string state, string texturePath)
    {
        var box = new StyleBoxTexture
        {
            Texture = _resourceCache.GetResource<TextureResource>(texturePath).Texture,
        };
        box.SetPatchMargin(StyleBox.Margin.All, 4);
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, 10);
        box.SetContentMarginOverride(StyleBox.Margin.Top, 1);
        box.SetContentMarginOverride(StyleBox.Margin.Bottom, 5);

        var rule = Element<ContainerButton>().Class(ContainerButton.StyleClassButton).Class(CockpitButtonClass).Pseudo(state);
        rule.Prop(ContainerButton.StylePropertyStyleBox, box);
        rule.Prop(StylePropertyModulateSelf, Color.White);
        return rule;
    }

    private static MutableSelector ButtonTextStyle(string state, Color color)
    {
        return Element<ContainerButton>().Class(ContainerButton.StyleClassButton).Class(CockpitButtonClass)
            .Pseudo(state)
            .ParentOf(Element<Label>())
            .Prop(Label.StylePropertyFontColor, color);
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

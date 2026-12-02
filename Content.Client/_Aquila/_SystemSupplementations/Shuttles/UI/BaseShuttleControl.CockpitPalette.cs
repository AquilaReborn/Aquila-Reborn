using Robust.Client.Graphics;

namespace Content.Client.Shuttles.UI;

public partial class BaseShuttleControl
{
    protected static readonly Color CockpitFieldColor = Color.FromHex("#0B1413");

    private static readonly Color CockpitGridColor = Color.FromHex("#607B70").WithAlpha(0.18f);
    private static readonly Color CockpitRangeRingColor = Color.FromHex("#91A79A").WithAlpha(0.24f);

    protected bool CockpitPaletteEnabled { get; private set; }

    internal void UseCockpitPalette()
    {
        CockpitPaletteEnabled = true;
    }

    private Color GetRangeRingColor(Color defaultColor)
    {
        return CockpitPaletteEnabled ? CockpitRangeRingColor : defaultColor;
    }

    protected Color GetDisplayGridColor(Color defaultColor)
    {
        return CockpitPaletteEnabled ? CockpitGridColor : defaultColor;
    }

    protected void DrawDisplayBacking(DrawingHandleScreen handle)
    {
        if (CockpitPaletteEnabled)
            handle.DrawRect(PixelSizeBox, CockpitFieldColor);
        else
            DrawBacking(handle);
    }
}

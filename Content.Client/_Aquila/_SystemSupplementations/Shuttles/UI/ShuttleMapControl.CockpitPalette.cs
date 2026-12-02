using Robust.Client.Graphics;

namespace Content.Client.Shuttles.UI;

public sealed partial class ShuttleMapControl
{
    private void DrawMapBackground(DrawingHandleScreen handle)
    {
        if (CockpitPaletteEnabled)
            DrawDisplayBacking(handle);

        DrawParallax(handle);

        if (CockpitPaletteEnabled)
            handle.DrawRect(PixelSizeBox, CockpitFieldColor.WithAlpha(0.88f));
    }
}

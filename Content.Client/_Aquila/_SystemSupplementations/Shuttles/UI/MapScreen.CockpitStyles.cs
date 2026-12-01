using Robust.Client.Graphics;

namespace Content.Client.Shuttles.UI;

public sealed partial class MapScreen
{
    /// <summary>
    /// Использует общую с основным экраном заливку индикатора БСС.
    /// </summary>
    internal void SetCockpitProgressStyle(StyleBox progressFill)
    {
        FTLBar.ForegroundStyleBoxOverride = progressFill;
    }

    /// <summary>
    /// Применяет цвет текущего состояния БСС к подписи на карте.
    /// </summary>
    internal void SetCockpitFTLReadoutColor(Color color)
    {
        MapFTLState.FontColorOverride = color;
    }
}

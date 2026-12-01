using Robust.Shared.Configuration;

namespace Content.Shared._Aquila.CCVars;

public sealed partial class AquilaCVars
{
    /// <summary>
    /// Длительность волны сканирования шаттла в секундах.
    /// </summary>
    public static readonly CVarDef<float> ShuttleScanWaveDurationSeconds =
        CVarDef.Create("aquila.shuttle_scan_wave_duration_seconds", 3f, CVar.CLIENTONLY | CVar.ARCHIVE);
}

using Robust.Shared.Configuration;

namespace Content.Shared._Aquila.CCVars;

public sealed partial class AquilaCVars
{
    /// <summary>
    /// Максимальное расстояние в метрах от шаттла до точки автопилота, с которого полёт ещё разрешён.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotMaxDistance =
        CVarDef.Create("aquila.shuttle_autopilot_max_distance", 50f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Максимальная линейная скорость шаттла под управлением автопилота.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotMaxSpeed =
        CVarDef.Create("aquila.shuttle_autopilot_max_speed", 6f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Максимальная угловая скорость шаттла под управлением автопилота.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotMaxAngularSpeed =
        CVarDef.Create("aquila.shuttle_autopilot_max_angular_speed", 0.8f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Допустимое расстояние в метрах до точки, ближе которого автопилот уже не разгоняет шаттл.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotTolerance =
        CVarDef.Create("aquila.shuttle_autopilot_tolerance", 0.2f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Допустимое отклонение угла в радианах, при котором полёт считается завершённым.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotAngleTolerance =
        CVarDef.Create("aquila.shuttle_autopilot_angle_tolerance", 0.05f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Сколько секунд длится полёт под автопилотом, прежде чем отменится сам.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotTimeoutSeconds =
        CVarDef.Create("aquila.shuttle_autopilot_timeout_seconds", 60f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Коэффициент усиления линейной скорости по расстоянию до цели.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotDistanceGain =
        CVarDef.Create("aquila.shuttle_autopilot_distance_gain", 0.8f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Минимальная линейная скорость шаттла под управлением автопилота.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotMinimumSpeed =
        CVarDef.Create("aquila.shuttle_autopilot_minimum_speed", 0.05f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Коэффициент усиления угловой скорости по углу ошибки.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutopilotAngularGain =
        CVarDef.Create("aquila.shuttle_autopilot_angular_gain", 1.5f, CVar.SERVERONLY | CVar.ARCHIVE);
}

using Robust.Shared.Configuration;

namespace Content.Shared._Aquila.CCVars;

public sealed partial class AquilaCVars
{
    /// <summary>
    /// Максимальное расстояние в метрах, с которого шаттл может начать автоматическую подводку к стыковочному порту.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockMaxDistance =
        CVarDef.Create("aquila.shuttle_autodock_max_distance", 50f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Максимальная линейная скорость шаттла при автоматической подводке.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockMaxSpeed =
        CVarDef.Create("aquila.shuttle_autodock_max_speed", 6f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Максимальная угловая скорость шаттла при автоматической подводке.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockMaxAngularSpeed =
        CVarDef.Create("aquila.shuttle_autodock_max_angular_speed", 0.8f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Допустимое расстояние в метрах до точки стыковки, ближе которого автоподводка уже не разгоняет шаттл.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockTolerance =
        CVarDef.Create("aquila.shuttle_autodock_tolerance", 0.2f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Сколько секунд длится автоматическая подводка, прежде чем отменится сама.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockTimeoutSeconds =
        CVarDef.Create("aquila.shuttle_autodock_timeout_seconds", 60f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Коэффициент усиления линейной скорости по расстоянию до цели при автоматической подводке.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockDistanceGain =
        CVarDef.Create("aquila.shuttle_autodock_distance_gain", 0.8f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Минимальная линейная скорость шаттла при автоматической подводке.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockMinimumSpeed =
        CVarDef.Create("aquila.shuttle_autodock_minimum_speed", 0.05f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Коэффициент усиления угловой скорости по углу ошибки при автоматической подводке.
    /// </summary>
    public static readonly CVarDef<float> ShuttleAutoDockAngularGain =
        CVarDef.Create("aquila.shuttle_autodock_angular_gain", 1.5f, CVar.SERVERONLY | CVar.ARCHIVE);
}

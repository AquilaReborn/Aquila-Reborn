using Content.Server._Aquila.Shuttles.Autopilot.Systems;
using Robust.Shared.Map;

namespace Content.Server._Aquila.Shuttles.Autopilot.Components;

/// <summary>
/// Активный полёт шаттла к заданной точке под управлением автопилота.
/// </summary>
[RegisterComponent]
[Access(typeof(ShuttleAutopilotSystem))]
public sealed partial class ShuttleAutopilotComponent : Component
{
    /// <summary>
    /// Точка, в которую должен встать шаттл, в мировых координатах.
    /// </summary>
    public MapCoordinates TargetPosition;

    /// <summary>
    /// Итоговый угол шаттла в мировых координатах.
    /// </summary>
    public Angle TargetRotation;

    /// <summary>
    /// Допустимое расстояние в метрах до цели, ближе которого автопилот уже не разгоняет шаттл.
    /// </summary>
    public float Tolerance;

    /// <summary>
    /// Допустимое отклонение угла в радианах, при котором полёт считается завершённым.
    /// </summary>
    public float AngleTolerance;

    /// <summary>
    /// Максимальная линейная скорость шаттла.
    /// </summary>
    public float MaxSpeed;

    /// <summary>
    /// Минимальная линейная скорость шаттла.
    /// </summary>
    public float MinimumSpeed;

    /// <summary>
    /// Коэффициент усиления линейной скорости по расстоянию до цели.
    /// </summary>
    public float DistanceGain;

    /// <summary>
    /// Максимальная угловая скорость шаттла.
    /// </summary>
    public float MaxAngularSpeed;

    /// <summary>
    /// Коэффициент усиления угловой скорости по углу ошибки.
    /// </summary>
    public float AngularGain;

    /// <summary>
    /// Время, после которого полёт прекращается, если не завершился.
    /// </summary>
    public TimeSpan ExpiresAt;
}

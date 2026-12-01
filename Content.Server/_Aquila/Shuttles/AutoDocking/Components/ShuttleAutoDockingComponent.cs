using Robust.Shared.Map;

namespace Content.Server._Aquila.Shuttles.AutoDocking.Components;

/// <summary>
/// Активная автоматическая подводка шаттла к стыковочному порту.
/// </summary>
[RegisterComponent]
public sealed partial class ShuttleAutoDockingComponent : Component
{
    /// <summary>
    /// Шаттл, который выполняет автоматическую подводку.
    /// </summary>
    public EntityUid Shuttle;
    /// <summary>
    /// Пульт, с которого запущена подводка и который стоит на гриде этого шаттла.
    /// </summary>
    public EntityUid EffectiveConsole;
    /// <summary>
    /// Свой стыковочный порт на шаттле.
    /// </summary>
    public EntityUid OwnDock;
    /// <summary>
    /// Целевой стыковочный порт, к которому ведётся подводка.
    /// </summary>
    public EntityUid TargetDock;
    /// <summary>
    /// Грид, на котором находится целевой порт.
    /// </summary>
    public EntityUid TargetGrid;
    /// <summary>
    /// Пилот, запустивший подводку, или null, если пульт никем не занят.
    /// </summary>
    public EntityUid? Pilot;
    /// <summary>
    /// Точка, в которую должен встать шаттл, в мировых координатах.
    /// </summary>
    public MapCoordinates TargetPosition;
    /// <summary>
    /// Итоговый угол шаттла в мировых координатах.
    /// </summary>
    public Angle TargetRotation;
    /// <summary>
    /// Время, после которого подводка прекращается, если не завершилась.
    /// </summary>
    public TimeSpan ExpiresAt;
}

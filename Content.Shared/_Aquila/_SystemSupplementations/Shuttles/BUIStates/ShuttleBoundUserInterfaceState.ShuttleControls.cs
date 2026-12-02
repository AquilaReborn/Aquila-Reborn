namespace Content.Shared.Shuttles.BUIStates;

public sealed partial class ShuttleBoundUserInterfaceState
{
    /// <summary>
    /// Включены ли двигатели шаттла.
    /// </summary>
    public bool ThrustersEnabled;

    /// <summary>
    /// Активна ли автоматическая подводка к стыковочному порту.
    /// </summary>
    public bool AutoDocking;
}

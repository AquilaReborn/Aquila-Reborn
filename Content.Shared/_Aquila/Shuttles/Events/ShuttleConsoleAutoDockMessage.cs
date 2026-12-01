using Robust.Shared.Serialization;

namespace Content.Shared.Shuttles.Events;

/// <summary>
/// Запрос на автоматическую подводку шаттла к выбранному стыковочному порту.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShuttleConsoleAutoDockMessage : BoundUserInterfaceMessage
{
    /// <summary>
    /// Свой стыковочный порт на шаттле.
    /// </summary>
    public NetEntity OwnDock;
    /// <summary>
    /// Целевой стыковочный порт, к которому нужно подвести шаттл.
    /// </summary>
    public NetEntity TargetDock;

    /// <summary>
    /// Создаёт запрос на подводку с указанными своим и целевым портами.
    /// </summary>
    public ShuttleConsoleAutoDockMessage(NetEntity ownDock, NetEntity targetDock)
    {
        OwnDock = ownDock;
        TargetDock = targetDock;
    }
}

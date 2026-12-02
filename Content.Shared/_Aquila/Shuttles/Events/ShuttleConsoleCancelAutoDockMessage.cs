using Robust.Shared.Serialization;

namespace Content.Shared.Shuttles.Events;

/// <summary>
/// Запрос на отмену автоматической подводки шаттла.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShuttleConsoleCancelAutoDockMessage : BoundUserInterfaceMessage
{
}

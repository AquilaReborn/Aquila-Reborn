using Robust.Shared.Serialization;

namespace Content.Shared.Shuttles.Events;

/// <summary>
/// Запрос на общее включение или отключение двигателей шаттла.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShuttleConsoleToggleThrustersMessage : BoundUserInterfaceMessage
{
}

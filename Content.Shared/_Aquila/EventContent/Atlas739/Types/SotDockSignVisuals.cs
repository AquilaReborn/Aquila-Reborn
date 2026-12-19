// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

[Serializable, NetSerializable]
public enum SotDockSignVisuals : byte
{
    /// <summary>bool: к привязанному доку состыкован корабль.</summary>
    Occupied
}

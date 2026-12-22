// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

/// <summary>Стороны противостояния.</summary>
[Serializable, NetSerializable]
public enum SotSide : byte
{
    Athena,
    Reapers
}

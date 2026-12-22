// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

/// <summary>Состояние стыковочного шлюза верфи.</summary>
[Serializable, NetSerializable]
public enum SotShipyardDockStatus : byte
{
    /// <summary>На гриде консоли нет шлюза верфи своей стороны.</summary>
    Missing,
    /// <summary>Шлюз свободен.</summary>
    Free,
    /// <summary>К шлюзу что-то пристыковано.</summary>
    Occupied
}

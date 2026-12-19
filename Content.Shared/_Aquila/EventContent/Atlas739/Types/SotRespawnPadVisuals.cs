// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

[Serializable, NetSerializable]
public enum SotRespawnPadVisuals : byte
{
    /// <summary>bool: к платформе привязан хотя бы один игрок.</summary>
    Bound,

    /// <summary>bool: платформа включена (для судовой - идёт бой её шаттла).</summary>
    Active
}

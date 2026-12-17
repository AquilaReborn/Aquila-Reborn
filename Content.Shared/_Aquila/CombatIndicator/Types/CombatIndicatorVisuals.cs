using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.CombatIndicator.Types;

/// <summary>
/// Ключи данных внешнего вида индикатора боя.
/// </summary>
[Serializable, NetSerializable]
public enum CombatIndicatorVisuals : byte
{
    /// <summary>
    /// Включён ли индикатор боя.
    /// </summary>
    Active
}

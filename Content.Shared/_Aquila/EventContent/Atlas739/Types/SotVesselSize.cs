// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

/// <summary>Размер корабля в каталоге верфи. Категорий у кораблей нет, только размер.</summary>
[Serializable, NetSerializable]
public enum SotVesselSize : byte
{
    /// <summary>Малый корабль.</summary>
    Small,

    /// <summary>Средний корабль.</summary>
    Medium,

    /// <summary>Большой корабль.</summary>
    Large
}

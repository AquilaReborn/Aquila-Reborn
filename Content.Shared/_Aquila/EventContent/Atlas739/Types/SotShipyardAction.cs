// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

/// <summary>Что делает участник на верфи.</summary>
[Serializable, NetSerializable]
public enum SotShipyardAction : byte
{
    /// <summary>Купить корабль из каталога.</summary>
    Buy,
    /// <summary>Пересоздать стоящий в доке корабль.</summary>
    Recreate,
    /// <summary>Продать купленный корабль.</summary>
    Sell
}

// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

/// <summary>Купленный корабль фракции в списке окна.</summary>
[Serializable, NetSerializable]
public sealed class SotShipyardShipInfo
{
    /// <summary>ID корабля (он же ID песочных часов).</summary>
    public string ShipId = string.Empty;

    /// <summary>ID прототипа корабля из каталога.</summary>
    public string Vessel = string.Empty;

    /// <summary>Цена корабля в кредитах на момент покупки.</summary>
    public int Price;

    /// <summary>Пристыкован к шлюзу верфи (тогда доступно пересоздание).</summary>
    public bool Docked;
}

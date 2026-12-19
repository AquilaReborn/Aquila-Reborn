// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

/// <summary>
///     Просьба выполнить действие. Лидер фракции выполняет его сразу, остальные запускают голосование.
/// </summary>
[Serializable, NetSerializable]
public sealed class SotShipyardRequestMessage : BoundUserInterfaceMessage
{
    /// <summary>Запрошенное действие.</summary>
    public SotShipyardAction Action;

    /// <summary>Для покупки: ID корабля из каталога.</summary>
    public string? Vessel;

    /// <summary>Для покупки: выбранный ID корабля из свободных. Для продажи и пересоздания: ID корабля.</summary>
    public string? ShipId;

    /// <summary>Создаёт просьбу выполнить действие верфи.</summary>
    /// <param name="action">Запрошенное действие.</param>
    /// <param name="vessel">ID прототипа корабля для покупки.</param>
    /// <param name="shipId">ID корабля для покупки, продажи или пересоздания.</param>
    public SotShipyardRequestMessage(SotShipyardAction action, string? vessel = null, string? shipId = null)
    {
        Action = action;
        Vessel = vessel;
        ShipId = shipId;
    }
}

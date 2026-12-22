// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Prototypes;
using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>
///     Метка на гриде корабля, купленного на верфи. Выдаётся сервером при покупке, а не задаётся в YAML.
///     По ней верфь находит корабль своей стороны (продажа, пересоздание, запрет второй покупки).
///     Если корабль уничтожен, грид удаляется вместе с меткой, и верфь ничего не возвращает.
/// </summary>
[RegisterComponent, Access(typeof(SharedSotShipyardSystem))]
public sealed partial class SotPurchasedShipComponent : Component
{
    /// <summary>Сторона фракции, купившая корабль.</summary>
    [DataField]
    public SotSide Side = SotSide.Athena;

    /// <summary>ID корабля (он же ID песочных часов, ShuttleLink), выбранный при покупке. Уникален.</summary>
    [DataField]
    public string ShipId = string.Empty;

    /// <summary>Прототип корабля из каталога верфи.</summary>
    [DataField]
    public ProtoId<SotVesselPrototype> Vessel = default;

    /// <summary>Сколько кредитов заплачено (от этой суммы считаются продажа и пересоздание).</summary>
    [DataField]
    public int Price;
}

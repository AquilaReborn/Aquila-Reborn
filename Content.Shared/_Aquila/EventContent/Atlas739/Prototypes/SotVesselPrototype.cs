// Работа выполнена Claude (Anthropic).
//
// Идея каталога верфи (цена, путь к карте корабля, загрузка грида и стыковка) взята из верфи Frontier Station 14
// (Content.Server/_NF/Shipyard, лицензия AGPL-3.0, https://github.com/new-frontiers-14/frontier-station-14).

using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Aquila.EventContent.Atlas739.Prototypes;

/// <summary>
///     Корабль, который фракция может купить на своей верфи SoT. У каждой фракции свой список (поле Side).
///     Название и описание задаются ключами локализации (sot-shipyard.ftl), а не текстом в YAML.
/// </summary>
[Prototype]
public sealed partial class SotVesselPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Какой фракции продаётся корабль.</summary>
    [DataField(required: true)]
    public SotSide Side;

    /// <summary>Ключ локализации названия.</summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>Ключ локализации описания.</summary>
    [DataField]
    public LocId? Description;

    /// <summary>Размер корабля (влияет только на сортировку в каталоге).</summary>
    [DataField(required: true)]
    public SotVesselSize Size = SotVesselSize.Small;

    /// <summary>Цена в кредитах (списывается с общего счёта фракции).</summary>
    [DataField(required: true)]
    public int Price;

    /// <summary>
    ///     Путь к карте корабля (грид), например /Maps/_Aquila/EventContent/Atlas739/Ships/athena_small.yml.
    ///     На корабле должны стоять стыковочный шлюз (AirlockShuttle) и песочные часы с ShuttleLink.
    /// </summary>
    [DataField(required: true)]
    public ResPath ShuttlePath = default!;
}

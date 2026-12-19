// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>
///     Маркер стыковочного шлюза верфи (вешается на шлюз с компонентом Docking, см. SotShipyardDockAthena/Reapers).
///     Купленные корабли стыкуются ТОЛЬКО к такому шлюзу своей стороны на том же гриде, что и консоль верфи.
///     Один шлюз верфи на сторону на грид: если их несколько, берётся первый найденный.
/// </summary>
[RegisterComponent, Access(Other = AccessPermissions.ReadExecute)]
public sealed partial class SotShipyardDockComponent : Component
{
    /// <summary>Сторона фракции, которой принадлежит шлюз верфи.</summary>
    [DataField(required: true)]
    public SotSide Side = SotSide.Athena;
}

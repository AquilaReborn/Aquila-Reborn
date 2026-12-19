// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>Маркер телепада закупок SoT: сюда приходят заказы с консоли СВОЕЙ стороны на этом же гриде.</summary>
[RegisterComponent]
public sealed partial class SotShopTelepadComponent : Component
{
    [DataField(required: true)]
    public SotSide Side;
}

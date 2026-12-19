// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>
///     Маркер консоли закупок SoT. Система SotShopLinkSystem сама связывает такие консоли
///     с телепадами закупок (SotShopTelepad) на том же гриде И ТОЙ ЖЕ СТОРОНЫ, чтобы мапперу
///     не приходилось вручную соединять их сетевым конфигуратором. Сторона важна, если консоли
///     и телепады обеих фракций стоят на одном гриде (например, общая тестовая станция):
///     без проверки стороны телепад мог бы достаться чужой консоли, и заказ ушёл бы не туда.
/// </summary>
[RegisterComponent]
public sealed partial class SotShopConsoleComponent : Component
{
    [DataField(required: true)]
    public SotSide Side;
}

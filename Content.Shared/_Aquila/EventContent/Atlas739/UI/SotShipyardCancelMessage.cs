// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

/// <summary>Отменить текущее предложение (может лидер или автор предложения).</summary>
[Serializable, NetSerializable]
public sealed class SotShipyardCancelMessage : BoundUserInterfaceMessage
{
}

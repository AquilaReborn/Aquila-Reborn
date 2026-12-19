// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

/// <summary>Игрок нажал кнопку голосования. Повторное нажатие снимает голос.</summary>
[Serializable, NetSerializable]
public sealed class SotHourglassVoteMessage : BoundUserInterfaceMessage
{
}

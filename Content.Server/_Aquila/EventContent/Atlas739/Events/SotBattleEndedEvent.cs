// Работа выполнена Claude (Anthropic).

using Content.Server._Aquila.EventContent.Atlas739.Types;

namespace Content.Server._Aquila.EventContent.Atlas739.Events;

/// <summary>
///     Широковещательное событие: битва завершена, прервана или завершилась вместе с раундом.
/// </summary>
[ByRefEvent]
public readonly record struct SotBattleEndedEvent(int Number, string? WinnerId, SotBattleEndReason Reason);

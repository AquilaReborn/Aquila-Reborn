// Работа выполнена Claude (Anthropic).

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

/// <summary>Что сейчас происходит с кораблём часов. От фазы зависит, за что голосуют игроки.</summary>
[Serializable, NetSerializable]
public enum SotHourglassPhase : byte
{
    /// <summary>Корабль на месте. Голосуют за готовность.</summary>
    Idle,

    /// <summary>Решающий голос получен, идёт обратный отсчёт до вылета. Голосуют за отмену.</summary>
    Countdown,

    /// <summary>Корабль в FTL и ждёт начала битвы. Голосуют за отмену (возврат на прежнюю позицию).</summary>
    Waiting,

    /// <summary>Идёт битва, голосовать нельзя.</summary>
    Battle,

    /// <summary>Корабль в FTL-прыжке или на перезарядке по другой причине, голосовать нельзя.</summary>
    FtlBusy,

    /// <summary>Недоступно (пресет не разрешён, часы не на шаттле или без ID).</summary>
    Unavailable
}

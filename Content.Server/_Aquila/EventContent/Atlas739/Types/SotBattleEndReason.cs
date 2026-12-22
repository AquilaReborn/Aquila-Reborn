// Работа выполнена Claude (Anthropic).

namespace Content.Server._Aquila.EventContent.Atlas739.Types;

public enum SotBattleEndReason : byte
{
    /// <summary>Часы одного из участников уничтожены.</summary>
    HourglassDestroyed,

    /// <summary>Битву закончила команда sotbattleend.</summary>
    Forced,

    /// <summary>Раунд закончился, пока битва шла.</summary>
    RoundEnded
}

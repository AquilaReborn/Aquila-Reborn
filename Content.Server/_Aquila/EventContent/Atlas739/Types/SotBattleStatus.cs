// Работа выполнена Claude (Anthropic).

namespace Content.Server._Aquila.EventContent.Atlas739.Types;

public enum SotBattleStatus : byte
{
    /// <summary>Битва идёт.</summary>
    Active,

    /// <summary>Битва завершена (победитель или ничья).</summary>
    Finished,

    /// <summary>Раунд закончился раньше битвы.</summary>
    Interrupted
}

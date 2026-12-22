// Работа выполнена Claude (Anthropic).

namespace Content.Server._Aquila.EventContent.Atlas739.Types;

/// <summary>Текущие настройки выплат правила SoT (для команды sotpayout).</summary>
public readonly record struct SotPayoutSettings(
    bool Enabled,
    int WinnerPayout,
    int LoserPayout,
    int DrawPayout,
    float WinnerCoefficient,
    float LoserCoefficient);

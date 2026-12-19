// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

[Serializable, NetSerializable]
public sealed class SotHourglassBuiState : BoundUserInterfaceState
{
    public SotSide Side;
    public string ShipId = string.Empty;
    public SotHourglassPhase Phase;

    /// <summary>Сколько действующих голосов в текущей фазе.</summary>
    public int Votes;

    /// <summary>Сколько голосов нужно.</summary>
    public int Required;

    /// <summary>Кто проголосовал (чтобы клиент понял, голосовал ли он сам).</summary>
    public List<NetEntity> Voters = new();

    /// <summary>Время вылета (в CurTime сервера). null - отсчёта нет.</summary>
    public TimeSpan? DepartAt;

    /// <summary>Длина обратного отсчёта в секундах (для подсказки).</summary>
    public int DepartSeconds;
}

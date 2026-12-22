// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

/// <summary>Состояние окна верфи, которое сервер присылает клиенту.</summary>
[Serializable, NetSerializable]
public sealed class SotShipyardBuiState : BoundUserInterfaceState
{
    /// <summary>Сторона, которой принадлежит консоль.</summary>
    public SotSide Side;

    /// <summary>Удалось ли найти счёт фракции у станции консоли.</summary>
    public bool HasAccount;

    /// <summary>Текущий баланс счёта фракции в кредитах.</summary>
    public int Balance;

    /// <summary>Состояние шлюза верфи.</summary>
    public SotShipyardDockStatus Dock;

    /// <summary>Купленные корабли фракции.</summary>
    public List<SotShipyardShipInfo> Ships = new();

    /// <summary>ID из пула фракции, не занятые другими кораблями.</summary>
    public List<string> FreeShipIds = new();

    /// <summary>Идёт пересоздание корабля, действия временно недоступны.</summary>
    public bool Busy;

    /// <summary>Доля цены, которая возвращается при продаже корабля.</summary>
    public float SellRate;

    /// <summary>Доля цены, которую стоит пересоздание корабля.</summary>
    public float RecreateFeeRate;

    /// <summary>Действие текущего предложения на голосовании; null, если предложения нет.</summary>
    public SotShipyardAction? ProposalAction;

    /// <summary>ID прототипа корабля для покупки в текущем предложении.</summary>
    public string? ProposalVessel;

    /// <summary>ID корабля в текущем предложении: выбранный для покупки или существующий для продажи и пересоздания.</summary>
    public string? ProposalShipId;

    /// <summary>Имя автора текущего предложения.</summary>
    public string ProposerName = string.Empty;

    /// <summary>Сколько голосов уже подано за предложение.</summary>
    public int Votes;

    /// <summary>Сколько голосов нужно для принятия предложения.</summary>
    public int Required;

    /// <summary>Сетевые ID проголосовавших участников.</summary>
    public List<NetEntity> Voters = new();

    /// <summary>Когда предложение сгорит, по времени сервера.</summary>
    public TimeSpan? ProposalExpires;

    /// <summary>Не раньше этого момента предложение может быть выполнено (минимальное время голосования).</summary>
    public TimeSpan? ProposalReadyAt;
}

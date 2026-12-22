// Работа выполнена Claude (Anthropic).

namespace Content.Shared._Aquila.EventContent.Atlas739.Types;

/// <summary>
///     Предложение участника верфи, ожидающее голосования экипажа (как голосование у песочных часов).
///     Лидер фракции выполняет действия сразу, остальные создают такое предложение.
///     Живёт только на сервере, на клиент не передаётся.
/// </summary>
public sealed class SotShipyardProposal
{
    /// <summary>Действие, которое предлагается выполнить.</summary>
    public SotShipyardAction Action;

    /// <summary>Для покупки: ID корабля из каталога. Для продажи и пересоздания не используется.</summary>
    public string? Vessel;

    /// <summary>Для покупки: выбранный ID корабля. Для продажи и пересоздания: ID корабля, с которым действуем.</summary>
    public string? ShipId;

    /// <summary>Кто внёс предложение.</summary>
    public EntityUid Proposer;

    /// <summary>Когда предложение создано (в CurTime сервера). До Created + MinVoteTime оно не выполняется.</summary>
    public TimeSpan Created;

    /// <summary>Когда предложение сгорит (в CurTime сервера).</summary>
    public TimeSpan Expires;

    /// <summary>Кто уже проголосовал (учитываются только живые члены фракции на гриде консоли).</summary>
    public HashSet<EntityUid> Voters = new();
}

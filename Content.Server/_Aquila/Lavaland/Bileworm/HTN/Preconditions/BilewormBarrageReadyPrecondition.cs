using Content.Server._Aquila.Lavaland.Bileworm.Components;
using Content.Server.NPC;
using Content.Server.NPC.HTN.Preconditions;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Lavaland.Bileworm.HTN.Preconditions;

/// <summary>
/// Проверяет, что bileworm готов начать залп снарядов.
/// </summary>
public sealed partial class BilewormBarrageReadyPrecondition : HTNPrecondition
{
    [Dependency] private readonly IEntityManager _entManager = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    /// <summary>
    /// Проверяет наличие компонента, отсутствие активного залпа и окончание кулдауна.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    /// <returns>True, если залп сейчас можно начать.</returns>
    public override bool IsMet(NPCBlackboard blackboard)
    {
        if (!blackboard.TryGetValue<EntityUid>(NPCBlackboard.Owner, out var owner, _entManager))
            return false;

        if (!_entManager.TryGetComponent<BilewormComponent>(owner, out var comp))
            return false;

        return !comp.BarrageActive && _timing.CurTime >= comp.NextBarrage;
    }
}

using Content.Server.NPC;
using Content.Server.NPC.HTN.Preconditions;
using Content.Shared._Aquila.Burrower.Components;
using Content.Shared._Aquila.Burrower.Types;

namespace Content.Server._Aquila.Burrower.HTN.Preconditions;

/// <summary>
/// Проверяет, что владелец условия имеет компонент зарывания и сейчас находится в фазе Idle.
/// </summary>
public sealed partial class GroundBurrowIdlePrecondition : HTNPrecondition
{
    [Dependency] private readonly IEntityManager _entManager = default!;

    /// <summary>
    /// Проверяет, свободен ли владелец для начала зарывания.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    /// <returns>True, если у владельца есть компонент зарывания и его фаза равна Idle.</returns>
    public override bool IsMet(NPCBlackboard blackboard)
    {
        if (!blackboard.TryGetValue<EntityUid>(NPCBlackboard.Owner, out var owner, _entManager))
            return false;

        return _entManager.TryGetComponent<GroundBurrowComponent>(owner, out var burrow)
            && burrow.Phase == GroundBurrowPhase.Idle;
    }
}

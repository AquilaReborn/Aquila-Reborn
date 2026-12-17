using Content.Server._Aquila.Lavaland.Bileworm.Components;
using Content.Server._Aquila.NPC;
using Content.Server.NPC;
using Content.Server.NPC.HTN.Preconditions;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Lavaland.Bileworm.HTN.Preconditions;

/// <summary>
/// Проверяет, что bileworm готов зарыться от цели и цель находится рядом.
/// </summary>
public sealed partial class BilewormCanBurrowPrecondition : HTNPrecondition
{
    [Dependency] private readonly IEntityManager _entManager = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    private SharedTransformSystem _transform = default!;

    /// <summary>
    /// Ключ доски планирования с целевой сущностью.
    /// </summary>
    [DataField("targetKey", required: true)]
    public string TargetKey = default!;

    /// <summary>
    /// Получает систему трансформации при загрузке прототипов.
    /// </summary>
    /// <param name="sysManager">Менеджер систем для разрешения зависимостей.</param>
    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _transform = sysManager.GetEntitySystem<SharedTransformSystem>();
    }

    /// <summary>
    /// Проверяет кулдаун рывка и расстояние до цели.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    /// <returns>True, если зарывание от цели сейчас доступно.</returns>
    public override bool IsMet(NPCBlackboard blackboard)
    {
        if (!blackboard.TryGetValue<EntityUid>(NPCBlackboard.Owner, out var owner, _entManager))
            return false;

        if (!HtnTargetHelper.TryGetExistingTarget(blackboard, TargetKey, _entManager, out var target))
            return false;

        if (!_entManager.TryGetComponent<BilewormComponent>(owner, out var comp))
            return false;

        if (_timing.CurTime < comp.NextFleeAttempt)
            return false;

        return _transform.InRange(owner, target, comp.FleeDistance);
    }
}

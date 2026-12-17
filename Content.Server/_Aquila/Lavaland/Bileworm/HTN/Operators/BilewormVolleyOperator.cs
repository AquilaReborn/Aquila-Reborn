using Content.Server._Aquila.Lavaland.Bileworm.Systems;
using Content.Server._Aquila.NPC;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;

namespace Content.Server._Aquila.Lavaland.Bileworm.HTN.Operators;

/// <summary>
/// Ведёт залп снарядов bileworm по цели из доски планирования.
/// </summary>
public sealed partial class BilewormVolleyOperator : HTNOperator
{
    [Dependency] private readonly IEntityManager _entManager = default!;
    private BilewormSystem _bileworm = default!;

    /// <summary>
    /// Ключ доски планирования с целевой сущностью.
    /// </summary>
    [DataField("targetKey", required: true)]
    public string TargetKey = default!;

    /// <summary>
    /// Получает систему bileworm при загрузке прототипов.
    /// </summary>
    /// <param name="sysManager">Менеджер систем для разрешения зависимостей.</param>
    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _bileworm = sysManager.GetEntitySystem<BilewormSystem>();
    }

    /// <summary>
    /// Запускает залп по цели при старте задачи.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    public override void Startup(NPCBlackboard blackboard)
    {
        base.Startup(blackboard);
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (HtnTargetHelper.TryGetExistingTarget(blackboard, TargetKey, _entManager, out var target))
            _bileworm.TryStartBarrage(owner, target);
    }

    /// <summary>
    /// Обновляет состояние залпа и завершает задачу по его окончании.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    /// <param name="frameTime">Длительность кадра обновления.</param>
    /// <returns>Статус выполнения оператора.</returns>
    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);

        if (HtnTargetHelper.TryGetExistingTarget(blackboard, TargetKey, _entManager, out var target))
            return _bileworm.UpdateBarrage(owner, target) ? HTNOperatorStatus.Continuing : HTNOperatorStatus.Finished;

        _bileworm.UpdateBarrage(owner, null);
        return HTNOperatorStatus.Finished;
    }

    /// <summary>
    /// Отменяет активный залп при завершении задачи.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    /// <param name="status">Статус, с которым завершилась задача.</param>
    public override void TaskShutdown(NPCBlackboard blackboard, HTNOperatorStatus status)
    {
        base.TaskShutdown(blackboard, status);
        if (!blackboard.TryGetValue<EntityUid>(NPCBlackboard.Owner, out var owner, _entManager))
            return;

        _bileworm.CancelBarrage(owner);
    }
}

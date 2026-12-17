using Content.Server._Aquila.Burrower.Systems;
using Content.Server._Aquila.Lavaland.Bileworm.Systems;
using Content.Server._Aquila.NPC;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;

namespace Content.Server._Aquila.Lavaland.Bileworm.HTN.Operators;

/// <summary>
/// Запускает зарывание bileworm при опасности и ждёт окончания зарывания.
/// </summary>
public sealed partial class BilewormBurrowOperator : HTNOperator
{
    [Dependency] private readonly IEntityManager _entManager = default!;
    private BilewormSystem _bileworm = default!;
    private GroundBurrowSystem _groundBurrow = default!;

    /// <summary>
    /// Ключ доски планирования с целевой сущностью.
    /// </summary>
    [DataField("targetKey", required: true)]
    public string TargetKey = default!;

    /// <summary>
    /// Получает системы bileworm и зарывания при загрузке прототипов.
    /// </summary>
    /// <param name="sysManager">Менеджер систем для разрешения зависимостей.</param>
    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _bileworm = sysManager.GetEntitySystem<BilewormSystem>();
        _groundBurrow = sysManager.GetEntitySystem<GroundBurrowSystem>();
    }

    /// <summary>
    /// Пытается начать зарывание от цели при старте задачи.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    public override void Startup(NPCBlackboard blackboard)
    {
        base.Startup(blackboard);
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (HtnTargetHelper.TryGetExistingTarget(blackboard, TargetKey, _entManager, out var target))
            _bileworm.TryBurrow(owner, target);
    }

    /// <summary>
    /// Ждёт окончания зарывания и выныривания.
    /// </summary>
    /// <param name="blackboard">Доска планирования NPC.</param>
    /// <param name="frameTime">Длительность кадра обновления.</param>
    /// <returns>Статус выполнения оператора.</returns>
    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        return _groundBurrow.IsBurrowing(owner) ? HTNOperatorStatus.Continuing : HTNOperatorStatus.Finished;
    }
}

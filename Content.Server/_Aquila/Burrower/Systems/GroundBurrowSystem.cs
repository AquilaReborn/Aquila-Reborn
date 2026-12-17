using Content.Shared._Aquila.Burrower.Components;
using Content.Shared._Aquila.Burrower.Systems;
using Content.Shared._Aquila.Burrower.Types;
using Content.Shared.Mobs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Burrower.Systems;

/// <summary>
/// Ведёт фазы зарывания существа: зарывание, нахождение под землёй и выныривание в заданной точке.
/// </summary>
public sealed class GroundBurrowSystem : SharedGroundBurrowSystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    /// <summary>
    /// Подписывает систему на изменение состояния моба.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GroundBurrowComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    /// <summary>
    /// Переводит существ между фазами зарывания по истечении времени фазы.
    /// </summary>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<GroundBurrowComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Phase == GroundBurrowPhase.Idle || now < comp.PhaseEndTime)
                continue;

            switch (comp.Phase)
            {
                case GroundBurrowPhase.Burrowing:
                    if (IsValidDestination(uid, comp.Destination))
                        _transform.SetCoordinates(uid, comp.Destination);

                    SetPhase(uid, comp, GroundBurrowPhase.Burrowed);
                    comp.PhaseEndTime = now + comp.UndergroundDuration;
                    PlaySound(uid, comp);
                    break;

                case GroundBurrowPhase.Burrowed:
                    SetPhase(uid, comp, GroundBurrowPhase.Emerging);
                    comp.PhaseEndTime = now + comp.EmergeDuration;
                    PlaySound(uid, comp);
                    break;

                case GroundBurrowPhase.Emerging:
                    SetPhase(uid, comp, GroundBurrowPhase.Idle);
                    break;
            }
        }
    }

    /// <summary>
    /// Пробует начать зарывание существа с выныриванием в заданной точке.
    /// </summary>
    /// <param name="ent">Сущность с компонентом зарывания.</param>
    /// <param name="destination">Точка выныривания на той же карте, где находится сущность.</param>
    /// <returns>True, если зарывание началось.</returns>
    public bool TryStartBurrow(Entity<GroundBurrowComponent?> ent, EntityCoordinates destination)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        if (ent.Comp.Phase != GroundBurrowPhase.Idle)
            return false;

        if (!IsValidDestination(ent.Owner, destination))
            return false;

        ent.Comp.Destination = destination;
        SetPhase(ent.Owner, ent.Comp, GroundBurrowPhase.Burrowing);
        ent.Comp.PhaseEndTime = _timing.CurTime + ent.Comp.BurrowDuration;
        PlaySound(ent.Owner, ent.Comp);
        return true;
    }

    /// <summary>
    /// Пробует начать выныривание существа из земли на текущем месте.
    /// </summary>
    /// <param name="ent">Сущность с компонентом зарывания.</param>
    /// <returns>True, если выныривание началось.</returns>
    public bool TryStartEmerge(Entity<GroundBurrowComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        if (ent.Comp.Phase != GroundBurrowPhase.Idle)
            return false;

        SetPhase(ent.Owner, ent.Comp, GroundBurrowPhase.Emerging);
        ent.Comp.PhaseEndTime = _timing.CurTime + ent.Comp.EmergeDuration;
        PlaySound(ent.Owner, ent.Comp);
        return true;
    }

    /// <summary>
    /// Проверяет, находится ли существо в процессе зарывания или под землёй.
    /// </summary>
    /// <param name="ent">Сущность с компонентом зарывания.</param>
    /// <returns>True, если фаза не Idle.</returns>
    public bool IsBurrowing(Entity<GroundBurrowComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        return ent.Comp.Phase != GroundBurrowPhase.Idle;
    }

    private void OnMobStateChanged(Entity<GroundBurrowComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead || ent.Comp.Phase == GroundBurrowPhase.Idle)
            return;

        SetPhase(ent.Owner, ent.Comp, GroundBurrowPhase.Idle);
        ent.Comp.PhaseEndTime = TimeSpan.Zero;
    }

    private bool IsValidDestination(EntityUid uid, EntityCoordinates destination)
    {
        return destination.IsValid(EntityManager)
            && _transform.GetMapId(destination) == Transform(uid).MapID;
    }

    private void SetPhase(EntityUid uid, GroundBurrowComponent comp, GroundBurrowPhase phase)
    {
        if (comp.Phase == phase)
            return;

        comp.Phase = phase;
        DirtyField(uid, comp, nameof(GroundBurrowComponent.Phase));
    }

    private void PlaySound(EntityUid uid, GroundBurrowComponent comp)
    {
        if (comp.BurrowSound != null)
            _audio.PlayPvs(comp.BurrowSound, uid);
    }
}

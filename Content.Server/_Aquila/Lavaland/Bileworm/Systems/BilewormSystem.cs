using System.Numerics;
using Content.Server._Aquila.Burrower.Systems;
using Content.Server._Aquila.Lavaland.Bileworm.Components;
using Content.Server._Aquila.Projectiles.Systems;
using Content.Server._Aquila.Tiles.Systems;
using Content.Shared._Aquila.Burrower.Components;
using Content.Shared.Maps;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Lavaland.Bileworm.Systems;

/// <summary>
/// Управляет залпом снарядов и зарыванием моба bileworm.
/// </summary>
public sealed class BilewormSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly GroundBurrowSystem _burrow = default!;
    [Dependency] private readonly LobbedProjectileSystem _projectiles = default!;
    [Dependency] private readonly TileSearchSystem _tileSearch = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly TurfSystem _turf = default!;

    private static readonly Vector2i[] NeighborOffsets =
    {
        new(-1, -1), new(0, -1), new(1, -1),
        new(-1, 0), new(1, 0),
        new(-1, 1), new(0, 1), new(1, 1),
    };

    /// <summary>
    /// Подписывает систему на выныривание моба при появлении на карте.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BilewormComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(Entity<BilewormComponent> ent, ref MapInitEvent args)
    {
        if (TryComp<GroundBurrowComponent>(ent, out var burrow))
            _burrow.TryStartEmerge((ent.Owner, burrow));
    }

    /// <summary>
    /// Пытается начать залп снарядов по цели.
    /// </summary>
    /// <param name="uid">Сущность моба.</param>
    /// <param name="target">Целевая сущность.</param>
    /// <param name="comp">Компонент моба, если он уже известен.</param>
    /// <returns>True, если залп начат.</returns>
    public bool TryStartBarrage(EntityUid uid, EntityUid target, BilewormComponent? comp = null)
    {
        if (!Resolve(uid, ref comp, false))
            return false;

        if (_timing.CurTime < comp.NextBarrage)
            return false;

        comp.ShotsFired = 0;
        comp.BarrageActive = true;
        comp.NextShotTime = _timing.CurTime;
        comp.RemainingOffsets.Clear();
        comp.RemainingOffsets.AddRange(NeighborOffsets);
        return true;
    }

    /// <summary>
    /// Обновляет активный залп и выпускает очередной снаряд.
    /// </summary>
    /// <param name="uid">Сущность моба.</param>
    /// <param name="target">Целевая сущность или null, если цели нет.</param>
    /// <param name="comp">Компонент моба, если он уже известен.</param>
    /// <returns>True, если залп активен и должен продолжаться.</returns>
    public bool UpdateBarrage(EntityUid uid, EntityUid? target, BilewormComponent? comp = null)
    {
        if (!Resolve(uid, ref comp, false))
            return false;

        if (!comp.BarrageActive)
            return false;

        if (target is not { } targetUid
            || TerminatingOrDeleted(targetUid)
            || TryComp<MobStateComponent>(targetUid, out var mobState) && mobState.CurrentState == MobState.Dead)
        {
            FinishBarrage(comp);
            return false;
        }

        if (_timing.CurTime < comp.NextShotTime)
            return true;

        FireBarrageShot(uid, targetUid, comp);
        comp.ShotsFired++;
        comp.NextShotTime = _timing.CurTime + comp.ShotDelay;

        if (comp.ShotsFired >= comp.Shots)
        {
            FinishBarrage(comp);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Пытается зарыться от цели и вынырнуть в открытой клетке рядом с ней.
    /// </summary>
    /// <param name="uid">Сущность моба.</param>
    /// <param name="target">Целевая сущность, от которой моб убегает.</param>
    /// <param name="comp">Компонент моба, если он уже известен.</param>
    /// <returns>True, если зарывание началось.</returns>
    public bool TryBurrow(EntityUid uid, EntityUid target, BilewormComponent? comp = null)
    {
        if (!Resolve(uid, ref comp, false))
            return false;

        if (!TryComp<GroundBurrowComponent>(uid, out var burrow))
            return false;

        if (_burrow.IsBurrowing((uid, burrow)))
            return false;

        if (_timing.CurTime < comp.NextFleeAttempt)
            return false;

        comp.NextFleeAttempt = _timing.CurTime + comp.FleeAttemptCooldown;

        if (!_random.Prob(comp.FleeChance))
            return false;

        if (!_tileSearch.TryFindOpenTileNear(target, comp.ResurfaceMinDistance, comp.ResurfaceMaxDistance, out var destination)
            && !_tileSearch.TryFindOpenTileNear(uid, comp.ResurfaceMinDistance, comp.ResurfaceMaxDistance, out destination))
        {
            return false;
        }

        if (!_burrow.TryStartBurrow((uid, burrow), destination))
            return false;

        if (comp.BarrageActive)
        {
            comp.BarrageActive = false;
            comp.NextBarrage = _timing.CurTime + comp.BarrageCooldown;
        }

        return true;
    }

    /// <summary>
    /// Прерывает активный залп с установкой кулдауна.
    /// </summary>
    /// <param name="uid">Сущность моба.</param>
    /// <param name="comp">Компонент моба, если он уже известен.</param>
    /// <returns>True, если активный залп был прерван.</returns>
    public bool CancelBarrage(EntityUid uid, BilewormComponent? comp = null)
    {
        if (!Resolve(uid, ref comp, false))
            return false;

        if (!comp.BarrageActive)
            return false;

        FinishBarrage(comp);
        return true;
    }

    private void FinishBarrage(BilewormComponent comp)
    {
        comp.BarrageActive = false;
        comp.NextBarrage = _timing.CurTime + comp.BarrageCooldown;
    }

    private void FireBarrageShot(EntityUid uid, EntityUid target, BilewormComponent comp)
    {
        if (!_turf.TryGetTileRef(Transform(target).Coordinates, out var targetTile))
            return;

        var tileRef = targetTile.Value;
        if (!TryComp<MapGridComponent>(tileRef.GridUid, out var grid))
            return;

        _turf.TryGetTileRef(Transform(uid).Coordinates, out var mobTile);

        EntityCoordinates destination;
        if (comp.ShotsFired == 0)
        {
            if (IsSameTile(tileRef, mobTile))
                return;

            destination = _turf.GetTileCenter(tileRef);
        }
        else if (!TryPickNeighborDestination(tileRef, grid, comp, mobTile, out destination))
        {
            return;
        }

        var targetPosition = _transform.ToMapCoordinates(destination, false);
        if (targetPosition.MapId != Transform(uid).MapID)
            return;

        var distance = (targetPosition.Position - _transform.GetWorldPosition(uid)).Length();
        if (distance <= 0f || comp.ProjectileSpeed <= 0f)
            return;

        var speed = comp.ProjectileSpeed;
        if (distance < comp.ProjectileMaxRange)
            speed *= 0.5f + distance / comp.ProjectileMaxRange * 0.5f;

        var flightTime = TimeSpan.FromSeconds(distance / speed);
        if (flightTime <= TimeSpan.Zero)
            return;

        if (_projectiles.Launch(uid, comp.Projectile, destination, flightTime) == null)
            return;

        if (comp.SpitSound != null && comp.ShotsFired % 2 == 0)
            _audio.PlayPvs(comp.SpitSound, uid);
    }

    private bool TryPickNeighborDestination(TileRef targetTile, MapGridComponent grid, BilewormComponent comp, TileRef? mobTile, out EntityCoordinates destination)
    {
        destination = default;

        while (comp.RemainingOffsets.Count > 0)
        {
            var offset = _random.PickAndTake(comp.RemainingOffsets);
            var indices = targetTile.GridIndices + offset;

            if (mobTile is { } mob && mob.GridUid == targetTile.GridUid && mob.GridIndices == indices)
                continue;

            var center = (indices + new Vector2(0.5f, 0.5f)) * grid.TileSize;
            destination = new EntityCoordinates(targetTile.GridUid, center);
            return true;
        }

        return false;
    }

    private static bool IsSameTile(TileRef tile, TileRef? other)
    {
        return other is { } otherTile
            && otherTile.GridUid == tile.GridUid
            && otherTile.GridIndices == tile.GridIndices;
    }
}

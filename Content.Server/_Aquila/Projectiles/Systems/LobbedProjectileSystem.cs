using System.Numerics;
using Content.Shared._Aquila.Projectiles.Components;
using Content.Shared._Aquila.Projectiles.Events;
using Content.Shared._Aquila.Projectiles.Systems;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Maps;
using Content.Shared.Whitelist;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Spawners;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Projectiles.Systems;

/// <summary>
/// Запускает дуговые снаряды и обрабатывает их приземление: урон по клетке, эффект, звук и событие удара.
/// </summary>
public sealed class LobbedProjectileSystem : SharedLobbedProjectileSystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;

    private const float MarkerLifetimePadding = 0.2f;

    /// <summary>
    /// Запускает снаряд по дуге из позиции источника к целевой клетке и создает метку приземления.
    /// </summary>
    /// <param name="source">Сущность, из позиции которой стартует снаряд.</param>
    /// <param name="prototype">Прототип снаряда с компонентом <see cref="LobbedProjectileComponent"/>.</param>
    /// <param name="target">Координаты клетки приземления.</param>
    /// <param name="flightTime">Длительность полета.</param>
    /// <returns>Сущность снаряда или null, если запуск невозможен.</returns>
    public EntityUid? Launch(EntityUid source, EntProtoId prototype, EntityCoordinates target, TimeSpan flightTime)
    {
        if (TerminatingOrDeleted(source))
            return null;

        if (!target.IsValid(EntityManager))
            return null;

        if (flightTime <= TimeSpan.Zero)
            return null;

        var sourceXform = Transform(source);
        if (sourceXform.MapID != _transform.GetMapId(target))
            return null;

        var uid = SpawnAttachedTo(prototype, target);
        if (!TryComp<LobbedProjectileComponent>(uid, out var comp))
        {
            QueueDel(uid);
            return null;
        }

        var targetXform = Transform(uid);
        var worldDelta = _transform.GetWorldPosition(sourceXform) - _transform.GetWorldPosition(targetXform);
        var now = _timing.CurTime;

        comp.Source = source;
        comp.LaunchTime = now;
        comp.FlightTime = flightTime;
        comp.LandTime = now + flightTime;
        comp.StartOffset = Vector2.TransformNormal(worldDelta, _transform.GetInvWorldMatrix(targetXform));

        if (comp.MarkerProto is { } markerProto)
        {
            var marker = SpawnAttachedTo(markerProto, target);
            comp.Marker = marker;
            EnsureComp<TimedDespawnComponent>(marker).Lifetime = (float)flightTime.TotalSeconds + MarkerLifetimePadding;
        }

        DirtyFields(uid, comp, null,
            nameof(LobbedProjectileComponent.LaunchTime),
            nameof(LobbedProjectileComponent.FlightTime),
            nameof(LobbedProjectileComponent.StartOffset));

        return uid;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<LobbedProjectileComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Impacted || now < comp.LandTime)
                continue;

            Impact(uid, comp);
        }
    }

    private void Impact(EntityUid uid, LobbedProjectileComponent comp)
    {
        if (comp.Impacted)
            return;

        comp.Impacted = true;

        var coords = Transform(uid).Coordinates;

        if (comp.Damage is { } damage && _turf.TryGetTileRef(coords, out var tile))
        {
            var targets = _lookup.GetLocalEntitiesIntersecting(tile.Value, 0f,
                LookupFlags.Dynamic | LookupFlags.Static | LookupFlags.Sundries);

            foreach (var target in targets)
            {
                if (target == uid || target == comp.Marker || (comp.IgnoreShooter && target == comp.Source))
                    continue;

                if (TerminatingOrDeleted(target))
                    continue;

                if (!TryComp<DamageableComponent>(target, out _))
                    continue;

                if (!_whitelist.CheckBoth(target, comp.DamageBlacklist, comp.DamageWhitelist))
                    continue;

                _damageable.TryChangeDamage(target, damage, origin: comp.Source, interruptsDoAfters: false);
            }
        }

        if (comp.ImpactEffect is { } effect)
            SpawnAtPosition(effect, coords);

        if (comp.ImpactSound != null)
            _audio.PlayPvs(comp.ImpactSound, coords);

        var ev = new LobbedProjectileImpactEvent(uid, comp.Source, coords);
        RaiseLocalEvent(uid, ref ev);

        QueueDel(comp.Marker);
        QueueDel(uid);
    }
}

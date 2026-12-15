using Robust.Shared.Map;

namespace Content.Shared._Aquila.Projectiles.Events;

/// <summary>
/// Поднимается на снаряде в момент удара, чтобы другие системы могли добавить свои эффекты приземления.
/// </summary>
[ByRefEvent]
public readonly record struct LobbedProjectileImpactEvent(EntityUid Projectile, EntityUid? Source, EntityCoordinates Coordinates);

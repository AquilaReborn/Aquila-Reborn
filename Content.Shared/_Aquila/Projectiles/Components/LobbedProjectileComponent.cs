using System.Numerics;
using Content.Shared._Aquila.Projectiles.Systems;
using Content.Shared.Damage;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Aquila.Projectiles.Components;

/// <summary>
/// Снаряд, летящий по дуге к заданной клетке с меткой приземления и уроном по клетке.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true, fieldDeltas: true), AutoGenerateComponentPause, Access(typeof(SharedLobbedProjectileSystem))]
public sealed partial class LobbedProjectileComponent : Component
{
    private static readonly EntProtoId DefaultMarker = "LobbedProjectileMarker";

    /// <summary>
    /// Прототип метки на клетке приземления. Если null, метка не создаётся.
    /// </summary>
    [DataField]
    public EntProtoId? MarkerProto = DefaultMarker;

    /// <summary>
    /// Прототип эффекта, который появляется в клетке удара. Может быть null.
    /// </summary>
    [DataField]
    public EntProtoId? ImpactEffect;

    /// <summary>
    /// Звук удара. Может быть null.
    /// </summary>
    [DataField]
    public SoundSpecifier? ImpactSound;

    /// <summary>
    /// Урон по всем подходящим целям в клетке приземления. Если null, урон не наносится.
    /// </summary>
    [DataField]
    public DamageSpecifier? Damage;

    /// <summary>
    /// Белый список целей для урона. Если null, список не учитывается.
    /// </summary>
    [DataField]
    public EntityWhitelist? DamageWhitelist;

    /// <summary>
    /// Черный список целей для урона. Если null, список не учитывается.
    /// </summary>
    [DataField]
    public EntityWhitelist? DamageBlacklist;

    /// <summary>
    /// Высота визуальной дуги в тайлах.
    /// </summary>
    [DataField]
    public float ArcHeight = 2f;

    /// <summary>
    /// Смещение ориентации спрайта в градусах относительно направления касательной к дуге полета.
    /// Нужно для спрайтов, нарисованных головой вверх.
    /// </summary>
    [DataField]
    public float RotationOffsetDegrees = -90f;

    /// <summary>
    /// Не задевать стрелка уроном при приземлении.
    /// </summary>
    [DataField]
    public bool IgnoreShooter = true;

    /// <summary>
    /// Момент запуска снаряда по игровому времени.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField, AutoNetworkedField]
    public TimeSpan LaunchTime;

    /// <summary>
    /// Момент приземления снаряда по игровому времени. Используется только сервером.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan LandTime;

    /// <summary>
    /// Длительность полета снаряда, задается при запуске.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan FlightTime = TimeSpan.FromSeconds(1.5);

    /// <summary>
    /// Смещение точки старта относительно клетки приземления в локальных координатах спрайта для клиентской анимации.
    /// </summary>
    [AutoNetworkedField]
    public Vector2 StartOffset;

    /// <summary>
    /// Сущность, запустившая снаряд. Используется только сервером.
    /// </summary>
    [ViewVariables]
    public EntityUid? Source;

    /// <summary>
    /// Заспавненная метка клетки приземления. Используется только сервером.
    /// </summary>
    [ViewVariables]
    public EntityUid? Marker;

    /// <summary>
    /// Флаг того, что удар уже обработан. Используется только сервером.
    /// </summary>
    [ViewVariables]
    public bool Impacted;
}

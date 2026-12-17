using Content.Server._Aquila.Lavaland.Bileworm.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Aquila.Lavaland.Bileworm.Components;

/// <summary>
/// Параметры и состояние моба bileworm: залп снарядов и зарывание при опасности.
/// </summary>
[RegisterComponent, Access(typeof(BilewormSystem))]
public sealed partial class BilewormComponent : Component
{
    private static readonly EntProtoId DefaultProjectile = "BilewormProjectile";

    /// <summary>
    /// Прототип снаряда, которым стреляет моб.
    /// </summary>
    [DataField]
    public EntProtoId Projectile = DefaultProjectile;

    /// <summary>
    /// Общее число снарядов залпа, включая центр цели.
    /// </summary>
    [DataField]
    public int Shots = 5;

    /// <summary>
    /// Задержка между выстрелами залпа.
    /// </summary>
    [DataField]
    public TimeSpan ShotDelay = TimeSpan.FromSeconds(0.15);

    /// <summary>
    /// Кулдаун после окончания залпа.
    /// </summary>
    [DataField]
    public TimeSpan BarrageCooldown = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Базовая скорость снаряда.
    /// </summary>
    [DataField]
    public float ProjectileSpeed = 5f;

    /// <summary>
    /// Дистанция, на которой скорость снаряда достигает базовой.
    /// </summary>
    [DataField]
    public float ProjectileMaxRange = 10f;

    /// <summary>
    /// Звук плевка снарядом. Может быть не задан.
    /// </summary>
    [DataField]
    public SoundSpecifier? SpitSound;

    /// <summary>
    /// Расстояние до цели, при котором моб пытается зарыться.
    /// </summary>
    [DataField]
    public float FleeDistance = 3f;

    /// <summary>
    /// Шанс зарыться при каждой попытке.
    /// </summary>
    [DataField]
    public float FleeChance = 0.4f;

    /// <summary>
    /// Кулдаун между попытками зарыться.
    /// </summary>
    [DataField]
    public TimeSpan FleeAttemptCooldown = TimeSpan.FromSeconds(6);

    /// <summary>
    /// Минимальное расстояние от цели до точки выныривания.
    /// </summary>
    [DataField]
    public float ResurfaceMinDistance = 4f;

    /// <summary>
    /// Максимальное расстояние от цели до точки выныривания.
    /// </summary>
    [DataField]
    public float ResurfaceMaxDistance = 6f;

    /// <summary>
    /// Идёт ли сейчас залп.
    /// </summary>
    [ViewVariables]
    public bool BarrageActive;

    /// <summary>
    /// Сколько снарядов уже выпущено в текущем залпе.
    /// </summary>
    [ViewVariables]
    public int ShotsFired;

    /// <summary>
    /// Время следующего выстрела текущего залпа.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextShotTime;

    /// <summary>
    /// Время, с которого снова можно начинать залп.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextBarrage;

    /// <summary>
    /// Время, с которого снова можно пытаться зарыться.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextFleeAttempt;

    /// <summary>
    /// Оставшиеся смещения клеток для разброса дополнительных снарядов залпа.
    /// </summary>
    [ViewVariables]
    public List<Vector2i> RemainingOffsets = new();
}

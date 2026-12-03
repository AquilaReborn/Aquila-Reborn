using Content.Server._Aquila.Cyberware.Systems;
using Content.Shared._Aquila.Cyberware.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server._Aquila.Cyberware.Components;

/// <summary>
/// Стационарный сканер имплантов: капсула, на которую пациента укладывают перед сканированием
/// и в контейнере которой он находится во время сканирования.
/// </summary>
[RegisterComponent, Access(typeof(ImplantScannerSystem))]
public sealed partial class ImplantScannerComponent : Component
{
    /// <summary>
    /// Идентификатор контейнера, в котором лежит пациент.
    /// </summary>
    public const string BodyContainerId = "implant-scanner-body";

    /// <summary>
    /// Сколько длится быстрый скан.
    /// </summary>
    [DataField]
    public TimeSpan QuickScanTime = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Сколько длится глубокий скан.
    /// </summary>
    [DataField]
    public TimeSpan DeepScanTime = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Сколько урона радиацией получает пациент за весь глубокий скан.
    /// </summary>
    [DataField]
    public float RadiationDamage = 15f;

    /// <summary>
    /// Набор имплантов, которые быстрый скан не опознаёт.
    /// </summary>
    [DataField]
    public ProtoId<ImplantConcealmentPrototype> Concealment = "StandardImplantConcealment";

    /// <summary>
    /// Консоль, которая управляет капсулой.
    /// </summary>
    public EntityUid? Console;
}

using Content.Shared._Aquila.Heretic.Moon.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Aquila.Heretic.Moon.Components;

/// <summary>
/// Лунный амулет обращает обезумевших членов экипажа в союзников еретика.
/// </summary>
[RegisterComponent, Access(typeof(SharedMoonAmuletSystem)), AutoGenerateComponentPause]
public sealed partial class MoonAmuletComponent : Component
{
    private static readonly EntProtoId DefaultLunaticAmulet = "ClothingNeckMoonAmuletBound";

    /// <summary>
    /// Путь еретика, которому доступно обращение через этот амулет.
    /// </summary>
    [DataField]
    public string RequiredPath = "Moon";

    /// <summary>
    /// Порог безумия для обращения в лунатика.
    /// </summary>
    [DataField]
    public float ConversionThreshold = 20f;

    /// <summary>
    /// Сколько раз этот амулет может обратить жертву за всё время.
    /// </summary>
    [DataField]
    public int MaxConversions = 4;

    /// <summary>
    /// Сколько раз этот амулет уже обратил жертву.
    /// </summary>
    [ViewVariables]
    public int Conversions;

    /// <summary>
    /// Амулет, который получает обращённый лунатик.
    /// </summary>
    [DataField]
    public EntProtoId LunaticAmulet = DefaultLunaticAmulet;

    /// <summary>
    /// Интервал между применениями амулета.
    /// </summary>
    [DataField]
    public TimeSpan UseDelay = TimeSpan.FromSeconds(4);

    /// <summary>
    /// Сколько длится обращение цели со щитом разума.
    /// </summary>
    [DataField]
    public TimeSpan MindShieldConversionTime = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Время, до которого амулет нельзя применить снова.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextUse;

    /// <summary>
    /// Прототип визуального эффекта на жертве.
    /// </summary>
    [DataField]
    public EntProtoId Effect = "EffectMoonAmuletPulse";
}

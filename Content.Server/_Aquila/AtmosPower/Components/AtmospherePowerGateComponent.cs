using Content.Server._Aquila.AtmosPower.Systems;
using Content.Shared.Atmos;
using Robust.Shared.Audio;

namespace Content.Server._Aquila.AtmosPower.Components;

/// <summary>
/// Отключает питание машины, пока давление, температура или содержание выбранного газа в атмосфере вокруг неё
/// не входят в допустимые границы. Нижняя и верхняя границы задаются отдельно для давления, температуры и газа.
/// Пример: индустриальный станок, которому для работы нужно высокое давление, сам обесточивается,
/// когда атмосфера помещения выходит за пределы рабочего диапазона, и оживает, когда условия возвращаются.
/// </summary>
[RegisterComponent]
[Access(typeof(AtmospherePowerGateSystem))]
public sealed partial class AtmospherePowerGateComponent : Component
{
    private const float SwitchSoundVariation = 0.05f;

    /// <summary>
    /// Нижняя граница давления в кПа, при которой машина ещё работает.
    /// </summary>
    [DataField]
    public float MinPressure = 0f;

    /// <summary>
    /// Верхняя граница давления в кПа, при которой машина ещё работает.
    /// </summary>
    [DataField]
    public float MaxPressure = 1000f;

    /// <summary>
    /// Газ, содержание которого в атмосфере проверяется.
    /// </summary>
    [DataField]
    public Gas Gas = Gas.Oxygen;

    /// <summary>
    /// Нижняя граница содержания выбранного газа в молях.
    /// </summary>
    [DataField]
    public float MinGasMoles = 0f;

    /// <summary>
    /// Верхняя граница содержания выбранного газа в молях.
    /// </summary>
    [DataField]
    public float MaxGasMoles = 1000f;

    /// <summary>
    /// Нижняя граница температуры в кельвинах, при которой машина ещё работает.
    /// </summary>
    [DataField]
    public float MinTemperature = 0f;

    /// <summary>
    /// Верхняя граница температуры в кельвинах, при которой машина ещё работает.
    /// </summary>
    [DataField]
    public float MaxTemperature = 1000f;

    /// <summary>
    /// Как часто проверяются условия атмосферы.
    /// </summary>
    [DataField]
    public TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Сообщение игроку, когда питание отключено из-за атмосферы.
    /// </summary>
    [DataField]
    public LocId DisabledMessage = "atmosphere-power-gate-disabled";

    /// <summary>
    /// Сообщение игроку, когда условия восстановились и питание вернулось.
    /// </summary>
    [DataField]
    public LocId EnabledMessage = "atmosphere-power-gate-enabled";

    /// <summary>
    /// Звук, который играет, когда питание возвращается.
    /// </summary>
    [DataField]
    public SoundSpecifier EnabledSound = new SoundPathSpecifier("/Audio/_CorvaxGoob/Machine/terminal_on.ogg")
    {
        Params = AudioParams.Default.WithVariation(SwitchSoundVariation)
    };

    /// <summary>
    /// Звук, который играет, когда питание отключается.
    /// </summary>
    [DataField]
    public SoundSpecifier DisabledSound = new SoundPathSpecifier("/Audio/_CorvaxGoob/Machine/terminal_off.ogg")
    {
        Params = AudioParams.Default.WithVariation(SwitchSoundVariation)
    };

    /// <summary>
    /// Момент времени, когда условия атмосферы проверяются в следующий раз.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextCheck;

    /// <summary>
    /// true, если питание отключил именно этот компонент, а не кто-то вручную.
    /// </summary>
    [ViewVariables]
    public bool DisabledByEnvironment;
}

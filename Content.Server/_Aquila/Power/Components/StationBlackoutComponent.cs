using Content.Server._Aquila.Power.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Aquila.Power.Components;

/// <summary>
/// Активный блэкаут станции.
/// </summary>
[RegisterComponent, Access(typeof(StationBlackoutSystem)), AutoGenerateComponentPause]
public sealed partial class StationBlackoutComponent : Component
{
    private static readonly ProtoId<SoundCollectionPrototype> DefaultSiren = "StationBlackoutSiren";

    /// <summary>
    /// Звук сирены перед началом блэкаута.
    /// </summary>
    [DataField]
    public SoundSpecifier SirenSound = new SoundCollectionSpecifier(DefaultSiren, AudioParams.Default.WithVolume(-2f));

    /// <summary>
    /// Время предупреждения перед началом блэкаута.
    /// </summary>
    [DataField]
    public TimeSpan WarningTime = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Время начала блэкаута после предупреждения.
    /// </summary>
    [DataField, AutoPausedField]
    public TimeSpan StartTime;

    /// <summary>
    /// Время окончания блэкаута.
    /// </summary>
    [DataField, AutoPausedField]
    public TimeSpan EndTime;
}

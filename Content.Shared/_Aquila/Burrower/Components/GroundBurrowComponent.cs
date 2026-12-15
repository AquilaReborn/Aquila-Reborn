using Content.Shared._Aquila.Burrower.Systems;
using Content.Shared._Aquila.Burrower.Types;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Aquila.Burrower.Components;

/// <summary>
/// Состояние зарывания существа: длительности фаз, текущая фаза и точка выныривания.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true, fieldDeltas: true), AutoGenerateComponentPause, Access(typeof(SharedGroundBurrowSystem))]
public sealed partial class GroundBurrowComponent : Component
{
    /// <summary>
    /// Длительность анимации зарывания.
    /// </summary>
    [DataField]
    public TimeSpan BurrowDuration = TimeSpan.FromSeconds(1.4);

    /// <summary>
    /// Сколько времени существо сидит под землёй.
    /// </summary>
    [DataField]
    public TimeSpan UndergroundDuration = TimeSpan.FromSeconds(0.4);

    /// <summary>
    /// Длительность выныривания.
    /// </summary>
    [DataField]
    public TimeSpan EmergeDuration = TimeSpan.FromSeconds(1.4);

    /// <summary>
    /// Звук зарывания и выныривания. Может быть не задан.
    /// </summary>
    [DataField]
    public SoundSpecifier? BurrowSound;

    /// <summary>
    /// Текущая фаза зарывания.
    /// </summary>
    [ViewVariables, AutoNetworkedField]
    public GroundBurrowPhase Phase = GroundBurrowPhase.Idle;

    /// <summary>
    /// Время окончания текущей фазы. Ведётся на сервере.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan PhaseEndTime;

    /// <summary>
    /// Точка, в которой существо вынырнет после зарывания. Ведётся на сервере.
    /// </summary>
    [ViewVariables]
    public EntityCoordinates Destination;
}

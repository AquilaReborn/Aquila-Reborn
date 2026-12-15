using Content.Client._Aquila.CombatIndicator.Systems;

namespace Content.Client._Aquila.CombatIndicator.Components;

/// <summary>
/// Клиентское состояние временной иконки индикатора боя.
/// </summary>
[RegisterComponent, Access(typeof(CombatIndicatorClientSystem))]
public sealed partial class CombatIndicatorVisualsComponent : Component
{
    /// <summary>
    /// Последнее состояние индикатора, для которого уже обновлён визуал.
    /// </summary>
    public bool LastActive;

    /// <summary>
    /// Момент окончания показа временной иконки по RealTime. TimeSpan.Zero, если иконка не показывается.
    /// </summary>
    public TimeSpan EffectEnd;
}

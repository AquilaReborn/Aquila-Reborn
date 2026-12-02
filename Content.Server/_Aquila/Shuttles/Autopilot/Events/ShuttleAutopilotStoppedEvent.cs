namespace Content.Server._Aquila.Shuttles.Autopilot.Events;

/// <summary>
/// Событие остановки автопилота шаттла до прибытия в точку.
/// </summary>
[ByRefEvent]
public readonly record struct ShuttleAutopilotStoppedEvent(EntityUid Shuttle, bool TimedOut);

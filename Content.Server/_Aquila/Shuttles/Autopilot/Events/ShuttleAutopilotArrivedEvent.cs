namespace Content.Server._Aquila.Shuttles.Autopilot.Events;

/// <summary>
/// Событие успешного прибытия шаттла в точку автопилота.
/// </summary>
[ByRefEvent]
public readonly record struct ShuttleAutopilotArrivedEvent(EntityUid Shuttle);

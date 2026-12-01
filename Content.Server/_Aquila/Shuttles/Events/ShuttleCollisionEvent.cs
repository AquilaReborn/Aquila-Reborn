namespace Content.Server._Aquila.Shuttles.Events;

/// <summary>
/// Событие столкновения шаттла с другой сущностью.
/// </summary>
public sealed class ShuttleCollisionEvent : EntityEventArgs
{
    /// <summary>
    /// Шаттл, который столкнулся с другой сущностью.
    /// </summary>
    public EntityUid Shuttle;
    /// <summary>
    /// Сущность, с которой столкнулся шаттл.
    /// </summary>
    public EntityUid Other;

    /// <summary>
    /// Создаёт событие столкновения шаттла с указанной сущностью.
    /// </summary>
    public ShuttleCollisionEvent(EntityUid shuttle, EntityUid other)
    {
        Shuttle = shuttle;
        Other = other;
    }
}

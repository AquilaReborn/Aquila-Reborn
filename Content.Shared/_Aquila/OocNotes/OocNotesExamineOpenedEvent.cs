namespace Content.Shared._Aquila.OocNotes;

/// <summary>
/// Поднимается локально при открытии окна OOC заметок сущности.
/// </summary>
public sealed class OocNotesExamineOpenedEvent : EntityEventArgs
{
    /// <summary>
    /// Сущность, чьи OOC заметки показаны в окне.
    /// </summary>
    public readonly EntityUid Target;

    /// <summary>
    /// Создаёт новое событие открытия окна OOC заметок.
    /// </summary>
    /// <param name="target">Сущность, чьи OOC заметки показаны в окне.</param>
    public OocNotesExamineOpenedEvent(EntityUid target)
    {
        Target = target;
    }
}

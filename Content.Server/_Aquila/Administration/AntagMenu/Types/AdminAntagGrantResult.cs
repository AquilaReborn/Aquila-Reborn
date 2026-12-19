namespace Content.Server._Aquila.Administration.AntagMenu.Types;

/// <summary>
/// Результат выдачи антагонистской роли через меню администратора.
/// </summary>
public enum AdminAntagGrantResult
{
    /// <summary>
    /// Роль успешно выдана.
    /// </summary>
    Success,

    /// <summary>
    /// Прототип антагониста не найден.
    /// </summary>
    InvalidPrototype,

    /// <summary>
    /// У текущего разума игрока уже есть эта роль.
    /// </summary>
    AlreadyHasRole,

    /// <summary>
    /// Игрок не в игре или у него нет текущего разума.
    /// </summary>
    PlayerUnavailable,

    /// <summary>
    /// Не найдено подходящее игровое правило.
    /// </summary>
    NoRule,

    /// <summary>
    /// Правило запущено, но роль не появилась у разума.
    /// </summary>
    GrantFailed,
}

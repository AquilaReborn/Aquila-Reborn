using Content.Shared._Aquila.Administration.AntagMenu.Systems;

namespace Content.Shared._Aquila.Administration.AntagMenu.Components;

/// <summary>
/// Кастомная цель администратора: отметка о выполнении и ограничения текста.
/// </summary>
[RegisterComponent, Access(typeof(CustomObjectiveSystem), Other = AccessPermissions.ReadExecute)]
public sealed partial class CustomObjectiveComponent : Component
{
    /// <summary>
    /// Отмечена ли цель выполненной.
    /// </summary>
    [ViewVariables]
    public bool Completed;

    /// <summary>
    /// Максимальная длина названия кастомной цели.
    /// </summary>
    [DataField]
    public int MaxTitleLength = 120;

    /// <summary>
    /// Максимальная длина описания кастомной цели.
    /// </summary>
    [DataField]
    public int MaxDescriptionLength = 500;
}

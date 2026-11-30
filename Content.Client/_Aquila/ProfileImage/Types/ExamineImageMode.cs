namespace Content.Client._Aquila.ProfileImage.Types;

/// <summary>
/// Режим окна осмотра, в котором разрешено показывать превью изображения.
/// </summary>
public enum ExamineImageMode
{
    /// <summary>
    /// Превью не показывается ни в одном окне осмотра.
    /// </summary>
    None,

    /// <summary>
    /// Открыто окно "Подробности", в нём показывается картинка персонажа.
    /// </summary>
    Details,

    /// <summary>
    /// Открыто окно OOC заметок, в нём показывается картинка для заметок.
    /// </summary>
    OocNotes,
}

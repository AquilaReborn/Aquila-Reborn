using Content.Client._Aquila.ProfileImage.Types;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controllers;

namespace Content.Client._Aquila.ProfileImage.UI;

/// <summary>
/// Хранит состояние интерфейса изображений профиля и открывает окно просмотра изображения.
/// </summary>
public sealed class ProfileImageUIController : UIController
{
    private ExamineImageMode _mode;
    private ProfileImageViewerWindow? _viewer;

    /// <summary>
    /// Текущий режим окна осмотра, в котором разрешено показывать превью изображения.
    /// </summary>
    public ExamineImageMode CurrentMode => _mode;

    /// <summary>
    /// Разрешает показ превью картинки персонажа в открытом окне "Подробности".
    /// </summary>
    public void SetDetailsMode()
    {
        _mode = ExamineImageMode.Details;
    }

    /// <summary>
    /// Разрешает показ превью картинки из OOC заметок в открытом окне OOC заметок.
    /// </summary>
    public void SetOocNotesMode()
    {
        _mode = ExamineImageMode.OocNotes;
    }

    /// <summary>
    /// Запрещает показ превью изображения в окнах осмотра.
    /// </summary>
    public void ResetMode()
    {
        _mode = ExamineImageMode.None;
    }

    /// <summary>
    /// Сбрасывает текущий режим окна осмотра и запрещает показ превью.
    /// </summary>
    public void ResetDetailsMode()
    {
        ResetMode();
    }

    /// <summary>
    /// Проверяет, разрешено ли превью картинки персонажа в открытом окне осмотра.
    /// </summary>
    /// <returns><see langword="true"/>, если открыто окно "Подробности".</returns>
    public bool IsDetailsMode()
    {
        return _mode == ExamineImageMode.Details;
    }

    /// <summary>
    /// Показывает переданную текстуру в окне просмотра изображения, открывая его при необходимости.
    /// </summary>
    /// <param name="texture">Текстура для показа.</param>
    public void OpenViewer(Texture texture)
    {
        var viewer = _viewer ?? new ProfileImageViewerWindow();
        _viewer = viewer;
        viewer.SetImage(texture);
        viewer.OpenCentered();
    }
}

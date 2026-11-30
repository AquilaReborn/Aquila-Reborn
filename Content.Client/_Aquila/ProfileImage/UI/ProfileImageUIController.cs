using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controllers;

namespace Content.Client._Aquila.ProfileImage.UI;

/// <summary>
/// Хранит состояние интерфейса изображения профиля и открывает окно просмотра изображения.
/// </summary>
public sealed class ProfileImageUIController : UIController
{
    private bool _detailsMode;
    private ProfileImageViewerWindow? _viewer;

    /// <summary>
    /// Разрешает показ превью картинки персонажа в открытом окне "Подробности".
    /// </summary>
    public void SetDetailsMode()
    {
        _detailsMode = true;
    }

    /// <summary>
    /// Запрещает показ превью картинки персонажа в окнах осмотра.
    /// </summary>
    public void ResetDetailsMode()
    {
        _detailsMode = false;
    }

    /// <summary>
    /// Проверяет, разрешено ли превью картинки персонажа в открытом окне осмотра.
    /// </summary>
    /// <returns><see langword="true"/>, если превью картинки разрешено.</returns>
    public bool IsDetailsMode()
    {
        return _detailsMode;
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

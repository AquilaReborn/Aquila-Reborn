using System.Linq;
using Content.Client._Aquila.Images.Systems;
using Content.Client._Aquila.ProfileImage.Components;
using Content.Client._Aquila.ProfileImage.Types;
using Content.Client._Aquila.ProfileImage.UI;
using Content.Shared._Aquila.Images.Helpers;
using Content.Shared._Aquila.Images.Types;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Examine;

public sealed partial class ExamineSystem
{
    [Dependency] private readonly ImageTransferSystem _profileImageTransfer = default!;

    private const string ExamineVBoxName = "ExaminePopupVbox";
    private const string ProfileImageControlName = "ExamineProfileImage";
    private const string OocNotesImageControlName = "ExamineOocNotesImage";
    private const int ProfileImagePreviewSide = 128;

    /// <summary>
    /// Показывает превью картинки персонажа в открытом окне "Подробности".
    /// </summary>
    /// <param name="target">Осматриваемая сущность, которой должно принадлежать открытое окно.</param>
    /// <param name="png">PNG-данные для показа или <see langword="null"/>, чтобы убрать превью из окна.</param>
    public void ShowProfileImage(EntityUid target, byte[]? png)
    {
        var controller = _userInterfaceManager.GetUIController<ProfileImageUIController>();
        ShowExamineImage(target, png, ProfileImageControlName, controller.IsDetailsMode());
    }

    /// <summary>
    /// Показывает превью картинки из OOC заметок в открытом окне OOC заметок.
    /// </summary>
    /// <param name="target">Осматриваемая сущность, которой должно принадлежать открытое окно.</param>
    /// <param name="png">PNG-данные для показа или <see langword="null"/>, чтобы убрать превью из окна.</param>
    public void ShowOocNotesImage(EntityUid target, byte[]? png)
    {
        var controller = _userInterfaceManager.GetUIController<ProfileImageUIController>();
        ShowExamineImage(target, png, OocNotesImageControlName, controller.CurrentMode == ExamineImageMode.OocNotes);
    }

    private void ShowExamineImage(EntityUid target, byte[]? png, string controlName, bool modeAllowed)
    {
        var popup = _examineTooltipOpen;
        if (popup == null || !popup.Visible || _examinedEntity != target)
            return;

        if (FindExamineVBox(popup) is not { } vBox)
            return;

        var existing = vBox.Children.FirstOrDefault(child => child.Name == controlName);
        if (existing != null)
            existing.Orphan();

        if (!modeAllowed)
            return;

        if (TryCreatePreviewButton(png, controlName) is not { } button)
            return;

        vBox.AddChild(button);
    }

    private TextureButton? TryCreatePreviewButton(byte[]? png, string controlName)
    {
        if (png == null)
            return null;

        if (!PngHelper.TryGetPngDimensions(png, out var width, out var height)
            || !ImageLimits.Profile.AllowsDimension(width, height))
            return null;

        if (!_profileImageTransfer.TryCreatePreviewTexture(png, ProfileImagePreviewSide, out var preview)
            || preview == null)
            return null;

        var button = new TextureButton
        {
            Name = controlName,
            TextureNormal = preview,
            Margin = new Thickness(6, 0, 6, 6),
            SetSize = preview.Size,
        };
        button.OnPressed += _ => OpenProfileImageViewerAquila(png);

        return button;
    }

    private static BoxContainer? FindExamineVBox(Control control)
    {
        foreach (var child in control.Children)
        {
            if (child is BoxContainer box && box.Name == ExamineVBoxName)
                return box;

            if (FindExamineVBox(child) is { } found)
                return found;
        }

        return null;
    }

    private void ApplyProfileImageAquila(EntityUid target)
    {
        if (!TryComp<ClientProfileImageComponent>(target, out var cached))
            return;

        ShowProfileImage(target, cached.Png);
        ShowOocNotesImage(target, cached.OocPng);
    }

    private void OpenProfileImageViewerAquila(byte[] png)
    {
        if (!_profileImageTransfer.TryCreateTexture(png, out var texture) || texture == null)
            return;

        _examineTooltipOpen?.Close();
        _userInterfaceManager.GetUIController<ProfileImageUIController>().OpenViewer(texture);
    }

    private void ResetDetailsModeAquila()
    {
        _userInterfaceManager.GetUIController<ProfileImageUIController>().ResetDetailsMode();
    }
}

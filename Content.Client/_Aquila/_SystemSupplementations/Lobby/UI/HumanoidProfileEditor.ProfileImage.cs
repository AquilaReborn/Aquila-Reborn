using Content.Client._Aquila.Images.Systems;
using Content.Client._Aquila.ProfileImage.UI;
using Content.Shared._Aquila.Images.Helpers;
using Content.Shared._Aquila.Images.Types;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private const int BytesPerKilobyte = 1024;

    private static readonly LocId ProfileImageSectionLoc = "character-profile-image-section";
    private static readonly LocId ProfileImageHintLoc = "character-profile-image-hint";
    private static readonly LocId ProfileImageSizeErrorLoc = "character-profile-image-size-error";

    private ProfileImageEditor? _profileImageEditor;
    private BoxContainer? _profileImageFallbackTab;

    private bool _profileImageBusy;
    private bool _oocImageBusy;

    private void InitializeProfileImage()
    {
        var editor = new ProfileImageEditor();
        _profileImageEditor = editor;
        editor.SetSectionTitle(Loc.GetString(ProfileImageSectionLoc));
        editor.OnImportPressed += () => ImportProfileImage(editor);
        editor.OnExportPressed += () => ExportProfileImage(editor);
        editor.OnDeletePressed += () => RemoveProfileImage(editor);

        UpdateProfileImage();
    }

    private void AttachProfileImageEditor()
    {
        var editor = _profileImageEditor;
        var flavorText = _flavorText;
        if (editor == null || flavorText == null)
            return;

        HideProfileImageFallbackTab();
        flavorText.SetImageEditor(editor);
    }

    private void DetachProfileImageEditor()
    {
        _profileImageEditor?.Orphan();
    }

    private void EnsureProfileImageTab()
    {
        var editor = _profileImageEditor;
        if (editor == null || _flavorText != null)
            return;

        var tab = _profileImageFallbackTab;
        if (tab == null)
        {
            tab = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Vertical,
                Margin = new Thickness(12, 10),
                HorizontalExpand = true,
                VerticalExpand = true,
            };
            _profileImageFallbackTab = tab;
        }

        if (tab.Parent == null)
        {
            TabContainer.AddChild(tab);
            TabContainer.SetTabTitle(TabContainer.ChildCount - 1, Loc.GetString(ProfileImageSectionLoc));
        }

        if (editor.Parent != tab)
        {
            editor.Orphan();
            tab.AddChild(editor);
        }
    }

    private void HideProfileImageFallbackTab()
    {
        var tab = _profileImageFallbackTab;
        if (tab == null)
            return;

        var editor = _profileImageEditor;
        if (editor != null && editor.Parent == tab)
            editor.Orphan();

        tab.Orphan();
    }

    private async void ImportProfileImage(ProfileImageEditor editor)
    {
        if (IsImageBusy(editor) || Profile == null)
            return;

        SetImageBusy(editor, true);
        try
        {
            var png = await _entManager.System<ImageTransferSystem>().ImportPngAsync(ImageLimits.Profile);
            if (png == null)
                return;

            if (!PngHelper.TryGetPngDimensions(png, out var width, out var height)
                || !ImageLimits.Profile.AllowsDimension(width, height))
            {
                editor.SetHint(Loc.GetString(ProfileImageSizeErrorLoc,
                    ("size", ImageLimits.Profile.MaxDimension)));
                return;
            }

            var profile = Profile;
            if (profile == null)
                return;

            if (IsOocImageEditor(editor))
            {
                _oocNotes?.SetOocImage(png);
                return;
            }

            Profile = profile.WithProfileImage(png);
            SetDirty();
            UpdateProfileImage();
        }
        finally
        {
            SetImageBusy(editor, false);
        }
    }

    private async void ExportProfileImage(ProfileImageEditor editor)
    {
        var data = GetProfileImage(editor);
        if (IsImageBusy(editor) || data == null)
            return;

        SetImageBusy(editor, true);
        try
        {
            await _entManager.System<ImageTransferSystem>().ExportPngAsync(data);
        }
        finally
        {
            SetImageBusy(editor, false);
        }
    }

    private void RemoveProfileImage(ProfileImageEditor editor)
    {
        var profile = Profile;
        if (profile == null)
            return;

        if (IsOocImageEditor(editor))
        {
            _oocNotes?.SetOocImage(null);
            return;
        }

        Profile = profile.WithProfileImage(null);
        SetDirty();
        UpdateProfileImage();
    }

    private void UpdateProfileImage()
    {
        var editor = _profileImageEditor;
        if (editor == null)
            return;

        editor.SetHint(GetProfileImageHintText());

        var data = Profile?.ProfileImage;
        if (data == null
            || !_entManager.System<ImageTransferSystem>()
                .TryCreatePreviewTexture(data, ProfileImageEditor.PreviewSize, out var texture))
        {
            editor.SetPreview(null);
            editor.SetExportEnabled(false);
            return;
        }

        editor.SetPreview(texture);
        editor.SetExportEnabled(true);
    }

    private byte[]? GetProfileImage(ProfileImageEditor editor)
    {
        return IsOocImageEditor(editor) ? Profile?.OocImage : Profile?.ProfileImage;
    }

    private bool IsOocImageEditor(ProfileImageEditor editor)
    {
        var oocNotes = _oocNotes;
        return oocNotes != null && ReferenceEquals(oocNotes.ImageEditor, editor);
    }

    private bool IsImageBusy(ProfileImageEditor editor)
    {
        return IsOocImageEditor(editor) ? _oocImageBusy : _profileImageBusy;
    }

    private void SetImageBusy(ProfileImageEditor editor, bool busy)
    {
        if (IsOocImageEditor(editor))
        {
            _oocImageBusy = busy;
            return;
        }

        _profileImageBusy = busy;
    }

    private static string GetProfileImageHintText()
    {
        return Loc.GetString(ProfileImageHintLoc,
            ("size", ImageLimits.Profile.MaxDimension),
            ("kilobytes", ImageLimits.Profile.MaxBytes / BytesPerKilobyte));
    }
}

using Content.Server._Aquila.ProfileImage.Components;
using Content.Shared._Aquila.Images.Helpers;
using Content.Shared._Aquila.OocNotes;
using Content.Shared.DetailExaminable;

namespace Content.Server.Station.Systems;

public sealed partial class StationSpawningSystem
{
    private void ApplyProfileImage(EntityUid uid, byte[]? png, byte[]? oocPng)
    {
        var hasPng = PngHelper.TryValidateProfileImage(png);
        var hasOocPng = PngHelper.TryValidateProfileImage(oocPng);

        if (!hasPng && !hasOocPng)
            return;

        var profileImage = EnsureComp<ProfileImageComponent>(uid);

        if (hasPng)
        {
            profileImage.Png = png;
            EnsureComp<DetailExaminableComponent>(uid);
        }

        if (hasOocPng)
        {
            profileImage.OocPng = oocPng;
            if (!HasComp<OocNotesComponent>(uid))
                _oocNotes.SetNotes(uid, string.Empty, true);
        }
    }
}

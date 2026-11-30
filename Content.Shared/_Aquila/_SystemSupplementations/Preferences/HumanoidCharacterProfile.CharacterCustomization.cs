using System.Linq;
using Content.Goobstation.Common.Barks;
using Content.Shared._Aquila.Images.Helpers;
using Content.Shared.CCVar;
using Content.Shared.Humanoid;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Preferences;

public sealed partial class HumanoidCharacterProfile
{
    /// <summary>
    /// Множитель роста персонажа.
    /// </summary>
    [DataField]
    public float Height { get; set; } = 1f;

    /// <summary>
    /// Множитель ширины персонажа.
    /// </summary>
    [DataField]
    public float Width { get; set; } = 1f;

    /// <summary>
    /// PNG image attached to the character description, shown when the character is examined.
    /// </summary>
    public byte[]? ProfileImage { get; set; }

    /// <summary>
    /// PNG-изображение, прикреплённое к ООС-заметкам персонажа.
    /// </summary>
    public byte[]? OocImage { get; set; }

    /// <summary>
    /// Возвращает копию профиля с новыми ООС-заметками.
    /// </summary>
    public HumanoidCharacterProfile WithOocNotes(string oocNotes)
    {
        return new(this) { OocNotes = oocNotes };
    }

    /// <summary>
    /// Returns a copy of the profile with a new character description image.
    /// </summary>
    public HumanoidCharacterProfile WithProfileImage(byte[]? image)
    {
        return new(this) { ProfileImage = image is { Length: > 0 } ? image : null };
    }

    /// <summary>
    /// Возвращает копию профиля с новым изображением для ООС-заметок.
    /// </summary>
    public HumanoidCharacterProfile WithOocImage(byte[]? image)
    {
        return new(this) { OocImage = image is { Length: > 0 } ? image : null };
    }

    /// <summary>
    /// Возвращает копию профиля с новым ростом.
    /// </summary>
    public HumanoidCharacterProfile WithHeight(float height)
    {
        return new(this) { Height = height };
    }

    /// <summary>
    /// Возвращает копию профиля с новой шириной.
    /// </summary>
    public HumanoidCharacterProfile WithWidth(float width)
    {
        return new(this) { Width = width };
    }

    private string GetValidOocNotes(IConfigurationManager configManager)
    {
        var maxOocNotesLength = configManager.GetCVar(CCVars.MaxFlavorTextLength);
        var oocNotes = FormattedMessage.RemoveMarkupOrThrow(OocNotes);
        if (oocNotes.Length > maxOocNotesLength)
            oocNotes = oocNotes[..maxOocNotesLength];

        return oocNotes;
    }

    private byte[]? GetValidProfileImage()
    {
        return PngHelper.TryValidateProfileImage(ProfileImage) ? ProfileImage : null;
    }

    private byte[]? GetValidOocImage()
    {
        return PngHelper.TryValidateProfileImage(OocImage) ? OocImage : null;
    }

    private ProtoId<BarkPrototype> GetValidBarkVoice(IPrototypeManager prototypeManager)
    {
        if (prototypeManager.TryIndex(BarkVoice, out var bark)
            && bark.RoundStart
            && (bark.SpeciesWhitelist == null || bark.SpeciesWhitelist.Contains(Species)))
        {
            return BarkVoice;
        }

        return prototypeManager.EnumeratePrototypes<BarkPrototype>()
            .Where(o => o.RoundStart && (o.SpeciesWhitelist is null || o.SpeciesWhitelist.Contains(Species)))
            .Select(o => (ProtoId<BarkPrototype>) o.ID)
            .FirstOrDefault(SharedHumanoidAppearanceSystem.DefaultBarkVoice);
    }
}

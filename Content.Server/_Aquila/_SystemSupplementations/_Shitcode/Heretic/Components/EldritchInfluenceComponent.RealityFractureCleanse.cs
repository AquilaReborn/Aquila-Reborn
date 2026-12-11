using Robust.Shared.Audio;

namespace Content.Server.Heretic.Components;

public sealed partial class EldritchInfluenceComponent
{
    /// <summary>
    /// Звук, с которым закрывается разлом реальности.
    /// </summary>
    [DataField]
    public SoundSpecifier CleanseSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/runebreak.ogg");

    /// <summary>
    /// Сколько секунд священник закрывает разлом библией.
    /// </summary>
    [DataField]
    public TimeSpan CleanseTime = TimeSpan.FromSeconds(10);
}

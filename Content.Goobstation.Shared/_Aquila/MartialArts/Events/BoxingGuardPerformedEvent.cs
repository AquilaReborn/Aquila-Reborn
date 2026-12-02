using Robust.Shared.Audio;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared.MartialArts.Events;

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingGuardPerformedEvent : EntityEventArgs
{
    [DataField]
    public TimeSpan GuardDuration = TimeSpan.FromSeconds(5);

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Weapons/genhit1.ogg");
}

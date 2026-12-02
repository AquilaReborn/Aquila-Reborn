using Robust.Shared.Audio;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared.MartialArts.Events;

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingDoublePerformedEvent : EntityEventArgs
{
    [DataField]
    public float MoveSpeedMultiplier = 1.3f;

    [DataField]
    public TimeSpan MoveSpeedDuration = TimeSpan.FromSeconds(3);

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Weapons/genhit2.ogg");
}

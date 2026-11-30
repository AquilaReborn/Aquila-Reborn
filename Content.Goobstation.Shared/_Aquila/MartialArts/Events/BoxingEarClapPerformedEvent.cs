using Robust.Shared.Audio;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared.MartialArts.Events;

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingEarClapPerformedEvent : EntityEventArgs
{
    [DataField]
    public TimeSpan SlowDownTime = TimeSpan.FromSeconds(5);

    [DataField]
    public float WalkSpeedModifier = 0.6f;

    [DataField]
    public float SprintSpeedModifier = 0.6f;

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Weapons/genhit2.ogg");
}

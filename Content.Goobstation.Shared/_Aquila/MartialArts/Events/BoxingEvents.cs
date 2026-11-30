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

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingUppercutPerformedEvent : EntityEventArgs
{
    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Weapons/genhit3.ogg");
}

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingGuardPerformedEvent : EntityEventArgs
{
    [DataField]
    public TimeSpan GuardDuration = TimeSpan.FromSeconds(5);

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Weapons/genhit1.ogg");
}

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

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingEighthCountPerformedEvent : EntityEventArgs
{
    [DataField]
    public TimeSpan GuardDuration = TimeSpan.FromSeconds(3);
}

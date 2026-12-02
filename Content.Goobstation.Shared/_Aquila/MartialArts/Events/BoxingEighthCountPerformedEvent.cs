using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared.MartialArts.Events;

[Serializable, NetSerializable, DataDefinition]
public sealed partial class BoxingEighthCountPerformedEvent : EntityEventArgs
{
    [DataField]
    public TimeSpan GuardDuration = TimeSpan.FromSeconds(3);
}

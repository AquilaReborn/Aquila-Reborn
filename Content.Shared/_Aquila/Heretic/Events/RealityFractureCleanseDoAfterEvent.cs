using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Heretic.Events;

[Serializable, NetSerializable]
public sealed partial class RealityFractureCleanseDoAfterEvent : SimpleDoAfterEvent;

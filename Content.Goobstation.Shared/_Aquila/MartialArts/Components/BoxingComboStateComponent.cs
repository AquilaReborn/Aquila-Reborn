using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared.MartialArts.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class BoxingComboStateComponent : Component
{
    [DataField]
    public bool DoublePerformed;

    [DataField]
    public TimeSpan DoubleExpire = TimeSpan.Zero;
}

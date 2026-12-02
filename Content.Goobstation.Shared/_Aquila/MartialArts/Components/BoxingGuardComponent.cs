using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared.MartialArts.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class BoxingGuardComponent : Component
{
    [DataField]
    public float DamageMultiplier = 0.6f;

    [DataField]
    public float StaminaResistance = 0.8f;
}

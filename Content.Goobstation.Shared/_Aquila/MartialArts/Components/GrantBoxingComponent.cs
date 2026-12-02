using Content.Goobstation.Common.MartialArts;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared.MartialArts.Components;

[RegisterComponent]
public sealed partial class GrantBoxingComponent : GrantMartialArtKnowledgeComponent
{
    [DataField]
    public override MartialArtsForms MartialArtsForm { get; set; } = MartialArtsForms.Boxing;

    public override LocId? LearnMessage { get; set; } = "boxing-success-learned";
}

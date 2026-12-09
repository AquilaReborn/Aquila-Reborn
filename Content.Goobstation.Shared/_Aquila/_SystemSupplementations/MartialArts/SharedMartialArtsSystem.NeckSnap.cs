using Content.Goobstation.Common.MartialArts;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;

namespace Content.Goobstation.Shared.MartialArts;

public abstract partial class SharedMartialArtsSystem
{
    private void TryApplyNeckSnap(Entity<MartialArtsKnowledgeComponent> ent, EntityUid target, Entity<WoundableComponent> woundable, BoneComponent bone)
    {
        if (_trauma.TryInflictTrauma(woundable, TraumaSystem.BoneDamage, bone.BoneIntegrity))
            ComboPopup(ent, target, "Neck Snap");
    }
}

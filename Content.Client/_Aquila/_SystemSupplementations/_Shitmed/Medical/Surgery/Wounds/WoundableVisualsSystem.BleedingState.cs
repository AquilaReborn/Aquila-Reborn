using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds;
using Content.Shared.Body.Part;
using Robust.Client.GameObjects;

namespace Content.Client._Shitmed.Medical.Surgery.Wounds;

public sealed partial class WoundableVisualsSystem
{
    protected override void OnAppearanceChange(EntityUid uid, WoundableVisualsComponent component, ref AppearanceChangeEvent args)
    {
        RefreshWoundableVisuals((uid, component));
    }

    private void OnBleedAfterAutoHandleState(Entity<BleedInflicterComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        var woundable = Transform(ent).ParentUid;
        if (!TryComp<WoundableVisualsComponent>(woundable, out var visuals))
            return;

        RefreshWoundableVisuals(new Entity<WoundableVisualsComponent>(woundable, visuals));
    }

    public void RefreshWoundableVisuals(Entity<WoundableVisualsComponent> woundable)
    {
        if (!TryComp<BodyPartComponent>(woundable, out var bodyPart) || !bodyPart.Body.HasValue)
        {
            if (TryComp(woundable, out SpriteComponent? partSprite))
                UpdateWoundableVisuals(woundable, (woundable.Owner, partSprite));

            return;
        }

        if (TryComp(bodyPart.Body, out SpriteComponent? bodySprite))
            UpdateWoundableVisuals(woundable, (bodyPart.Body.Value, bodySprite));
    }
}

using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared.Body.Part;
using Robust.Client.GameObjects;

namespace Content.Client._Shitmed.Medical.Surgery.Wounds;

public sealed partial class WoundableVisualsSystem
{
    private void OnBleedAfterAutoHandleState(Entity<BleedInflicterComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        var woundable = Transform(ent).ParentUid;
        if (!TryComp<WoundableVisualsComponent>(woundable, out var visuals))
            return;

        var woundableEnt = new Entity<WoundableVisualsComponent>(woundable, visuals);

        if (!TryComp<BodyPartComponent>(woundable, out var bodyPart) || !bodyPart.Body.HasValue)
        {
            if (TryComp(woundable, out SpriteComponent? partSprite))
                UpdateWoundableVisuals(woundableEnt, (woundable, partSprite));

            return;
        }

        if (TryComp(bodyPart.Body, out SpriteComponent? bodySprite))
            UpdateWoundableVisuals(woundableEnt, (bodyPart.Body.Value, bodySprite));
    }
}

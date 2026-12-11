using Content.Shared.Guidebook;
using Robust.Shared.Prototypes;

namespace Content.Client.Guidebook.RichText;

public sealed partial class TextLinkTag
{
    [Dependency] private readonly IEntitySystemManager _entitySystems = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;

    public TextLinkTag()
    {
        IoCManager.InjectDependencies(this);
    }

    private void OpenGuidebookFallback(string link)
    {
        if (!_prototypes.HasIndex<GuideEntryPrototype>(link))
            return;

        _entitySystems.GetEntitySystem<GuidebookSystem>().OpenHelp(new List<ProtoId<GuideEntryPrototype>> { link });
    }
}

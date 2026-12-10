using Content.Shared.Guidebook;
using Robust.Shared.Prototypes;

namespace Content.Client.Guidebook.RichText;

public sealed partial class TextLinkTag
{
    private static void OpenGuidebookFallback(string link)
    {
        var prototypes = IoCManager.Resolve<IPrototypeManager>();
        if (!prototypes.HasIndex<GuideEntryPrototype>(link))
            return;

        var systems = IoCManager.Resolve<IEntitySystemManager>();
        systems.GetEntitySystem<GuidebookSystem>().OpenHelp(new List<ProtoId<GuideEntryPrototype>> { link });
    }
}

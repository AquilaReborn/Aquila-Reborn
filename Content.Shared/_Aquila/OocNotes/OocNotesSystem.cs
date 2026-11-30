using Content.Shared.Examine;
using Content.Shared.IdentityManagement;
using Content.Shared.Verbs;
using Robust.Shared.Utility;

namespace Content.Shared._Aquila.OocNotes;

public sealed class OocNotesSystem : EntitySystem
{
    [Dependency] private readonly ExamineSystemShared _examine = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<OocNotesComponent, GetVerbsEvent<ExamineVerb>>(OnGetExamineVerbs);
    }

    /// <summary>
    /// Устанавливает текст OOC заметок и сохраняет компонент, если у сущности есть изображение.
    /// </summary>
    /// <param name="uid">Сущность, которой задаются заметки.</param>
    /// <param name="content">Текст заметок.</param>
    /// <param name="hasImage">Есть ли у сущности изображение для вкладки OOC заметок.</param>
    public void SetNotes(EntityUid uid, string content, bool hasImage)
    {
        if (string.IsNullOrWhiteSpace(content) && !hasImage)
        {
            RemComp<OocNotesComponent>(uid);
            return;
        }

        var comp = EnsureComp<OocNotesComponent>(uid);
        comp.Content = content;
        Dirty(uid, comp);
    }

    private void OnGetExamineVerbs(Entity<OocNotesComponent> ent, ref GetVerbsEvent<ExamineVerb> args)
    {
        if (Identity.Name(args.Target, EntityManager) != MetaData(args.Target).EntityName)
            return;

        var user = args.User;

        var verb = new ExamineVerb
        {
            Act = () =>
            {
                var markup = new FormattedMessage();
                markup.PushColor(Color.FromHex("#8C9C90"));
                markup.AddText(Loc.GetString("ooc-notes-examine-header"));
                markup.Pop();

                if (!string.IsNullOrWhiteSpace(ent.Comp.Content))
                {
                    markup.PushNewline();
                    markup.AddText(ent.Comp.Content);
                }

                _examine.SendExamineTooltip(user, ent, markup, false, false);
                RaiseLocalEvent(new OocNotesExamineOpenedEvent(ent));
            },
            Text = Loc.GetString("ooc-notes-verb-text"),
            Category = VerbCategory.Examine,
            Icon = new SpriteSpecifier.Texture(new("/Textures/Interface/VerbIcons/information.svg.192dpi.png")),
        };

        args.Verbs.Add(verb);
    }
}

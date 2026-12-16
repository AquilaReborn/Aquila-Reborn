using Content.Server._Aquila.Chat; // Aquila Change
using Content.Server._Aquila.PrivateVisibility.Systems; // Aquila Change
using Content.Server._Aquila.Psychosis; // Aquila Change
using Content.Goobstation.Common.Barks;
using Content.Goobstation.Common.CCVar;
using Content.Goobstation.Common.Speech;
using Content.Shared.Chat;
using Robust.Shared.Configuration;
using Robust.Shared.Player;

namespace Content.Goobstation.Server.Barks;

public sealed partial class BarkSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private VacuumChatSystem _vacuumChat = default!; // Aquila Change
    [Dependency] private ImaginaryFriendSystem _imaginaryFriend = default!; // Aquila Change
    [Dependency] private PrivateVisibilitySystem _privateVisibility = default!; // Aquila Change

    private bool _enabled;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SpeechSynthesisComponent, EntitySpokeEvent>(OnEntitySpoke);
        Subs.CVar(_cfg, GoobCVars.BarksEnabled, x => _enabled = x, true);
    }

    private void OnEntitySpoke(EntityUid uid, SpeechSynthesisComponent comp, EntitySpokeEvent args)
    {
        var ev = new GetBarkSourceEntityEvent();
        RaiseLocalEvent(uid, ref ev);
        PlayBark(ev.Ent ?? uid, args);
    }

    private void PlayBark(Entity<SpeechSynthesisComponent?> ent, EntitySpokeEvent args)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        if (ent.Comp.VoicePrototypeId is null
            || !args.Language.SpeechOverride.RequireSpeech
            || !_enabled)
            return;

        var sourceEntity = GetNetEntity(ent);
        var filter = Filter.Pvs(ent).RemoveWhere(session => // Aquila Change
            session.AttachedEntity is { } listener // Aquila Change
            && (!_vacuumChat.CanHear(ent, listener) // Aquila Change
                || !_imaginaryFriend.CanHear(ent, listener) // Aquila Change
                || !_privateVisibility.CanHear(ent, session))); // Aquila Change
        RaiseNetworkEvent(new PlayBarkEvent(sourceEntity, args.Message, args.IsWhisper), filter); // Aquila Change
    }
}

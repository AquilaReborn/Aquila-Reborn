using Content.Shared._Aquila.Voice.Components;
using Content.Shared.Medical;
using Content.Shared.Mobs;
using Robust.Shared.Audio.Systems;

namespace Content.Server._Aquila.Voice.Systems;

/// <summary>
/// Воспроизводит звук оживления синтетика, когда его успешно поднимает дефибриллятор.
/// </summary>
public sealed partial class SynthDefibReviveSoundSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SynthDefibReviveSoundComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    private void OnMobStateChanged(Entity<SynthDefibReviveSoundComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.OldMobState != MobState.Dead)
            return;

        if (args.NewMobState != MobState.Critical)
            return;

        if (args.Origin is not { } origin)
            return;

        if (!HasComp<DefibrillatorComponent>(origin))
            return;

        if (TerminatingOrDeleted(ent.Owner))
            return;

        _audio.PlayPvs(ent.Comp.ReviveSound, ent.Owner);
    }
}

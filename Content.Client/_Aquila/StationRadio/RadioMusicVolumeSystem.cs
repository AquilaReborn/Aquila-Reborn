using Content.Goobstation.Shared.StationRadio.Components;
using Content.Shared._Aquila.CCVars;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;

namespace Content.Client._Aquila.StationRadio;

public sealed class RadioMusicVolumeSystem : EntitySystem
{
    private const float MinGain = 0.0001f;

    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    private EntityQuery<VinylPlayerComponent> _playerQuery;
    private EntityQuery<StationRadioReceiverComponent> _receiverQuery;
    private readonly Dictionary<EntityUid, float> _baseVolumes = new();
    private float _volumeOffset;

    public override void Initialize()
    {
        base.Initialize();

        _playerQuery = GetEntityQuery<VinylPlayerComponent>();
        _receiverQuery = GetEntityQuery<StationRadioReceiverComponent>();

        SubscribeLocalEvent<AudioComponent, MapInitEvent>(OnAudioMapInit);
        SubscribeLocalEvent<AudioComponent, EntParentChangedMessage>(OnAudioParentChanged);
        SubscribeLocalEvent<AudioComponent, EntityTerminatingEvent>(OnAudioTerminating);

        Subs.CVar(_cfg, AquilaCVars.RadioMusicVolume, OnVolumeChanged, true);
    }

    private void OnAudioMapInit(Entity<AudioComponent> ent, ref MapInitEvent args)
    {
        UpdateBaseVolume(ent);
    }

    private void OnAudioParentChanged(Entity<AudioComponent> ent, ref EntParentChangedMessage args)
    {
        UpdateBaseVolume(ent);
    }

    private void UpdateBaseVolume(Entity<AudioComponent> ent)
    {
        var parent = Transform(ent).ParentUid;
        if (!IsRadio(parent))
        {
            _baseVolumes.Remove(ent.Owner);
            return;
        }

        if (!_baseVolumes.ContainsKey(ent.Owner))
            _baseVolumes[ent.Owner] = GetBaseVolume(parent, ent.Comp);

        if (!float.IsNegativeInfinity(ent.Comp.Params.Volume))
            Apply(ent);
    }

    private void OnAudioTerminating(Entity<AudioComponent> ent, ref EntityTerminatingEvent args)
    {
        _baseVolumes.Remove(ent.Owner);
    }

    private void OnVolumeChanged(float value)
    {
        _volumeOffset = SharedAudioSystem.GainToVolume(Math.Max(value, MinGain));

        var query = EntityQueryEnumerator<AudioComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var audio, out var xform))
        {
            if (!IsRadio(xform.ParentUid))
                continue;

            if (float.IsNegativeInfinity(audio.Params.Volume))
                continue;

            _baseVolumes.TryAdd(uid, GetBaseVolume(xform.ParentUid, audio));
            Apply(new Entity<AudioComponent>(uid, audio));
        }
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (MathHelper.CloseTo(_volumeOffset, 0f))
            return;

        var query = EntityQueryEnumerator<AudioComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var audio, out var xform))
        {
            if (!IsRadio(xform.ParentUid))
                continue;

            if (float.IsNegativeInfinity(audio.Params.Volume))
                continue;

            if (!_baseVolumes.TryGetValue(uid, out var baseVolume))
            {
                baseVolume = GetBaseVolume(xform.ParentUid, audio);
                _baseVolumes[uid] = baseVolume;
            }

            var target = baseVolume + _volumeOffset;
            if (!MathHelper.CloseTo(audio.Params.Volume, target))
                _audio.SetVolume(uid, target, audio);
        }
    }

    private void Apply(Entity<AudioComponent> ent)
    {
        if (!_baseVolumes.TryGetValue(ent.Owner, out var baseVolume))
            return;

        _audio.SetVolume(ent.Owner, baseVolume + _volumeOffset, ent.Comp);
    }

    private float GetBaseVolume(EntityUid parent, AudioComponent audio)
    {
        if (!float.IsNegativeInfinity(audio.Params.Volume))
            return audio.Params.Volume;

        if (_receiverQuery.TryComp(parent, out var receiver))
            return receiver.DefaultParams.Volume;

        return audio.Params.Volume;
    }

    private bool IsRadio(EntityUid parent)
    {
        return _playerQuery.HasComp(parent) || _receiverQuery.HasComp(parent);
    }
}

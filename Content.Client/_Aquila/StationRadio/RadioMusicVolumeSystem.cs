using System.Numerics;
using Content.Client._Aquila.StationRadio.Components;
using Content.Goobstation.Shared.StationRadio.Components;
using Content.Shared._Aquila.CCVars;
using Robust.Client.Player;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;

namespace Content.Client._Aquila.StationRadio;

public sealed class RadioMusicVolumeSystem : EntitySystem
{
    [Dependency] private readonly Robust.Client.Audio.AudioSystem _audioSystem = default!;
    [Dependency] private readonly IConfigurationManager _configurationManager = default!;
    [Dependency] private readonly IPlayerManager _playerManager = default!;
    [Dependency] private readonly SharedMapSystem _mapSystem = default!;
    [Dependency] private readonly SharedPhysicsSystem _physicsSystem = default!;
    [Dependency] private readonly SharedTransformSystem _transformSystem = default!;

    private EntityQuery<PhysicsComponent> _physicsQuery = default!;

    public override void Initialize()
    {
        base.Initialize();

        _physicsQuery = GetEntityQuery<PhysicsComponent>();
        _audioSystem.ProcessStreamOverride += OnProcessStreamOverride;
        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnLocalPlayerAttached);
        Subs.CVar(_configurationManager, AquilaCVars.RadioMusicVolume, OnVolumeChanged, true);
    }

    public override void Shutdown()
    {
        _audioSystem.ProcessStreamOverride -= OnProcessStreamOverride;
        base.Shutdown();
    }

    private void OnLocalPlayerAttached(LocalPlayerAttachedEvent args)
    {
        ApplyVolumeOffset(args.Entity);
    }

    private void OnVolumeChanged(float value)
    {
        if (_playerManager.LocalEntity is not { } player)
            return;

        ApplyVolumeOffset(player);
    }

    #region Helpers

    private void ApplyVolumeOffset(EntityUid player)
    {
        var component = EnsureComp<RadioMusicVolumeComponent>(player);
        component.VolumeOffset = SharedAudioSystem.GainToVolume(_configurationManager.GetCVar(AquilaCVars.RadioMusicVolume));
    }

    private void OnProcessStreamOverride(EntityUid uid, AudioComponent component, TransformComponent xform, MapCoordinates listener)
    {
        if (!component.Started)
        {
            component.Started = true;
            component.StartPlaying();
        }

        if (component.Global)
        {
            if (xform.MapID != MapId.Nullspace && listener.MapId != xform.MapID)
            {
                component.Gain = 0f;
                return;
            }

            component.Volume = GetStreamVolume(component, xform);
            return;
        }

        if (listener.MapId != xform.MapID)
        {
            component.Gain = 0f;
            return;
        }

        var parentUid = xform.ParentUid;
        Vector2 worldPos;
        component.Volume = GetStreamVolume(component, xform);

        if ((component.Flags & AudioFlags.GridAudio) != 0x0)
        {
            worldPos = _mapSystem.GetGridPosition(parentUid);
        }
        else
        {
            worldPos = _transformSystem.GetWorldPosition(uid);
        }

        var delta = worldPos - listener.Position;
        var distance = delta.Length();

        if (_audioSystem.GetAudioDistance(distance) > component.MaxDistance)
        {
            component.Gain = 0f;
            return;
        }

        if (distance > 0f && distance < 0.01f)
        {
            worldPos = listener.Position;
            delta = Vector2.Zero;
            distance = 0f;
        }

        if ((component.Flags & AudioFlags.NoOcclusion) == AudioFlags.NoOcclusion)
        {
            component.Occlusion = 0f;
        }
        else
        {
            component.Occlusion = _audioSystem.GetOcclusion(listener, delta, distance, parentUid);
        }

        component.Position = worldPos;

        if (_physicsQuery.TryGetComponent(parentUid, out var physicsComp))
        {
            component.Velocity = _physicsSystem.GetMapLinearVelocity(parentUid, physicsComp);
        }
    }

    private float GetStreamVolume(AudioComponent component, TransformComponent xform)
    {
        var volume = component.Params.Volume;
        if (float.IsNegativeInfinity(volume))
            return volume;

        if (!IsRadio(xform.ParentUid))
            return volume;

        if (_playerManager.LocalEntity is not { } player)
            return volume;

        if (!TryComp<RadioMusicVolumeComponent>(player, out var radioVolume))
            return volume;

        return volume + radioVolume.VolumeOffset;
    }

    private bool IsRadio(EntityUid parent)
    {
        if (HasComp<VinylPlayerComponent>(parent))
            return true;

        return HasComp<StationRadioReceiverComponent>(parent);
    }

    #endregion
}

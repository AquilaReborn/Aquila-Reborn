using Content.Client._Aquila.Instruments;
using Robust.Client.Audio.Midi;
using Robust.Shared.ContentPack;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Client.Instruments;

public sealed partial class InstrumentSystem
{
    [Dependency] private readonly IResourceManager _resourceManager = default!;

    private const int AquilaMaxIdleMidiRenderers = 4;
    private const byte AquilaDefaultMidiBank = 1;
    private const byte AquilaDefaultMidiProgram = 1;
    private const byte AquilaDefaultMidiMinVolume = 0;
    private static readonly TimeSpan AquilaMidiDisposeDelay = TimeSpan.FromSeconds(2);

    private void InitializeAquilaMidiPool()
    {
        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnAquilaLocalPlayerAttached);
        SubscribeLocalEvent<AquilaMidiRendererPoolComponent, ComponentShutdown>(OnAquilaMidiPoolShutdown);
    }

    private void OnAquilaLocalPlayerAttached(LocalPlayerAttachedEvent args)
    {
        if (!AquilaCanUseMidi())
            return;

        var pool = AquilaEnsureMidiRendererPool();
        if (pool.Prewarmed || pool.IdleRenderers.Count >= AquilaMaxIdleMidiRenderers)
            return;

        while (pool.IdleRenderers.Count < AquilaMaxIdleMidiRenderers)
        {
            var renderer = _midiManager.GetNewRenderer();
            if (renderer == null)
                return;

            pool.IdleRenderers.Add(renderer);
        }

        pool.Prewarmed = true;
    }

    private void OnAquilaMidiPoolShutdown(Entity<AquilaMidiRendererPoolComponent> ent, ref ComponentShutdown args)
    {
        foreach (var renderer in ent.Comp.IdleRenderers)
        {
            renderer.Dispose();
        }

        ent.Comp.IdleRenderers.Clear();
    }

    private AquilaMidiRendererPoolComponent AquilaEnsureMidiRendererPool()
    {
        var query = EntityQueryEnumerator<AquilaMidiRendererPoolComponent>();
        if (query.MoveNext(out _, out var pool))
            return pool;

        var uid = Spawn(null, MapCoordinates.Nullspace);
        return AddComp<AquilaMidiRendererPoolComponent>(uid);
    }

    private IMidiRenderer? AquilaAcquireMidiRenderer()
    {
        if (!AquilaCanUseMidi())
            return null;

        var pool = AquilaEnsureMidiRendererPool();
        while (pool.IdleRenderers.Count > 0)
        {
            var index = pool.IdleRenderers.Count - 1;
            var renderer = pool.IdleRenderers[index];
            pool.IdleRenderers.RemoveAt(index);

            if (!renderer.Disposed)
                return renderer;
        }

        return _midiManager.GetNewRenderer();
    }

    private bool AquilaCanUseMidi()
    {
        if (_resourceManager.UserData is VirtualWritableDirProvider)
            return false;

        return _midiManager.IsAvailable;
    }

    private void AquilaAttachMidiFinishedHandler(EntityUid uid, bool fromStateChange, InstrumentComponent instrument)
    {
        if (instrument.Renderer is not { } renderer)
            return;

        AquilaDetachMidiFinishedHandler(instrument, renderer);

        var handler = new Action(() =>
        {
            instrument.PlaybackEndedInvoke();
            EndRenderer(uid, fromStateChange, instrument);
        });

        instrument.AquilaMidiFinishedHandler = handler;
        renderer.OnMidiPlayerFinished += handler;
    }

    private void AquilaDetachMidiFinishedHandler(InstrumentComponent instrument, IMidiRenderer renderer)
    {
        if (instrument.AquilaMidiFinishedHandler is not { } handler)
            return;

        renderer.OnMidiPlayerFinished -= handler;
        instrument.AquilaMidiFinishedHandler = null;
    }

    private void AquilaSubscribeMidiEventBuffer(InstrumentComponent instrument)
    {
        if (instrument.Renderer is not { } renderer)
            return;

        renderer.OnMidiEvent -= instrument.MidiEventBuffer.Add;
        renderer.OnMidiEvent += instrument.MidiEventBuffer.Add;
    }

    private void AquilaReleaseMidiRenderer(IMidiRenderer renderer, InstrumentComponent instrument)
    {
        AquilaDetachMidiFinishedHandler(instrument, renderer);
        renderer.OnMidiEvent -= instrument.MidiEventBuffer.Add;

        if (!renderer.Disposed
            && renderer.Status == MidiRendererStatus.None
            && !AquilaIsMidiRendererMaster(renderer))
        {
            var pool = AquilaEnsureMidiRendererPool();
            if (pool.IdleRenderers.Count < AquilaMaxIdleMidiRenderers)
            {
                renderer.Master = null;
                renderer.MidiBank = AquilaDefaultMidiBank;
                renderer.MidiProgram = AquilaDefaultMidiProgram;
                renderer.VelocityOverride = null;
                renderer.MinVolume = AquilaDefaultMidiMinVolume;
                pool.IdleRenderers.Add(renderer);
                return;
            }
        }

        Timer.Spawn(AquilaMidiDisposeDelay, renderer.Dispose);
    }

    private bool AquilaIsMidiRendererMaster(IMidiRenderer renderer)
    {
        foreach (var other in _midiManager.Renderers)
        {
            if (!ReferenceEquals(other, renderer) && ReferenceEquals(other.Master, renderer))
                return true;
        }

        return false;
    }
}

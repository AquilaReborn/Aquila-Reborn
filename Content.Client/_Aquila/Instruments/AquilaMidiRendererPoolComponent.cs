using Content.Client.Instruments;
using Robust.Client.Audio.Midi;

namespace Content.Client._Aquila.Instruments;

/// <summary>
/// Пул MIDI-рендереров локального клиента для быстрого запуска инструментов.
/// </summary>
[RegisterComponent, Access(typeof(InstrumentSystem))]
public sealed partial class AquilaMidiRendererPoolComponent : Component
{
    /// <summary>
    /// Свободные MIDI-рендереры, готовые к повторному использованию.
    /// </summary>
    public readonly List<IMidiRenderer> IdleRenderers = new();

    /// <summary>
    /// Был ли уже создан резервный MIDI-рендерер.
    /// </summary>
    public bool Prewarmed;
}

namespace Content.Client.Instruments;

public sealed partial class InstrumentComponent
{
    /// <summary>
    /// Обработчик завершения воспроизведения MIDI на текущем рендерере.
    /// </summary>
    [Access(typeof(InstrumentSystem))]
    public Action? AquilaMidiFinishedHandler;
}

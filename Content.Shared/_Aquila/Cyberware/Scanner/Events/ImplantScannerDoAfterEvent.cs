using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Cyberware.Scanner.Events;

/// <summary>
/// Завершение или отмена сканирования стационарным сканером имплантов.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class ImplantScannerDoAfterEvent : DoAfterEvent
{
    /// <summary>
    /// Глубокий ли это скан.
    /// </summary>
    [DataField]
    public bool Deep;

    /// <summary>
    /// Создаёт событие сканирования с указанной глубиной.
    /// </summary>
    public ImplantScannerDoAfterEvent(bool deep)
    {
        Deep = deep;
    }

    private ImplantScannerDoAfterEvent() { }

    public override DoAfterEvent Clone() => this;
}

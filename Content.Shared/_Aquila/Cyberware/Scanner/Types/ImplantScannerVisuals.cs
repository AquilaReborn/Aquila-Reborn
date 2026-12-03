using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Cyberware.Scanner.Types;

/// <summary>
/// Визуальные состояния капсулы стационарного сканера имплантов.
/// </summary>
[Serializable, NetSerializable]
public enum ImplantScannerVisuals : byte
{
    /// <summary>
    /// Идёт ли сканирование.
    /// </summary>
    Scanning,
}

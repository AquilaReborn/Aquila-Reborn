using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Cyberware.Scanner.Events;

/// <summary>
/// Просьба консоли запустить сканирование пациента в капсуле.
/// </summary>
[Serializable, NetSerializable]
public sealed class ImplantScannerStartMessage : BoundUserInterfaceMessage
{
    /// <summary>
    /// Запускать ли глубокий скан.
    /// </summary>
    public readonly bool Deep;

    /// <summary>
    /// Создаёт сообщение о запуске сканирования с указанной глубиной.
    /// </summary>
    public ImplantScannerStartMessage(bool deep)
    {
        Deep = deep;
    }
}

using Content.Shared._Aquila.Cyberware;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Cyberware.Scanner.Types;

/// <summary>
/// Состояние окна консоли стационарного сканера имплантов.
/// </summary>
[Serializable, NetSerializable]
public sealed class ImplantScannerConsoleUiState : BoundUserInterfaceState
{
    /// <summary>
    /// Идёт ли сейчас сканирование.
    /// </summary>
    public readonly bool Scanning;

    /// <summary>
    /// Глубокий ли текущий скан.
    /// </summary>
    public readonly bool Deep;

    /// <summary>
    /// Имя пациента, которого сканируют или сканировали последним.
    /// </summary>
    public readonly string TargetName;

    /// <summary>
    /// Последний результат сканирования, если он есть.
    /// </summary>
    public readonly CyberwareScannerUiState? Result;

    /// <summary>
    /// Есть ли готовый результат сканирования, который можно показать.
    /// </summary>
    public bool HasResult => Result != null;

    /// <summary>
    /// Создаёт состояние окна консоли сканера имплантов.
    /// </summary>
    public ImplantScannerConsoleUiState(
        bool scanning,
        bool deep,
        string targetName,
        CyberwareScannerUiState? result)
    {
        Scanning = scanning;
        Deep = deep;
        TargetName = targetName;
        Result = result;
    }
}

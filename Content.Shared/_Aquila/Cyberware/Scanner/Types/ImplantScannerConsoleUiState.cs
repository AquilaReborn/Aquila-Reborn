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
    /// Названия опознанных имплантов.
    /// </summary>
    public readonly List<string> Implants;

    /// <summary>
    /// Название уровня кибернагрузки.
    /// </summary>
    public readonly LocId Level;

    /// <summary>
    /// Риск киберпсихоза: нагрузка вместе с напряжением.
    /// </summary>
    public readonly int Risk;

    /// <summary>
    /// Риск, при котором состояние считается критическим.
    /// </summary>
    public readonly int CriticalLevel;

    /// <summary>
    /// Есть ли готовый результат сканирования, который можно показать.
    /// </summary>
    public readonly bool HasResult;

    /// <summary>
    /// Создаёт состояние окна консоли сканера имплантов.
    /// </summary>
    public ImplantScannerConsoleUiState(
        bool scanning,
        bool deep,
        string targetName,
        List<string> implants,
        LocId level,
        int risk,
        int criticalLevel,
        bool hasResult)
    {
        Scanning = scanning;
        Deep = deep;
        TargetName = targetName;
        Implants = implants;
        Level = level;
        Risk = risk;
        CriticalLevel = criticalLevel;
        HasResult = hasResult;
    }
}

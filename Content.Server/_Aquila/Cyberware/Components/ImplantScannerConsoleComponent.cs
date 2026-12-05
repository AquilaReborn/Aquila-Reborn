using Content.Server._Aquila.Cyberware.Systems;
using Content.Shared._Aquila.Cyberware;
using Content.Shared.DoAfter;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Cyberware.Components;

/// <summary>
/// Консоль стационарного сканера имплантов, связанная с капсулой через DeviceLink.
/// </summary>
[RegisterComponent, Access(typeof(ImplantScannerSystem))]
public sealed partial class ImplantScannerConsoleComponent : Component
{
    /// <summary>
    /// Капсула, привязанная к консоли.
    /// </summary>
    public EntityUid? Scanner;

    /// <summary>
    /// Идёт ли сейчас сканирование.
    /// </summary>
    public bool Scanning;

    /// <summary>
    /// Глубокий ли текущий скан.
    /// </summary>
    public bool Deep;

    /// <summary>
    /// Кого сейчас сканируют.
    /// </summary>
    public EntityUid? ScanTarget;

    /// <summary>
    /// Игрок, запустивший текущее сканирование.
    /// </summary>
    [ViewVariables]
    public EntityUid? ScanUser;

    /// <summary>
    /// Когда в следующий раз нанести пациенту урон радиацией.
    /// </summary>
    public TimeSpan NextRadiationAt;

    /// <summary>
    /// Текущий DoAfter сканирования, чтобы прервать его, если пациента извлекли.
    /// </summary>
    public DoAfterId? ScanDoAfter;

    /// <summary>
    /// Тик, на котором снятого с капсулы пациента нужно перенести в контейнер.
    /// </summary>
    public GameTick InsertTick;

    /// <summary>
    /// Капсула, на которую нужно уложить пациента после сканирования.
    /// </summary>
    public EntityUid? SeatCapsule;

    /// <summary>
    /// Пациент, которого нужно уложить обратно на капсулу.
    /// </summary>
    public EntityUid? SeatTarget;

    /// <summary>
    /// Тик, на котором пациента нужно уложить обратно на капсулу.
    /// </summary>
    public GameTick SeatTick;

    /// <summary>
    /// Цель, для которой в окне показан последний результат сканирования.
    /// </summary>
    public EntityUid? ResultTarget;

    /// <summary>
    /// Последний результат сканирования, из которого окно собирает строки на языке игрока.
    /// </summary>
    public CyberwareScannerUiState? Result;
}

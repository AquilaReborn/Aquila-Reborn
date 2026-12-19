// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared.DeviceLinking;
using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>
///     Настенный знак дока: показывает, состыкован ли к доку корабль. Привязывается мультитулом:
///     источник - порт "Статус дока" (DockStatus) стыковочного шлюза, приёмник - порт этого знака.
///     К одному знаку можно привязать несколько шлюзов: он покажет "занят", если состыкован хотя бы один.
/// </summary>
[RegisterComponent, Access(typeof(SharedSotDockSignSystem))]
public sealed partial class SotDockSignComponent : Component
{
    private static readonly ProtoId<SinkPortPrototype> DefaultStatusPort = "SotDockStatus";

    /// <summary>Порт-приёмник сигнала статуса дока.</summary>
    [DataField]
    public ProtoId<SinkPortPrototype> StatusPort = DefaultStatusPort;

    /// <summary>Сейчас показывает "занят" (рабочее состояние, обновляет сервер).</summary>
    [ViewVariables]
    public bool Occupied;
}

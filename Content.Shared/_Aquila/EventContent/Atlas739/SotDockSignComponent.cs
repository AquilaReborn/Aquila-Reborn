// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.DeviceLinking;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Настенный знак дока: показывает, состыкован ли к доку корабль. Привязывается мультитулом:
///     источник - порт «Статус дока» (DockStatus) стыковочного шлюза, приёмник - порт этого знака.
///     К одному знаку можно привязать несколько шлюзов: он покажет «занят», если состыкован хотя бы один.
/// </summary>
[RegisterComponent, Access(typeof(SharedSotDockSignSystem))]
public sealed partial class SotDockSignComponent : Component
{
    /// <summary>Порт-приёмник сигнала статуса дока.</summary>
    [DataField]
    public ProtoId<SinkPortPrototype> StatusPort = "SotDockStatus";

    /// <summary>Сейчас показывает «занят» (рабочее состояние, обновляет сервер).</summary>
    [ViewVariables]
    public bool Occupied;
}

[Serializable, NetSerializable]
public enum SotDockSignVisuals : byte
{
    /// <summary>bool: к привязанному доку состыкован корабль.</summary>
    Occupied
}

[Serializable, NetSerializable]
public enum SotDockSignVisualLayers : byte
{
    Base
}

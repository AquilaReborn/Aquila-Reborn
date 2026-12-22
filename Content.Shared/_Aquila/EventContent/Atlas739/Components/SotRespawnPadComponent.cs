// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>
///     Платформа воскрешения. К ней привязываются игроки (взаимодействие: привязать/отвязать).
///     Когда привязанный игрок умирает, спустя Delay его тело телепортируется на платформу,
///     полностью лечится, а душа (если игрок ещё в роли призрака-посетителя) возвращается в тело.
///     Два типа (PadType): статичная на базе (работает всегда) и судовая на шаттле (работает только во время
///     боя этого шаттла, потом отключается; воскрешение идёт на статичных платформах).
/// </summary>
[RegisterComponent, Access(typeof(SharedSotRespawnSystem))]
public sealed partial class SotRespawnPadComponent : Component
{
    private static readonly EntProtoId DefaultAction = "ActionSotRespawn";

    /// <summary>
    ///     ИЗМЕНИТЬ: тип платформы. Static (по умолчанию) - на базе, работает всегда.
    ///     Ship - на шаттле, работает только пока идёт бой, в котором участвует шаттл (грид), на котором она стоит.
    ///     Шаттл участника боя определяется по ID привязки его песочных часов (ShuttleLink).
    /// </summary>
    [DataField]
    public SotRespawnPadType PadType = SotRespawnPadType.Static;

    /// <summary>Какой фракции принадлежит платформа. null - привязаться может кто угодно.</summary>
    [DataField]
    public SotSide? Side;

    /// <summary>Сколько игроков можно привязать к одной платформе.</summary>
    [DataField]
    public int MaxBound = 1;

    /// <summary>
    ///     Воскрешать ли автоматически через Delay после смерти. false (по умолчанию): игрок, ставший призраком,
    ///     получает действие "Воскреснуть на платформе" (доступно через ActionDelay после смерти).
    /// </summary>
    [DataField]
    public bool AutoRespawn;

    /// <summary>Через сколько после смерти воскрешение сработает само (только при AutoRespawn).</summary>
    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(5);

    /// <summary>Через сколько после смерти призрак сможет воскреснуть действием.</summary>
    [DataField]
    public TimeSpan ActionDelay = TimeSpan.FromSeconds(10);

    /// <summary>Действие, которое получает призрак привязанного игрока.</summary>
    [DataField]
    public EntProtoId ActionPrototype = DefaultAction;

    /// <summary>Звук, который играет на платформе при появлении тела.</summary>
    [DataField]
    public SoundSpecifier ArrivalSound = new SoundPathSpecifier("/Audio/Effects/teleport_arrival.ogg");

    /// <summary>Звук, который играет в точке, откуда исчезло тело.</summary>
    [DataField]
    public SoundSpecifier DepartureSound = new SoundPathSpecifier("/Audio/Effects/teleport_departure.ogg");

    /// <summary>Привязанные игроки (рабочее состояние, заполняет сервер).</summary>
    [ViewVariables]
    public HashSet<EntityUid> Bound = new();

    /// <summary>
    ///     Включена ли платформа сейчас (рабочее состояние, обновляет сервер).
    ///     Статичная всегда включена, судовая - только пока идёт бой её шаттла. null - ещё не проверялась.
    /// </summary>
    [ViewVariables]
    public bool? Active;
}

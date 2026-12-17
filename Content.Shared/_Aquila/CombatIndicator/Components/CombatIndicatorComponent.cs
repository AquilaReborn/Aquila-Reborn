using System.Numerics;
using Content.Shared._Aquila.CombatIndicator.Systems;
using Content.Shared.StatusIcon;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Aquila.CombatIndicator.Components;

/// <summary>
/// Ручной индикатор готовности перейти от слов к бою. Не связан с боевым режимом и ничего не запрещает.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true, fieldDeltas: true)]
[Access(typeof(CombatIndicatorSystem))]
public sealed partial class CombatIndicatorComponent : Component
{
    private static readonly EntProtoId DefaultToggleAction = "ActionCombatIndicatorToggle";
    private static readonly ProtoId<SecurityIconPrototype> DefaultStatusIcon = "CombatIndicatorIcon";

    /// <summary>
    /// Прототип действия переключения индикатора.
    /// </summary>
    [DataField]
    public EntProtoId ToggleAction = DefaultToggleAction;

    /// <summary>
    /// Выданное носителю действие переключения.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? ToggleActionEntity;

    /// <summary>
    /// Включён ли индикатор боя сейчас.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsActive;

    /// <summary>
    /// Звук, который играет при включении индикатора.
    /// </summary>
    [DataField]
    public SoundSpecifier ActivationSound = new SoundPathSpecifier("/Audio/_Goobstation/Effects/Parry/parry.ogg");

    /// <summary>
    /// Прототип постоянной статус-иконки рядом с персонажем.
    /// </summary>
    [DataField]
    public ProtoId<SecurityIconPrototype> StatusIcon = DefaultStatusIcon;

    /// <summary>
    /// Временная иконка над головой, которая показывается при включении.
    /// </summary>
    [DataField]
    public SpriteSpecifier ActivationOverlay = new SpriteSpecifier.Rsi(new ResPath("/Textures/_Aquila/CombatIndicator/combat_indicator.rsi"), "exclamation_mark");

    /// <summary>
    /// Смещение временной иконки над головой.
    /// </summary>
    [DataField]
    public Vector2 ActivationOverlayOffset = new(0f, 1f);

    /// <summary>
    /// Сколько времени держится временная иконка над головой.
    /// </summary>
    [DataField]
    public TimeSpan ActivationOverlayDuration = TimeSpan.FromSeconds(1);
}

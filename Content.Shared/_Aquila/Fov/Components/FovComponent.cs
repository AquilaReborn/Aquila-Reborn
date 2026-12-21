using Content.Shared._Aquila.Fov.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Maths;

namespace Content.Shared._Aquila.Fov.Components;

/// <summary>
/// Ограничивает обзор носителя передним сектором: всё вне него затемняется, а мобы и игроки в слепой зоне скрываются.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(fieldDeltas: true)]
[Access(typeof(SharedFovSystem))]
public sealed partial class FovComponent : Component
{
    /// <summary>
    /// Идентификатор прототипа шейдера затемнения слепой зоны по умолчанию.
    /// </summary>
    public static readonly string DefaultShader = "AquilaFovShade";

    /// <summary>
    /// Состояние отправляется только клиенту игрока, управляющего носителем.
    /// </summary>
    public override bool SendOnlyToOwner => true;

    /// <summary>
    /// Включён ли эффект.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Enabled = true;

    /// <summary>
    /// Полный угол видимого сектора вокруг направления взгляда.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Angle ViewAngle = Angle.FromDegrees(140);

    /// <summary>
    /// Полная ширина мягкой границы угла, центрированная на половине <see cref="ViewAngle"/>.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Angle EdgeFeather = Angle.FromDegrees(12);

    /// <summary>
    /// Радиус ближней зоны видимости вокруг носителя.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float NearRadius = 0.65f;

    /// <summary>
    /// Полная ширина границы ближней зоны видимости.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float NearFeather = 0.25f;

    /// <summary>
    /// Насколько затемняется слепая зона, от 0 до 1. На факт скрытия мобов не влияет.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Darkness = 0.7f;

    /// <summary>
    /// Идентификатор прототипа шейдера затемнения слепой зоны.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string Shader = DefaultShader;
}

using Content.Server._Aquila.PrivateVisibility.Systems;
using Robust.Shared.Network;

namespace Content.Server._Aquila.PrivateVisibility.Components;

/// <summary>
/// Ограничивает видимость и слышимость сущности списком игроков.
/// </summary>
[RegisterComponent, Access(typeof(PrivateVisibilitySystem))]
public sealed partial class PrivateVisibilityComponent : Component
{
    /// <summary>
    /// Игроки, которым разрешено видеть и слышать сущность.
    /// </summary>
    [ViewVariables]
    public HashSet<NetUserId> Viewers = new();

    /// <summary>
    /// Был ли у сущности компонент видимости до ограничения.
    /// </summary>
    [ViewVariables]
    public bool HadVisibility;

    /// <summary>
    /// Исходный слой видимости, который нужно вернуть после снятия
    /// ограничения.
    /// </summary>
    [ViewVariables]
    public ushort PreviousLayer;
}

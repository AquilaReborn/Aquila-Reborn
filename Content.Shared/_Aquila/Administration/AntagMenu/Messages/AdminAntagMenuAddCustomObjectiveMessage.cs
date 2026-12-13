using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Administration.AntagMenu.Messages;

/// <summary>
/// Просьба добавить разуму свою цель с указанным названием и описанием.
/// </summary>
[Serializable, NetSerializable]
public sealed class AdminAntagMenuAddCustomObjectiveMessage(NetEntity mind, string title, string description) : EuiMessageBase
{
    /// <summary>
    /// Разум, которому выдаётся цель.
    /// </summary>
    public readonly NetEntity Mind = mind;

    /// <summary>
    /// Название цели.
    /// </summary>
    public readonly string Title = title;

    /// <summary>
    /// Описание цели.
    /// </summary>
    public readonly string Description = description;
}

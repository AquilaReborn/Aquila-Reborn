using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.Administration.AntagMenu.Messages;

/// <summary>
/// Просьба отметить кастомную цель выполненной или невыполненной.
/// </summary>
[Serializable, NetSerializable]
public sealed class AdminAntagMenuSetObjectiveCompletedMessage(NetEntity mind, NetEntity objective, bool completed) : EuiMessageBase
{
    /// <summary>
    /// Разум, которому принадлежит цель.
    /// </summary>
    public readonly NetEntity Mind = mind;

    /// <summary>
    /// Изменяемая цель.
    /// </summary>
    public readonly NetEntity Objective = objective;

    /// <summary>
    /// Выполнена ли цель.
    /// </summary>
    public readonly bool Completed = completed;
}

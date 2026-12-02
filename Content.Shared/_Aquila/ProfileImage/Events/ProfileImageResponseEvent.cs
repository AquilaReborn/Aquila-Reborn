using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.ProfileImage.Events;

/// <summary>
/// Отправляется сервером одному клиенту с изображением профиля запрошенной сущности.
/// </summary>
[Serializable, NetSerializable]
public sealed class ProfileImageResponseEvent : EntityEventArgs
{
    /// <summary>
    /// Сущность, которой принадлежит изображение профиля.
    /// </summary>
    public readonly NetEntity Target;

    /// <summary>
    /// Закодированные данные PNG изображения профиля или <see langword="null"/>, если его нет.
    /// </summary>
    public readonly byte[]? Png;

    /// <summary>
    /// Создаёт новый ответ с изображением профиля указанной сущности.
    /// </summary>
    /// <param name="target">Сущность, которой принадлежит изображение профиля.</param>
    /// <param name="png">Закодированные данные PNG изображения профиля или <see langword="null"/>, если его нет.</param>
    public ProfileImageResponseEvent(NetEntity target, byte[]? png)
    {
        Target = target;
        Png = png;
    }
}

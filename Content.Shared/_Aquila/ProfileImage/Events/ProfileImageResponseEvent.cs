using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.ProfileImage.Events;

/// <summary>
/// Отправляется сервером одному клиенту с изображениями профиля запрошенной сущности.
/// </summary>
[Serializable, NetSerializable]
public sealed class ProfileImageResponseEvent : EntityEventArgs
{
    /// <summary>
    /// Сущность, которой принадлежат изображения профиля.
    /// </summary>
    public readonly NetEntity Target;

    /// <summary>
    /// Закодированные данные PNG изображения профиля или <see langword="null"/>, если его нет.
    /// </summary>
    public readonly byte[]? Png;

    /// <summary>
    /// Закодированные данные PNG для вкладки OOC заметок или <see langword="null"/>, если изображения нет.
    /// </summary>
    public readonly byte[]? OocPng;

    /// <summary>
    /// Создаёт новый ответ с изображениями профиля указанной сущности.
    /// </summary>
    /// <param name="target">Сущность, которой принадлежат изображения профиля.</param>
    /// <param name="png">
    /// Закодированные данные PNG изображения профиля или <see langword="null"/>, если его нет.
    /// </param>
    /// <param name="oocPng">
    /// Закодированные данные PNG для вкладки OOC заметок или <see langword="null"/>, если его нет.
    /// </param>
    public ProfileImageResponseEvent(NetEntity target, byte[]? png, byte[]? oocPng)
    {
        Target = target;
        Png = png;
        OocPng = oocPng;
    }
}

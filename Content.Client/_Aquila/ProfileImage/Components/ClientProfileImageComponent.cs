using Content.Client.Examine;
using Content.Client._Aquila.ProfileImage.Systems;

namespace Content.Client._Aquila.ProfileImage.Components;

/// <summary>
/// Хранит изображение профиля, которое сервер прислал для сущности, включая отрицательный ответ.
/// </summary>
[RegisterComponent]
[Access(typeof(ProfileImageClientSystem), typeof(ExamineSystem), Other = AccessPermissions.None)]
public sealed partial class ClientProfileImageComponent : Component
{
    /// <summary>
    /// PNG-данные картинки персонажа или <see langword="null"/>, если картинки нет.
    /// </summary>
    public byte[]? Png;
}

using Content.Server._Aquila.ProfileImage.Systems;
using Content.Server.Station.Systems;

namespace Content.Server._Aquila.ProfileImage.Components;

/// <summary>
/// Хранит PNG-изображения, которые показываются другим игрокам при осмотре персонажа.
/// </summary>
[RegisterComponent]
[Access(typeof(StationSpawningSystem), typeof(ProfileImageSystem), Other = AccessPermissions.None)]
public sealed partial class ProfileImageComponent : Component
{
    /// <summary>
    /// Закодированные данные PNG изображения профиля.
    /// </summary>
    public byte[]? Png;

    /// <summary>
    /// Закодированные данные PNG изображения для вкладки OOC заметок.
    /// </summary>
    public byte[]? OocPng;
}

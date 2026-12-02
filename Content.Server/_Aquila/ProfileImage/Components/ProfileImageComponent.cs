using Content.Server._Aquila.ProfileImage.Systems;
using Content.Server.Station.Systems;

namespace Content.Server._Aquila.ProfileImage.Components;

/// <summary>
/// Хранит PNG-изображение, которое показывается другим игрокам при осмотре персонажа.
/// </summary>
[RegisterComponent]
[Access(typeof(StationSpawningSystem), typeof(ProfileImageSystem), Other = AccessPermissions.None)]
public sealed partial class ProfileImageComponent : Component
{
    /// <summary>
    /// Закодированные данные PNG изображения профиля.
    /// </summary>
    public byte[]? Png;
}

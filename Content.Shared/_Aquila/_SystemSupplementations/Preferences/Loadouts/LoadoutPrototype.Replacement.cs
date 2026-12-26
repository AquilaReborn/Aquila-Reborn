namespace Content.Shared.Preferences.Loadouts;

public sealed partial class LoadoutPrototype
{
    /// <summary>
    /// Значение по умолчанию для замены: удаляет старую вещь из слота, а не складывает её в рюкзак или руки.
    /// Не действует, если игрок переопределил поведение в профиле. Вещь с содержимым не удаляется.
    /// </summary>
    [DataField]
    public bool Replace;
}

namespace Content.Shared._Aquila.Lavaland.Bileworm.Types;

/// <summary>
/// Слои спрайта моба bileworm.
/// </summary>
public enum BilewormVisualLayers : byte
{
    /// <summary>
    /// Основной слой тела.
    /// </summary>
    Base,

    /// <summary>
    /// Подсвеченный слой тела.
    /// </summary>
    BaseUnshaded,

    /// <summary>
    /// Основной слой анимации прыжка.
    /// </summary>
    Jump,

    /// <summary>
    /// Подсвеченный слой анимации прыжка.
    /// </summary>
    JumpUnshaded,
}

using System.Numerics;
using Robust.Shared.Utility;

namespace Content.Shared.Weather;

public sealed partial class WeatherPrototype
{
    /// <summary>
    /// Скорость непрерывного смещения первого кадра в мировых единицах в секунду.
    /// Нулевое значение сохраняет покадровую анимацию.
    /// </summary>
    [DataField]
    public Vector2 ScrollSpeed;

    /// <summary>
    /// Дополнительная текстура переднего плана для погоды с заданной скоростью прокрутки.
    /// </summary>
    [DataField]
    public SpriteSpecifier? ForegroundSprite;
}

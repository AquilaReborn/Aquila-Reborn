using System;

namespace Content.Shared._Aquila.Fov.Helpers;

/// <summary>
/// Чистая геометрия слепой зоны FOV: нормализация параметров и проверка полного затемнения.
/// </summary>
public static class FovGeometry
{
    /// <summary>
    /// Нормализует угол в диапазон от 0 до 2π. Нечисловые и бесконечные значения дают 0.
    /// </summary>
    public static float NormalizeAngle(float angle)
    {
        if (!float.IsFinite(angle))
            return 0f;

        var fullTurn = MathF.PI * 2f;
        angle %= fullTurn;

        if (angle < 0f)
            angle += fullTurn;

        return angle >= fullTurn ? 0f : angle;
    }

    /// <summary>
    /// Ограничивает полный угол видимого сектора диапазоном от 0 до 2π. Нечисловые и бесконечные значения дают 0.
    /// </summary>
    public static float NormalizeViewAngle(float viewAngle)
    {
        if (!float.IsFinite(viewAngle))
            return 0f;

        return Math.Clamp(viewAngle, 0f, MathF.PI * 2f);
    }

    /// <summary>
    /// Приводит ширину мягкой границы к неотрицательному конечному значению. Нечисловые и бесконечные значения дают 0.
    /// </summary>
    public static float NormalizeFeather(float feather)
    {
        if (!float.IsFinite(feather))
            return 0f;

        return MathF.Max(0f, feather);
    }

    /// <summary>
    /// Приводит радиус к неотрицательному конечному значению. Нечисловые и бесконечные значения дают 0.
    /// </summary>
    public static float NormalizeRadius(float radius)
    {
        if (!float.IsFinite(radius))
            return 0f;

        return MathF.Max(0f, radius);
    }

    /// <summary>
    /// Ограничивает затемнение диапазоном от 0 до 1. Нечисловые и бесконечные значения дают 0.
    /// </summary>
    public static float NormalizeDarkness(float darkness)
    {
        if (!float.IsFinite(darkness))
            return 0f;

        return Math.Clamp(darkness, 0f, 1f);
    }

    /// <summary>
    /// Проверяет, что цель находится в полностью затемнённой части слепой зоны: за угловым порогом
    /// и за пределами ближней зоны видимости. Для конечного угла обзора от 2π и больше всегда возвращает false;
    /// нечисловой или бесконечный угол обзора нормализуется в 0, как и в шейдере.
    /// </summary>
    public static bool IsFullyObscured(float distance, float angularDistance, float viewAngle, float edgeFeather, float nearRadius, float nearFeather)
    {
        if (!float.IsFinite(distance))
            return false;

        if (distance <= 0f)
            return false;

        if (!float.IsFinite(angularDistance))
            return false;

        var view = NormalizeViewAngle(viewAngle);

        if (view >= MathF.PI * 2f)
            return false;

        var feather = NormalizeFeather(edgeFeather);
        var innerRadius = NormalizeRadius(nearRadius);
        var innerFeather = NormalizeFeather(nearFeather);
        var angle = FoldAngularDistance(angularDistance);
        var angleThreshold = (view + feather) * 0.5f;

        if (angle < angleThreshold)
            return false;

        var distanceThreshold = innerRadius + innerFeather * 0.5f;
        return distance >= distanceThreshold;
    }

    private static float FoldAngularDistance(float angularDistance)
    {
        var fullTurn = MathF.PI * 2f;
        var angle = MathF.Abs(angularDistance) % fullTurn;
        return angle > MathF.PI ? fullTurn - angle : angle;
    }
}

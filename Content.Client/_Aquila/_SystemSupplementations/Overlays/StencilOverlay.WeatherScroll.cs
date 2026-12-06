using System.Numerics;
using Content.Shared.Weather;
using Robust.Client.Graphics;

namespace Content.Client.Overlays;

public sealed partial class StencilOverlay
{
    private void DrawWeatherParallax(
        DrawingHandleWorld worldHandle,
        WeatherPrototype weather,
        Box2 worldAabb,
        Vector2 position,
        float alpha)
    {
        var time = _timing.RealTime;
        var color = (weather.Color ?? Color.White).WithAlpha(alpha);
        var speed = weather.ScrollSpeed;

        if (speed == Vector2.Zero)
        {
            var frame = _sprite.GetFrame(weather.Sprite, time);
            _parallax.DrawParallax(worldHandle, worldAabb, frame, time, position, Vector2.Zero, modulate: color);
            return;
        }

        var sprite = _sprite.GetFrame(weather.Sprite, TimeSpan.Zero);
        DrawScrollingWeatherLayer(worldHandle, worldAabb, sprite, time, speed, color);

        if (weather.ForegroundSprite is { } foreground)
        {
            var foregroundTexture = _sprite.GetFrame(foreground, TimeSpan.Zero);
            DrawScrollingWeatherLayer(worldHandle, worldAabb, foregroundTexture, time,
                speed * 1.8f, Color.White.WithAlpha(alpha));
        }
    }

    private void DrawScrollingWeatherLayer(
        DrawingHandleWorld worldHandle,
        Box2 worldAabb,
        Texture sprite,
        TimeSpan time,
        Vector2 speed,
        Color color)
    {
        var size = sprite.Size / (float) EyeManager.PixelsPerMeter;
        var seconds = time.TotalSeconds;
        var position = new Vector2(
            (float) ((seconds * speed.X) % size.X),
            (float) ((seconds * speed.Y) % size.Y));

        _parallax.DrawParallax(worldHandle, worldAabb, sprite, time, position, Vector2.Zero,
            slowness: 1f, modulate: color);
    }
}

using System.Numerics;
using Content.Shared._Aquila.CCVars;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;

namespace Content.Client.Shuttles.UI;

public sealed partial class ShuttleMapControl
{
    [Dependency] private readonly IConfigurationManager _config = default!;

    /// <summary>
    /// Включает линию предпросмотра прыжка без разрешения самого прыжка.
    /// </summary>
    public bool FtlPreview;

    /// <summary>
    /// Длительность волны сканирования. Берётся из CVar aquila.shuttle_scan_wave_duration_seconds, но не меньше 0.1 секунды.
    /// </summary>
    public TimeSpan ScanWaveDuration => TimeSpan.FromSeconds(Math.Max(0.1f, _config.GetCVar(AquilaCVars.ShuttleScanWaveDurationSeconds)));

    private TimeSpan _scanStart;
    private bool _scanActive;

    /// <summary>
    /// Запускает визуальную волну сканирования от шаттла.
    /// </summary>
    public void StartScan()
    {
        _scanStart = _timing.CurTime;
        _scanActive = true;
    }

    /// <summary>
    /// Останавливает волну сканирования.
    /// </summary>
    public void StopScan()
    {
        _scanActive = false;
    }

    private void DrawMapGrid(DrawingHandleScreen handle, Matrix3x2 matty, Box2 viewBox)
    {
        var step = WorldRange > 512f ? 128f : WorldRange > 256f ? 64f : WorldRange > 128f ? 32f : 16f;
        var minX = MathF.Floor(viewBox.Left / step) * step;
        var maxX = MathF.Ceiling(viewBox.Right / step) * step;
        var minY = MathF.Floor(viewBox.Bottom / step) * step;
        var maxY = MathF.Ceiling(viewBox.Top / step) * step;
        var color = GetDisplayGridColor(Color.White.WithAlpha(0.055f));

        for (var x = minX; x <= maxX; x += step)
        {
            var a = Vector2.Transform(new Vector2(x, minY), matty);
            var b = Vector2.Transform(new Vector2(x, maxY), matty);
            a = a with { Y = -a.Y };
            b = b with { Y = -b.Y };
            handle.DrawLine(ScalePosition(a), ScalePosition(b), color);
        }

        for (var y = minY; y <= maxY; y += step)
        {
            var a = Vector2.Transform(new Vector2(minX, y), matty);
            var b = Vector2.Transform(new Vector2(maxX, y), matty);
            a = a with { Y = -a.Y };
            b = b with { Y = -b.Y };
            handle.DrawLine(ScalePosition(a), ScalePosition(b), color);
        }
    }

    private bool TryGetShuttleUiPosition(Matrix3x2 matty, out Vector2 uiPosition)
    {
        uiPosition = default;

        if (_shuttleEntity is not { } shuttle ||
            !EntManager.TryGetComponent(shuttle, out TransformComponent? xform) ||
            !_physicsQuery.TryGetComponent(shuttle, out var body))
        {
            return false;
        }

        var (gridPos, gridRot) = _xformSystem.GetWorldPositionRotation(xform);
        gridPos = Maps.GetGridPosition((shuttle, body), gridPos, gridRot);
        var relativePos = Vector2.Transform(gridPos, matty);
        relativePos = relativePos with { Y = -relativePos.Y };
        uiPosition = ScalePosition(relativePos);
        return true;
    }

    private void DrawScanWave(DrawingHandleScreen handle, Matrix3x2 matty)
    {
        if (!_scanActive || !TryGetShuttleUiPosition(matty, out var shuttleUiPosition))
            return;

        var duration = ScanWaveDuration;
        var elapsed = _timing.CurTime - _scanStart;
        if (elapsed >= duration)
        {
            _scanActive = false;
            return;
        }

        var totalSeconds = duration.TotalSeconds;
        var progress = totalSeconds > 0.0 ? (float) (elapsed.TotalSeconds / totalSeconds) : 1f;
        var radius = progress * WorldRange * MinimapScale * 1.6f;
        var color = Color.LimeGreen.WithAlpha(0.4f * (1f - progress));

        handle.DrawCircle(shuttleUiPosition, radius, color, false);
    }

    private bool RotateFtlOnShiftWheel(GUIMouseWheelEventArgs args)
    {
        if (!FtlMode || !_inputs.IsKeyDown(Keyboard.Key.Shift))
            return false;

        _ftlAngle -= Angle.FromDegrees(15f) * args.Delta.Y;
        _ftlAngle = _ftlAngle.Reduced();
        return true;
    }
}

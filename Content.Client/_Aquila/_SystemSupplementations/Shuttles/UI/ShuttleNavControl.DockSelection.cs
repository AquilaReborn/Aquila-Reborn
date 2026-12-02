using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client.Shuttles.UI;

public sealed partial class ShuttleNavControl
{
    /// <summary>
    /// Вызывается при клике по стыковочному порту на радаре. Передаёт порт и признак того, что порт свой.
    /// </summary>
    public event Action<NetEntity, bool>? DockClicked;

    private const float DockClickRadius = 10f;
    private const float DockSelectionHalfSize = 9f;
    private const float DockSelectionCornerLength = 4f;

    private readonly List<(NetEntity Dock, Vector2 Screen, bool IsOwn)> _dockHitBoxes = new();

    private Vector2 _lastMousePixelPosition;

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        _lastMousePixelPosition = args.RelativePixelPosition;
        base.MouseMove(args);
    }

    private void ResetDockHitBoxes()
    {
        _dockHitBoxes.Clear();
    }

    private void DrawDockSelection(DrawingHandleScreen handle, EntityUid grid, Matrix3x2 gridToView, bool isOwn)
    {
        if (!ShowDocks)
            return;

        if (!_docks.TryGetValue(EntManager.GetNetEntity(grid), out var docks))
            return;

        foreach (var state in docks)
        {
            var screen = Vector2.Transform(state.Coordinates.Position, gridToView);
            _dockHitBoxes.Add((state.Entity, screen, isOwn));

            if (state.Entity == HighlightedOwnDock || state.Entity == HighlightedTargetDock)
            {
                DrawDockCorners(handle, screen, Color.White);
            }
            else if (_isMouseInside &&
                     (screen - _lastMousePixelPosition).LengthSquared() < DockClickRadius * DockClickRadius)
            {
                DrawDockCorners(handle, screen, new Color(1f, 1f, 1f, 0.45f));
            }
        }
    }

    private void DrawDockCorners(DrawingHandleScreen handle, Vector2 screen, Color color)
    {
        var min = screen - new Vector2(DockSelectionHalfSize, DockSelectionHalfSize);
        var max = screen + new Vector2(DockSelectionHalfSize, DockSelectionHalfSize);
        var corner = DockSelectionCornerLength;

        handle.DrawLine(min, min + new Vector2(corner, 0f), color);
        handle.DrawLine(min, min + new Vector2(0f, corner), color);
        handle.DrawLine(new Vector2(max.X, min.Y), new Vector2(max.X - corner, min.Y), color);
        handle.DrawLine(new Vector2(max.X, min.Y), new Vector2(max.X, min.Y + corner), color);
        handle.DrawLine(new Vector2(min.X, max.Y), new Vector2(min.X + corner, max.Y), color);
        handle.DrawLine(new Vector2(min.X, max.Y), new Vector2(min.X, max.Y - corner), color);
        handle.DrawLine(max, new Vector2(max.X - corner, max.Y), color);
        handle.DrawLine(max, new Vector2(max.X, max.Y - corner), color);
    }

    private bool IsOverDock(Vector2 position)
    {
        foreach (var (_, screen, _) in _dockHitBoxes)
        {
            if ((screen - position).LengthSquared() < DockClickRadius * DockClickRadius)
                return true;
        }

        return false;
    }

    private bool TrySelectDock(Vector2 position)
    {
        if (!IsOverDock(position))
            return false;

        foreach (var (dock, screen, isOwn) in _dockHitBoxes)
        {
            if ((screen - position).LengthSquared() >= DockClickRadius * DockClickRadius)
                continue;

            DockClicked?.Invoke(dock, isOwn);
            return true;
        }

        return false;
    }
}

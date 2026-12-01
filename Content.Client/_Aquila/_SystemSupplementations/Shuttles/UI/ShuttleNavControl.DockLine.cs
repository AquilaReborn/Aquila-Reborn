using System.Numerics;
using Robust.Client.Graphics;
using Robust.Shared.Map;

namespace Content.Client.Shuttles.UI;

public sealed partial class ShuttleNavControl
{
    /// <summary>
    /// Выбранный свой стыковочный порт для линии на радаре.
    /// </summary>
    public NetEntity? HighlightedOwnDock;

    /// <summary>
    /// Выбранный чужой стыковочный порт для линии на радаре.
    /// </summary>
    public NetEntity? HighlightedTargetDock;

    private void DrawDockLine(DrawingHandleScreen handle, Matrix3x2 worldToView)
    {
        if (HighlightedOwnDock is not { } own || HighlightedTargetDock is not { } target)
            return;

        if (!TryGetDockMapPosition(own, out var ownPosition) ||
            !TryGetDockMapPosition(target, out var targetPosition) ||
            ownPosition.MapId != targetPosition.MapId)
        {
            return;
        }

        handle.DrawLine(
            Vector2.Transform(ownPosition.Position, worldToView),
            Vector2.Transform(targetPosition.Position, worldToView),
            Color.LimeGreen.WithAlpha(0.9f));
    }

    private bool TryGetDockMapPosition(NetEntity dock, out MapCoordinates position)
    {
        foreach (var docks in _docks.Values)
        {
            foreach (var state in docks)
            {
                if (state.Entity != dock ||
                    !EntManager.TryGetEntity(state.Coordinates.NetEntity, out _))
                {
                    continue;
                }

                position = _transform.ToMapCoordinates(EntManager.GetCoordinates(state.Coordinates));
                return true;
            }
        }

        position = default;
        return false;
    }
}

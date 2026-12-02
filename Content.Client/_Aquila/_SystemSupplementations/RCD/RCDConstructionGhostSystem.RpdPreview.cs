using Content.Shared.RCD;
using Content.Shared.RCD.Components;
using Content.Shared.RCD.Systems;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Shared.Map;

namespace Content.Client.RCD;

public sealed partial class RCDConstructionGhostSystem
{
    [Dependency] private readonly IEyeManager _eyeManager = default!;
    [Dependency] private readonly IInputManager _inputManager = default!;
    [Dependency] private readonly SharedMapSystem _mapSystem = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly RCDSystem _rcdSystem = default!;

    private string? GetGhostPrototype(RCDComponent rcd, RCDPrototype prototype)
    {
        if (!rcd.IsRpd || prototype.Mode != RcdMode.ConstructObject || prototype.Prototype == null)
            return prototype.Prototype;

        var mouseCoords = _eyeManager.PixelToMap(_inputManager.MouseScreenPosition);
        if (mouseCoords.MapId == MapId.Nullspace)
            return prototype.Prototype;

        if (!_mapSystem.TryFindGridAt(mouseCoords, out var gridUid, out var mapGrid))
            return prototype.Prototype;

        var position = _mapSystem.TileIndicesFor(gridUid, mapGrid, mouseCoords);
        var location = _transform.ToCoordinates(gridUid, mouseCoords);
        return _rcdSystem.GetRpdConstructionPrototype(rcd, prototype, gridUid, mapGrid, position, location, _eyeManager.CurrentEye.Rotation);
    }
}

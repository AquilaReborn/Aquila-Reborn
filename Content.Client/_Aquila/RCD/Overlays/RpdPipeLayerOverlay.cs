using System.Numerics;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.RCD;
using Content.Shared.RCD.Components;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Aquila.RCD.Overlays;

/// <summary>
/// Рисует подсказку из трёх точек, показывающих, в какой слой РПД поставит атмосферную трубу.
/// </summary>
public sealed class RpdPipeLayerOverlay : Overlay
{
    [Dependency] private readonly IEntityManager _entityManager = default!;
    [Dependency] private readonly IPrototypeManager _protoManager = default!;
    [Dependency] private readonly IPlayerManager _playerManager = default!;
    [Dependency] private readonly IInputManager _inputManager = default!;
    [Dependency] private readonly IEyeManager _eyeManager = default!;

    private readonly SharedMapSystem _mapSystem;
    private readonly SharedTransformSystem _transform;
    private readonly SharedHandsSystem _hands;
    private readonly SharedAtmosPipeLayersSystem _pipeLayers;

    private static readonly Color GuideColor = new(0f, 0f, 0.5785f);
    private const float GuideRadius = 0.1f;
    private const float GuideOffset = 0.21875f;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    /// <summary>
    /// Создаёт оверлей и получает нужные системы.
    /// </summary>
    public RpdPipeLayerOverlay()
    {
        IoCManager.InjectDependencies(this);
        _mapSystem = _entityManager.System<SharedMapSystem>();
        _transform = _entityManager.System<SharedTransformSystem>();
        _hands = _entityManager.System<SharedHandsSystem>();
        _pipeLayers = _entityManager.System<SharedAtmosPipeLayersSystem>();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (_playerManager.LocalEntity is not { } player)
            return;

        if (!_hands.TryGetActiveItem(player, out var held))
            return;

        if (!_entityManager.TryGetComponent<RCDComponent>(held, out var rcd) || !rcd.IsRpd)
            return;

        var prototype = _protoManager.Index(rcd.ProtoId);
        if (prototype.Mode != RcdMode.ConstructObject)
            return;

        var protoId = rcd.UseMirrorPrototype && !string.IsNullOrEmpty(prototype.MirrorPrototype)
            ? prototype.MirrorPrototype
            : prototype.Prototype;

        if (protoId == null || !_protoManager.TryIndex<EntityPrototype>(protoId, out var pipeProto))
            return;

        if (!pipeProto.TryComp<AtmosPipeLayersComponent>(out var layers, _entityManager.ComponentFactory))
            return;

        if (!_pipeLayers.TryGetAlternativePrototype(layers, AtmosPipeLayer.Secondary, out _)
            && !_pipeLayers.TryGetAlternativePrototype(layers, AtmosPipeLayer.Tertiary, out _))
            return;

        var mouseCoords = _eyeManager.PixelToMap(_inputManager.MouseScreenPosition);
        if (mouseCoords.MapId != args.MapId || mouseCoords.MapId == MapId.Nullspace)
            return;

        if (!_mapSystem.TryFindGridAt(mouseCoords, out var gridUid, out var mapGrid))
            return;

        var tile = _mapSystem.GetTileRef(gridUid, mapGrid, mouseCoords);
        var worldPosition = _mapSystem.GridTileToWorldPos(gridUid, mapGrid, tile.GridIndices);
        var gridRotation = _transform.GetWorldRotation(gridUid);
        var direction = (_eyeManager.CurrentEye.Rotation + gridRotation + Math.PI / 2).GetCardinalDir();
        var multi = direction == Direction.North || direction == Direction.South ? -1f : 1f;

        var handle = args.WorldHandle;
        handle.DrawCircle(worldPosition, GuideRadius, GuideColor);
        handle.DrawCircle(worldPosition + gridRotation.RotateVec(new Vector2(multi * GuideOffset, GuideOffset)), GuideRadius, GuideColor);
        handle.DrawCircle(worldPosition - gridRotation.RotateVec(new Vector2(multi * GuideOffset, GuideOffset)), GuideRadius, GuideColor);
    }
}

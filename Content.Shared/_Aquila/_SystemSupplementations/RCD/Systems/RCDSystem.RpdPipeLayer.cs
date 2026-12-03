using Content.Shared._Aquila.RCD.Helpers;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.RCD.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared.RCD.Systems;

public sealed partial class RCDSystem
{
    [Dependency] private readonly IComponentFactory _componentFactory = default!;
    [Dependency] private readonly SharedAtmosPipeLayersSystem _atmosPipeLayers = default!;

    /// <summary>
    /// Возвращает поворот камеры игрока в системе координат грида, на котором он стоит.
    /// </summary>
    public Angle GetRpdEyeRotation(EntityUid user)
    {
        if (Transform(user).GridUid is not { } grid)
            return Angle.Zero;

        return -_transform.GetWorldRotation(grid);
    }

    /// <summary>
    /// Возвращает прототип, который будет поставлен на указанный тайл, с учётом выбранного слоя атмосферных труб.
    /// </summary>
    public string? GetRpdConstructionPrototype(RCDComponent component, RCDPrototype prototype, EntityUid gridUid, MapGridComponent mapGrid, Vector2i position, EntityCoordinates location, Angle eyeRotation)
    {
        var proto = (component.UseMirrorPrototype && !string.IsNullOrEmpty(prototype.MirrorPrototype))
            ? prototype.MirrorPrototype
            : prototype.Prototype;

        if (!component.IsRpd || proto == null)
            return proto;

        if (!_protoManager.TryIndex<EntityPrototype>(proto, out var entityProto))
            return proto;

        if (!entityProto.TryComp<AtmosPipeLayersComponent>(out var pipeLayers, _componentFactory))
            return proto;

        location = _transform.WithEntityId(location, gridUid);
        var tileCenter = _mapSystem.GridTileToLocal(gridUid, mapGrid, position);
        var layer = RpdPipeLayerHelpers.GetPipeLayer(location, tileCenter, eyeRotation, _transform.GetWorldRotation(gridUid));

        if (!_atmosPipeLayers.TryGetAlternativePrototype(pipeLayers, layer, out var alternative))
            return proto;

        return alternative.Id;
    }

    private string? GetBuildPrototype(RCDComponent component, RCDPrototype prototype, EntityUid gridUid, MapGridComponent mapGrid, Vector2i position, EntityCoordinates? location, Angle eyeRotation)
    {
        if (!component.IsRpd || prototype.Mode != RcdMode.ConstructObject || prototype.Prototype == null || location == null)
            return prototype.Prototype;

        return GetRpdConstructionPrototype(component, prototype, gridUid, mapGrid, position, location.Value, eyeRotation);
    }
}

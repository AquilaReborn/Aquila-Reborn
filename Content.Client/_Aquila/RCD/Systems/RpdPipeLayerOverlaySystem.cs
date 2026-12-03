using Content.Client._Aquila.RCD.Overlays;
using Robust.Client.Graphics;

namespace Content.Client._Aquila.RCD.Systems;

/// <summary>
/// Подключает оверлей подсказки слоёв атмосферных труб для РПД.
/// </summary>
public sealed class RpdPipeLayerOverlaySystem : EntitySystem
{
    [Dependency] private readonly IOverlayManager _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay.AddOverlay(new RpdPipeLayerOverlay());
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlay.RemoveOverlay<RpdPipeLayerOverlay>();
    }
}

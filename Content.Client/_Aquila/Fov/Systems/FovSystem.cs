using Content.Client._Aquila.Fov.Overlays;
using Content.Shared._Aquila.Fov.Systems;
using Robust.Client.Graphics;

namespace Content.Client._Aquila.Fov.Systems;

/// <summary>
/// Клиентская часть FOV: держит оверлей затемнения и скрытия мобов.
/// </summary>
public sealed class FovSystem : SharedFovSystem
{
    [Dependency] private readonly IOverlayManager _overlayManager = default!;

    private FovOverlay? _overlay;

    /// <summary>
    /// Создаёт и регистрирует оверлей FOV.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();
        _overlay = new FovOverlay(this);
        _overlayManager.AddOverlay(_overlay);
    }

    /// <summary>
    /// Убирает и освобождает оверлей FOV.
    /// </summary>
    public override void Shutdown()
    {
        base.Shutdown();

        if (_overlay == null)
            return;

        _overlayManager.RemoveOverlay(_overlay);
        _overlay.Dispose();
        _overlay = null;
    }
}

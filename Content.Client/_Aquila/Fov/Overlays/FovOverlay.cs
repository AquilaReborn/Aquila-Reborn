using System.Numerics;
using Content.Client._Aquila.Fov.Systems;
using Content.Shared._Aquila.Fov.Components;
using Content.Shared._Aquila.Fov.Helpers;
using Content.Shared.Mobs.Components;
using Content.Shared.Storage.Components;
using Robust.Client.ComponentTrees;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Prototypes;

namespace Content.Client._Aquila.Fov.Overlays;

/// <summary>
/// Затемняет слепую зону FOV и скрывает мобов с предметами в ней на время отрисовки кадра.
/// </summary>
public sealed class FovOverlay : Overlay
{
    [Dependency] private readonly IEntityManager _entityManager = default!;
    [Dependency] private readonly IPlayerManager _playerManager = default!;
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;

    private readonly FovSystem _fovSystem;
    private readonly SharedTransformSystem _transformSystem;
    private readonly SpriteSystem _spriteSystem;
    private readonly SpriteTreeSystem _spriteTreeSystem;
    private readonly SharedContainerSystem _containerSystem;
    private readonly EntityQuery<MobStateComponent> _mobQuery;
    private readonly EntityQuery<SpriteComponent> _spriteQuery;
    private readonly EntityQuery<TransformComponent> _xformQuery;
    private readonly List<EntityUid> _hidden = new();
    private readonly HashSet<EntityUid> _hiddenSet = new();
    private readonly List<EntityUid> _children = new();

    private ShaderInstance? _shader;
    private string? _shaderId;

    /// <summary>
    /// Создаёт оверлей и получает нужные системы.
    /// </summary>
    public FovOverlay(FovSystem fovSystem)
    {
        IoCManager.InjectDependencies(this);
        _fovSystem = fovSystem;
        _transformSystem = _entityManager.System<SharedTransformSystem>();
        _spriteSystem = _entityManager.System<SpriteSystem>();
        _spriteTreeSystem = _entityManager.System<SpriteTreeSystem>();
        _containerSystem = _entityManager.System<SharedContainerSystem>();
        _mobQuery = _entityManager.GetEntityQuery<MobStateComponent>();
        _spriteQuery = _entityManager.GetEntityQuery<SpriteComponent>();
        _xformQuery = _entityManager.GetEntityQuery<TransformComponent>();
        ZIndex = 100;
    }

    /// <summary>
    /// Оверлей скрывает мобов до отрисовки сущностей и затемняет слепую зону после неё.
    /// </summary>
    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowEntities | OverlaySpace.WorldSpace;

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        var player = _playerManager.LocalEntity;

        if (player == null)
        {
            RestoreHidden();
            return false;
        }

        if (!_entityManager.TryGetComponent(player.Value, out FovComponent? fov))
        {
            RestoreHidden();
            return false;
        }

        if (!fov.Enabled)
        {
            RestoreHidden();
            return false;
        }

        if (!_entityManager.TryGetComponent(player.Value, out EyeComponent? eye) || args.Viewport.Eye != eye.Eye)
        {
            RestoreHidden();
            return false;
        }

        if (!_xformQuery.HasComponent(player.Value))
        {
            RestoreHidden();
            return false;
        }

        if (_containerSystem.IsEntityOrParentInContainer(player.Value))
        {
            if (!_entityManager.HasComponent<InsideEntityStorageComponent>(player.Value))
            {
                RestoreHidden();
                return false;
            }
        }

        return true;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (args.Space == OverlaySpace.WorldSpaceBelowEntities)
        {
            HideMobs(args);
            return;
        }

        if (args.Space != OverlaySpace.WorldSpace)
            return;

        try
        {
            RestoreHidden();
            DrawShade(args);
        }
        finally
        {
            RestoreHidden();
        }
    }

    protected override void DisposeBehavior()
    {
        RestoreHidden();
        _shader?.Dispose();
        _shader = null;
        _shaderId = null;
        base.DisposeBehavior();
    }

    private bool EnsureShader(FovComponent fov, out ShaderInstance? shader)
    {
        shader = null;

        if (_shader != null && _shaderId == fov.Shader)
        {
            shader = _shader;
            return true;
        }

        if (string.IsNullOrEmpty(fov.Shader))
            return false;

        if (!_prototypeManager.TryIndex<ShaderPrototype>(fov.Shader, out ShaderPrototype? prototype))
            return false;

        _shader?.Dispose();
        _shader = prototype.InstanceUnique();
        _shaderId = fov.Shader;
        shader = _shader;
        return true;
    }

    private void HideMobs(in OverlayDrawArgs args)
    {
        RestoreHidden();

        var player = _playerManager.LocalEntity;
        if (player == null)
            return;

        if (!_entityManager.TryGetComponent(player.Value, out FovComponent? fov) || !fov.Enabled)
            return;

        var state = new HideState
        {
            Overlay = this,
            Viewer = new Entity<FovComponent?>(player.Value, fov),
            LocalPlayer = player.Value,
            MapId = args.MapId,
            ViewerInStorage = _entityManager.HasComponent<InsideEntityStorageComponent>(player.Value),
        };

        _spriteTreeSystem.QueryAabb(ref state, HideCallback, args.MapId, args.WorldBounds, true);
    }

    private void TryHideMob(ref HideState state, in ComponentTreeEntry<SpriteComponent> entry)
    {
        var uid = entry.Uid;

        if (uid == state.LocalPlayer)
            return;

        if (entry.Transform.MapID != state.MapId)
            return;

        if (!TryFindMobAncestor(uid, out var mob))
            return;

        if (mob == state.LocalPlayer)
            return;

        if (_hiddenSet.Contains(mob))
            return;

        if (!_xformQuery.TryGetComponent(mob, out TransformComponent? mobXform))
            return;

        if (mobXform.MapID != state.MapId)
            return;

        if (!state.ViewerInStorage)
        {
            if (!_fovSystem.IsInBlindZone(state.Viewer, mob))
                return;
        }

        HideTree(mob, state.LocalPlayer, state.MapId);
    }

    private bool TryFindMobAncestor(EntityUid uid, out EntityUid mob)
    {
        var current = uid;

        while (current.IsValid())
        {
            if (_mobQuery.HasComponent(current))
            {
                mob = current;
                return true;
            }

            if (!_xformQuery.TryGetComponent(current, out TransformComponent? xform))
                break;

            var parent = xform.ParentUid;
            if (!parent.IsValid() || parent == current)
                break;

            current = parent;
        }

        mob = default;
        return false;
    }

    private void HideTree(EntityUid root, EntityUid localPlayer, MapId mapId)
    {
        _children.Clear();
        _children.Add(root);

        while (_children.Count > 0)
        {
            var last = _children.Count - 1;
            var uid = _children[last];
            _children.RemoveAt(last);

            if (uid == localPlayer)
                continue;

            if (!_xformQuery.TryGetComponent(uid, out TransformComponent? xform))
                continue;

            if (xform.MapID != mapId)
                continue;

            TryHideSprite(uid);

            using var enumerator = xform.ChildEnumerator;
            while (enumerator.MoveNext(out var child))
            {
                _children.Add(child);
            }
        }
    }

    private void TryHideSprite(EntityUid uid)
    {
        if (_hiddenSet.Contains(uid))
            return;

        if (!_spriteQuery.TryGetComponent(uid, out SpriteComponent? sprite))
            return;

        if (!sprite.Visible)
            return;

        _spriteSystem.SetVisible((uid, sprite), false);
        _hiddenSet.Add(uid);
        _hidden.Add(uid);
    }

    private void RestoreHidden()
    {
        for (var i = _hidden.Count - 1; i >= 0; i--)
        {
            var uid = _hidden[i];

            if (!_spriteQuery.TryGetComponent(uid, out SpriteComponent? sprite))
                continue;

            _spriteSystem.SetVisible((uid, sprite), true);
        }

        _hidden.Clear();
        _hiddenSet.Clear();
    }

    private void DrawShade(in OverlayDrawArgs args)
    {
        var player = _playerManager.LocalEntity;
        if (player == null)
            return;

        if (!_entityManager.TryGetComponent(player.Value, out FovComponent? fov) || !fov.Enabled)
            return;

        if (!_xformQuery.TryGetComponent(player.Value, out TransformComponent? xform))
            return;

        if (_entityManager.HasComponent<InsideEntityStorageComponent>(player.Value))
        {
            var storageDarkness = FovGeometry.NormalizeDarkness(fov.Darkness);
            if (storageDarkness <= 0f)
                return;

            args.WorldHandle.DrawRect(args.WorldBounds, Color.Black.WithAlpha(storageDarkness));
            return;
        }

        if (!EnsureShader(fov, out ShaderInstance? shader) || shader == null)
            return;

        var viewport = args.Viewport;
        var size = viewport.Size;
        if (size.X <= 0 || size.Y <= 0)
            return;

        var width = (float) size.X;
        var height = (float) size.Y;
        var aspect = width / height;

        var worldPosition = _transformSystem.GetWorldPosition(xform);
        var worldRotation = _transformSystem.GetWorldRotation(xform);
        var forward = worldRotation.ToWorldVec();
        var perpendicular = new Vector2(-forward.Y, forward.X);

        var originLocal = viewport.WorldToLocal(worldPosition);
        var aheadLocal = viewport.WorldToLocal(worldPosition + forward);
        var sideLocal = viewport.WorldToLocal(worldPosition + perpendicular);

        var originUv = new Vector2(originLocal.X / width, 1f - originLocal.Y / height);
        var facing = new Vector2((aheadLocal.X - originLocal.X) / width * aspect, -(aheadLocal.Y - originLocal.Y) / height);
        if (facing.LengthSquared() < 0.000001f)
            return;

        facing = Vector2.Normalize(facing);

        var unitUv = new Vector2((sideLocal.X - originLocal.X) / width * aspect, -(sideLocal.Y - originLocal.Y) / height);
        var unit = unitUv.Length();
        if (!float.IsFinite(unit) || unit <= 0.000001f)
            return;

        var viewAngle = FovGeometry.NormalizeViewAngle((float) fov.ViewAngle.Theta);
        var edgeFeather = FovGeometry.NormalizeFeather((float) fov.EdgeFeather.Theta);
        var nearRadius = FovGeometry.NormalizeRadius(fov.NearRadius) * unit;
        var nearFeather = FovGeometry.NormalizeFeather(fov.NearFeather) * unit;
        var darkness = FovGeometry.NormalizeDarkness(fov.Darkness);
        if (darkness <= 0f)
            return;

        shader.SetParameter("origin", originUv);
        shader.SetParameter("facing", facing);
        shader.SetParameter("aspect", aspect);
        shader.SetParameter("halfAngle", viewAngle * 0.5f);
        shader.SetParameter("edgeFeather", edgeFeather);
        shader.SetParameter("nearRadius", nearRadius);
        shader.SetParameter("nearFeather", nearFeather);
        shader.SetParameter("darkness", darkness);

        var handle = args.WorldHandle;
        handle.UseShader(shader);
        handle.DrawRect(args.WorldBounds, Color.White);
        handle.UseShader(null);
    }

    private static bool HideCallback(ref HideState state, in ComponentTreeEntry<SpriteComponent> entry)
    {
        state.Overlay.TryHideMob(ref state, entry);
        return true;
    }

    private struct HideState
    {
        public FovOverlay Overlay;
        public Entity<FovComponent?> Viewer;
        public EntityUid LocalPlayer;
        public MapId MapId;
        public bool ViewerInStorage;
    }
}

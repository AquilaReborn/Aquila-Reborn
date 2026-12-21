using System;
using Content.Shared._Aquila.Fov.Components;
using Content.Shared._Aquila.Fov.Helpers;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Robust.Shared.Containers;

namespace Content.Shared._Aquila.Fov.Systems;

/// <summary>
/// Общая часть FOV: проверка слепой зоны и её влияние на осмотр и взаимодействие.
/// </summary>
public abstract class SharedFovSystem : EntitySystem
{
    [Dependency] private readonly SharedContainerSystem _containerSystem = default!;
    [Dependency] private readonly SharedTransformSystem _transformSystem = default!;

    private const int MaxParentDepth = 64;

    /// <summary>
    /// Подписывается на проверку дальности и видимости, чтобы скрывать мобов в слепой зоне.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<FovComponent, InRangeOverrideEvent>(OnInRangeOverride);
    }

    #region Public API

    /// <summary>
    /// Проверяет, находится ли цель в полностью затемнённой слепой зоне наблюдателя.
    /// </summary>
    public bool IsInBlindZone(Entity<FovComponent?> viewer, EntityUid target)
    {
        if (!Resolve(viewer, ref viewer.Comp, false))
            return false;

        var component = viewer.Comp;

        if (!component.Enabled)
            return false;

        if (target == viewer.Owner)
            return false;

        if (!TryComp<TransformComponent>(viewer.Owner, out var viewerXform))
            return false;

        if (!TryComp<TransformComponent>(target, out var targetXform))
            return false;

        if (viewerXform.MapID != targetXform.MapID)
            return false;

        if (_containerSystem.IsEntityOrParentInContainer(viewer.Owner, xform: viewerXform))
            return false;

        if (_containerSystem.TryGetContainingContainer((target, null, null), out _))
        {
            if (_containerSystem.IsInSameOrParentContainer(viewer.Owner, target))
                return false;
        }

        var viewerPosition = _transformSystem.GetWorldPosition(viewerXform);
        var targetPosition = _transformSystem.GetWorldPosition(targetXform);
        var delta = targetPosition - viewerPosition;

        if (delta.LengthSquared() <= 0f)
            return false;

        var viewerRotation = _transformSystem.GetWorldRotation(viewerXform);
        var targetRotation = delta.ToWorldAngle();
        var angularDistance = MathF.Abs((float) Angle.ShortestDistance(viewerRotation, targetRotation).Theta);
        var distance = delta.Length();

        return FovGeometry.IsFullyObscured(
            distance,
            angularDistance,
            (float) component.ViewAngle.Theta,
            (float) component.EdgeFeather.Theta,
            component.NearRadius,
            component.NearFeather);
    }

    /// <summary>
    /// Включает или выключает эффект FOV у сущности и синхронизирует изменение.
    /// </summary>
    public void SetEnabled(Entity<FovComponent?> ent, bool value)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        if (ent.Comp.Enabled == value)
            return;

        ent.Comp.Enabled = value;
        DirtyField(ent.Owner, ent.Comp, nameof(FovComponent.Enabled));
    }

    /// <summary>
    /// Задаёт полный угол видимого сектора, ограничивая значение диапазоном от 0 до 2π.
    /// </summary>
    public void SetViewAngle(Entity<FovComponent?> ent, Angle value)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var angle = new Angle(FovGeometry.NormalizeViewAngle((float) value.Theta));

        if (ent.Comp.ViewAngle.Equals(angle))
            return;

        ent.Comp.ViewAngle = angle;
        DirtyField(ent.Owner, ent.Comp, nameof(FovComponent.ViewAngle));
    }

    /// <summary>
    /// Задаёт полную ширину мягкой границы угла, приводя значение к неотрицательному.
    /// </summary>
    public void SetEdgeFeather(Entity<FovComponent?> ent, Angle value)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var feather = new Angle(FovGeometry.NormalizeFeather((float) value.Theta));

        if (ent.Comp.EdgeFeather.Equals(feather))
            return;

        ent.Comp.EdgeFeather = feather;
        DirtyField(ent.Owner, ent.Comp, nameof(FovComponent.EdgeFeather));
    }

    /// <summary>
    /// Задаёт радиус ближней зоны видимости, приводя значение к неотрицательному.
    /// </summary>
    public void SetNearRadius(Entity<FovComponent?> ent, float value)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var radius = FovGeometry.NormalizeRadius(value);

        if (ent.Comp.NearRadius.Equals(radius))
            return;

        ent.Comp.NearRadius = radius;
        DirtyField(ent.Owner, ent.Comp, nameof(FovComponent.NearRadius));
    }

    /// <summary>
    /// Задаёт полную ширину границы ближней зоны видимости, приводя значение к неотрицательному.
    /// </summary>
    public void SetNearFeather(Entity<FovComponent?> ent, float value)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var feather = FovGeometry.NormalizeFeather(value);

        if (ent.Comp.NearFeather.Equals(feather))
            return;

        ent.Comp.NearFeather = feather;
        DirtyField(ent.Owner, ent.Comp, nameof(FovComponent.NearFeather));
    }

    /// <summary>
    /// Задаёт степень затемнения слепой зоны, ограничивая значение диапазоном от 0 до 1.
    /// </summary>
    public void SetDarkness(Entity<FovComponent?> ent, float value)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var darkness = FovGeometry.NormalizeDarkness(value);

        if (ent.Comp.Darkness.Equals(darkness))
            return;

        ent.Comp.Darkness = darkness;
        DirtyField(ent.Owner, ent.Comp, nameof(FovComponent.Darkness));
    }

    #endregion

    private void OnInRangeOverride(EntityUid uid, FovComponent component, ref InRangeOverrideEvent args)
    {
        if (args.Handled)
            return;

        if (args.Target == uid)
            return;

        if (!TryFindMobOwner(args.Target, out var mob))
            return;

        if (mob == uid)
            return;

        if (!IsInBlindZone(new Entity<FovComponent?>(uid, component), mob))
            return;

        args.Handled = true;
        args.InRange = false;
    }

    #region Helpers

    private bool TryFindMobOwner(EntityUid target, out EntityUid mob)
    {
        mob = EntityUid.Invalid;

        var current = target;
        var depth = 0;

        while (current.IsValid() && depth < MaxParentDepth)
        {
            if (HasComp<MobStateComponent>(current))
            {
                mob = current;
                return true;
            }

            if (!TryComp<TransformComponent>(current, out var xform))
                return false;

            current = xform.ParentUid;
            depth++;
        }

        return false;
    }

    #endregion
}

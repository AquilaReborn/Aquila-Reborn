using System.Numerics;
using Content.Shared._Aquila.Projectiles.Components;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Shared.Animations;
using Robust.Shared.Timing;

namespace Content.Client._Aquila.Projectiles.Systems;

/// <summary>
/// Проигрывает клиентскую анимацию полета дугового снаряда от смещения старта к клетке приземления.
/// </summary>
public sealed class LobbedProjectileVisualsSystem : EntitySystem
{
    [Dependency] private readonly AnimationPlayerSystem _player = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    private const string AnimationKey = "lobbed-projectile";
    private const int ArcSteps = 128;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LobbedProjectileComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<LobbedProjectileComponent, AfterAutoHandleStateEvent>(OnAutoHandleState);
    }

    private void OnStartup(Entity<LobbedProjectileComponent> ent, ref ComponentStartup args)
    {
        UpdateVisuals(ent);
    }

    private void OnAutoHandleState(Entity<LobbedProjectileComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateVisuals(ent);
    }

    private void UpdateVisuals(Entity<LobbedProjectileComponent> ent)
    {
        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        var comp = ent.Comp;
        if (comp.FlightTime <= TimeSpan.Zero || comp.LaunchTime == default)
            return;

        if (_player.HasRunningAnimation(ent.Owner, AnimationKey))
            return;

        var progress = Math.Clamp((_timing.CurTime - comp.LaunchTime) / comp.FlightTime, 0d, 1d);
        if (progress >= 1d)
        {
            _sprite.SetOffset((ent.Owner, sprite), Vector2.Zero);
            _sprite.SetRotation((ent.Owner, sprite), GetArcAngle(comp, 1f));
            return;
        }

        var t = (float)progress;
        var remaining = TimeSpan.FromTicks((long)(comp.FlightTime.Ticks * (1d - progress)));
        var animation = CreateAnimation(comp, t, remaining);
        _sprite.SetOffset((ent.Owner, sprite), GetArcOffset(comp, t));
        _sprite.SetRotation((ent.Owner, sprite), GetArcAngle(comp, t));
        _player.Play(ent.Owner, animation, AnimationKey);
    }

    private static Animation CreateAnimation(LobbedProjectileComponent comp, float startProgress, TimeSpan remaining)
    {
        var stepTime = (float)remaining.TotalSeconds / ArcSteps;
        var offsetTrack = new AnimationTrackComponentProperty
        {
            ComponentType = typeof(SpriteComponent),
            Property = nameof(SpriteComponent.Offset),
            InterpolationMode = AnimationInterpolationMode.Linear,
        };
        var rotationTrack = new AnimationTrackComponentProperty
        {
            ComponentType = typeof(SpriteComponent),
            Property = nameof(SpriteComponent.Rotation),
            InterpolationMode = AnimationInterpolationMode.Linear,
        };

        for (var i = 0; i <= ArcSteps; i++)
        {
            var fraction = (float)i / ArcSteps;
            var progress = startProgress + (1f - startProgress) * fraction;
            var keyTime = i == 0 ? 0f : stepTime;
            offsetTrack.KeyFrames.Add(new AnimationTrackProperty.KeyFrame(GetArcOffset(comp, progress), keyTime));
            rotationTrack.KeyFrames.Add(new AnimationTrackProperty.KeyFrame(GetArcAngle(comp, progress), keyTime));
        }

        return new Animation
        {
            Length = remaining,
            AnimationTracks = { offsetTrack, rotationTrack },
        };
    }

    private static Vector2 GetArcOffset(LobbedProjectileComponent comp, float progress)
    {
        var linear = comp.StartOffset * (1f - progress);
        var height = comp.ArcHeight * 4f * progress * (1f - progress);
        return linear + new Vector2(0f, height);
    }

    private static Angle GetArcAngle(LobbedProjectileComponent comp, float progress)
    {
        var tangent = -comp.StartOffset + new Vector2(0f, comp.ArcHeight * 4f * (1f - 2f * progress));
        return tangent.ToAngle() + Angle.FromDegrees(comp.RotationOffsetDegrees);
    }
}

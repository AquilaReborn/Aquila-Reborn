using System.Numerics;
using Content.Server._Aquila.Shuttles.Autopilot.Components;
using Content.Server._Aquila.Shuttles.Autopilot.Events;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared._Aquila.CCVars;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Shuttles.Autopilot.Systems;

/// <summary>
/// Ведёт шаттл к заданной точке и углу с обратной связью по расстоянию и углу ошибки.
/// </summary>
public sealed class ShuttleAutopilotSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _config = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly ThrusterSystem _thruster = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    /// <summary>
    /// Проверяет, работает ли автопилот на указанном шаттле.
    /// </summary>
    public bool IsActive(EntityUid shuttle)
    {
        return HasComp<ShuttleAutopilotComponent>(shuttle);
    }

    /// <summary>
    /// Запускает полёт шаттла к указанной точке и углу.
    /// </summary>
    /// <param name="shuttle">Шаттл, который должен лететь.</param>
    /// <param name="target">Точка прибытия в мировых координатах.</param>
    /// <param name="rotation">Итоговый угол шаттла в мировых координатах.</param>
    /// <param name="timeout">Сколько времени отводится на полёт.</param>
    /// <param name="tolerance">Допустимое расстояние до цели, по умолчанию берётся из CVar.</param>
    /// <param name="angleTolerance">Допустимое отклонение угла, по умолчанию берётся из CVar.</param>
    /// <returns>true, если автопилот запущен.</returns>
    public bool TryStart(EntityUid shuttle,
        MapCoordinates target,
        Angle rotation,
        TimeSpan timeout,
        float? tolerance = null,
        float? angleTolerance = null)
    {
        if (HasComp<ShuttleAutopilotComponent>(shuttle) ||
            Deleted(shuttle) ||
            !TryComp<PhysicsComponent>(shuttle, out _))
        {
            return false;
        }

        var autopilot = EnsureComp<ShuttleAutopilotComponent>(shuttle);
        autopilot.TargetPosition = target;
        autopilot.TargetRotation = rotation;
        autopilot.Tolerance = tolerance ?? _config.GetCVar(AquilaCVars.ShuttleAutopilotTolerance);
        autopilot.AngleTolerance = angleTolerance ?? _config.GetCVar(AquilaCVars.ShuttleAutopilotAngleTolerance);
        autopilot.MaxSpeed = _config.GetCVar(AquilaCVars.ShuttleAutopilotMaxSpeed);
        autopilot.MinimumSpeed = _config.GetCVar(AquilaCVars.ShuttleAutopilotMinimumSpeed);
        autopilot.DistanceGain = _config.GetCVar(AquilaCVars.ShuttleAutopilotDistanceGain);
        autopilot.MaxAngularSpeed = _config.GetCVar(AquilaCVars.ShuttleAutopilotMaxAngularSpeed);
        autopilot.AngularGain = _config.GetCVar(AquilaCVars.ShuttleAutopilotAngularGain);
        autopilot.ExpiresAt = _timing.CurTime + timeout;

        return true;
    }

    /// <summary>
    /// Останавливает автопилот шаттла и гасит его скорости.
    /// </summary>
    /// <param name="shuttle">Шаттл, у которого останавливается автопилот.</param>
    /// <param name="timedOut">Признак того, что полёт остановлен по истечении времени.</param>
    public void Stop(EntityUid shuttle, bool timedOut = false)
    {
        if (!TryComp<ShuttleAutopilotComponent>(shuttle, out _))
            return;

        if (TryComp<PhysicsComponent>(shuttle, out var body))
        {
            _physics.SetLinearVelocity(shuttle, Vector2.Zero, body: body);
            _physics.SetAngularVelocity(shuttle, 0f, body: body);
        }

        if (TryComp<ShuttleComponent>(shuttle, out var shuttleComponent))
        {
            _thruster.DisableLinearThrusters(shuttleComponent);
            _thruster.SetAngularThrust(shuttleComponent, false);
        }

        RemComp<ShuttleAutopilotComponent>(shuttle);
        var stopped = new ShuttleAutopilotStoppedEvent(shuttle, timedOut);
        RaiseLocalEvent(shuttle, ref stopped, broadcast: true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var toStop = new List<(EntityUid Shuttle, bool TimedOut)>();
        var toArrive = new List<EntityUid>();
        var toRemove = new List<EntityUid>();

        var query = EntityQueryEnumerator<ShuttleAutopilotComponent>();
        while (query.MoveNext(out var shuttle, out var autopilot))
        {
            if (!Exists(shuttle) || Deleted(shuttle))
            {
                toRemove.Add(shuttle);
                continue;
            }

            if (autopilot.ExpiresAt < _timing.CurTime)
            {
                toStop.Add((shuttle, true));
                continue;
            }

            var shuttleXform = Transform(shuttle);

            if (shuttleXform.Anchored || HasComp<FTLComponent>(shuttle))
            {
                toStop.Add((shuttle, false));
                continue;
            }

            if (!TryComp<PhysicsComponent>(shuttle, out var body))
            {
                toStop.Add((shuttle, false));
                continue;
            }

            var (worldPosition, worldRotation) = _xform.GetWorldPositionRotation(shuttleXform);
            var positionError = autopilot.TargetPosition.Position - worldPosition;
            var distance = positionError.Length();

            var desiredVelocity = Vector2.Zero;

            if (distance > autopilot.Tolerance)
            {
                var speed = Math.Clamp(distance * autopilot.DistanceGain, autopilot.MinimumSpeed, autopilot.MaxSpeed);
                desiredVelocity = positionError / distance * speed;
            }

            _physics.SetLinearVelocity(shuttle, desiredVelocity, body: body);

            var rotationError = Angle.ShortestDistance(worldRotation, autopilot.TargetRotation);
            var angularVelocity = Math.Clamp((float) rotationError.Theta * autopilot.AngularGain,
                -autopilot.MaxAngularSpeed,
                autopilot.MaxAngularSpeed);
            _physics.SetAngularVelocity(shuttle, angularVelocity, body: body);

            if (TryComp<ShuttleComponent>(shuttle, out var shuttleComponent))
            {
                var localVelocity = (-worldRotation).RotateVec(desiredVelocity);
                if (localVelocity.Length() > 0.1f)
                {
                    var thrustFlag = localVelocity.ToWorldAngle().GetDir().AsFlag();
                    foreach (DirectionFlag dir in new[] { DirectionFlag.South, DirectionFlag.East, DirectionFlag.North, DirectionFlag.West })
                    {
                        if ((dir & thrustFlag) != 0)
                            _thruster.EnableLinearThrustDirection(shuttleComponent, dir);
                        else
                            _thruster.DisableLinearThrustDirection(shuttleComponent, dir);
                    }
                }
                else
                {
                    _thruster.DisableLinearThrusters(shuttleComponent);
                }

                _thruster.SetAngularThrust(shuttleComponent, Math.Abs(angularVelocity) > 0.05f);
            }

            if (distance <= autopilot.Tolerance && Math.Abs(rotationError.Theta) <= autopilot.AngleTolerance)
            {
                _physics.SetLinearVelocity(shuttle, Vector2.Zero, body: body);
                _physics.SetAngularVelocity(shuttle, 0f, body: body);
                toArrive.Add(shuttle);
            }
        }

        foreach (var shuttle in toRemove)
        {
            RemComp<ShuttleAutopilotComponent>(shuttle);
        }

        foreach (var shuttle in toArrive)
        {
            if (TryComp<ShuttleComponent>(shuttle, out var shuttleComponent))
            {
                _thruster.DisableLinearThrusters(shuttleComponent);
                _thruster.SetAngularThrust(shuttleComponent, false);
            }

            RemComp<ShuttleAutopilotComponent>(shuttle);
            var arrived = new ShuttleAutopilotArrivedEvent(shuttle);
            RaiseLocalEvent(shuttle, ref arrived, broadcast: true);
        }

        foreach (var (shuttle, timedOut) in toStop)
        {
            Stop(shuttle, timedOut);
        }
    }
}

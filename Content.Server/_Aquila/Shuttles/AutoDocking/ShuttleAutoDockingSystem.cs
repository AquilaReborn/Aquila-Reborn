using System.Numerics;
using Content.Server._Aquila.Shuttles.AutoDocking.Components;
using Content.Server._Aquila.Shuttles.Events;
using Content.Server.Power.EntitySystems;
using Content.Server.Shuttles;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Events;
using Content.Shared.Shuttles.Systems;
using Content.Shared._Aquila.CCVars;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Shuttles.AutoDocking;

/// <summary>
/// Управляет автоматической подводкой шаттла к выбранному стыковочному порту.
/// </summary>
public sealed class ShuttleAutoDockingSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _config = default!;
    [Dependency] private readonly DockingSystem _docking = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly ShuttleConsoleSystem _console = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    private static readonly LocId FailConsole = "shuttle-console-autodock-fail-console";
    private static readonly LocId FailOwnPort = "shuttle-console-autodock-fail-own-port";
    private static readonly LocId FailTargetPort = "shuttle-console-autodock-fail-target-port";
    private static readonly LocId FailActive = "shuttle-console-autodock-fail-active";
    private static readonly LocId FailPower = "shuttle-console-autodock-fail-power";
    private static readonly LocId FailAnchored = "shuttle-console-autodock-fail-anchored";
    private static readonly LocId FailShuttle = "shuttle-console-autodock-fail-shuttle";
    private static readonly LocId FailFtl = "shuttle-console-autodock-fail-ftl";
    private static readonly LocId FailEngines = "shuttle-console-autodock-fail-engines";
    private static readonly LocId FailOwnDocked = "shuttle-console-autodock-fail-own-docked";
    private static readonly LocId FailTargetDocked = "shuttle-console-autodock-fail-target-docked";
    private static readonly LocId FailUnanchored = "shuttle-console-autodock-fail-unanchored";
    private static readonly LocId FailShipDocked = "shuttle-console-autodock-fail-ship-docked";
    private static readonly LocId FailDistance = "shuttle-console-autodock-fail-distance";
    private static readonly LocId FailConfig = "shuttle-console-autodock-fail-config";
    private static readonly LocId Fail = "shuttle-console-autodock-fail";
    private static readonly LocId Start = "shuttle-console-autodock-start";
    private static readonly LocId Cancel = "shuttle-console-autodock-cancel";

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<ShuttleConsoleComponent>(ShuttleConsoleUiKey.Key, subs =>
        {
            subs.Event<ShuttleConsoleAutoDockMessage>(OnAutoDockRequest);
            subs.Event<ShuttleConsoleCancelAutoDockMessage>(OnAutoDockCancel);
        });

        SubscribeLocalEvent<ShuttleCollisionEvent>(OnShuttleCollision);
    }

    private void OnAutoDockRequest(EntityUid uid, ShuttleConsoleComponent component, ShuttleConsoleAutoDockMessage args)
    {
        if (HasComp<ShuttleAutoDockingComponent>(uid))
            return;

        if (!TryGetEffectiveConsole(uid, out var effectiveConsole))
        {
            NotifyPilot(uid, FailConsole);
            return;
        }

        var shuttle = Transform(effectiveConsole).GridUid;

        if (shuttle == null)
        {
            NotifyPilot(uid, FailConsole);
            return;
        }

        if (!TryGetEntity(args.OwnDock, out var ownDock))
        {
            NotifyPilot(uid, FailOwnPort);
            return;
        }

        if (!TryGetEntity(args.TargetDock, out var targetDock))
        {
            NotifyPilot(uid, FailTargetPort);
            return;
        }

        if (!TryComp<DockingComponent>(ownDock.Value, out var ownDockComp) ||
            !TryComp(ownDock.Value, out TransformComponent? ownXform) ||
            ownXform.GridUid != shuttle)
        {
            NotifyPilot(uid, FailOwnPort);
            return;
        }

        if (!TryComp<DockingComponent>(targetDock.Value, out var targetDockComp) ||
            !TryComp(targetDock.Value, out TransformComponent? targetXform) ||
            targetXform.GridUid == null ||
            targetXform.GridUid == shuttle ||
            targetXform.MapID != ownXform.MapID)
        {
            NotifyPilot(uid, FailTargetPort);
            return;
        }

        var targetGrid = targetXform.GridUid.Value;

        if (HasActiveAutoDock(shuttle.Value))
        {
            NotifyPilot(uid, FailActive);
            return;
        }

        if (!this.IsPowered(uid, EntityManager))
        {
            NotifyPilot(uid, FailPower);
            return;
        }

        if (Transform(shuttle.Value).Anchored)
        {
            NotifyPilot(uid, FailAnchored);
            return;
        }

        if (!TryComp<ShuttleComponent>(shuttle.Value, out var shuttleComponent) ||
            !shuttleComponent.Enabled ||
            !_docking.CanShuttleDock(shuttle))
        {
            NotifyPilot(uid, FailShuttle);
            return;
        }

        if (HasComp<FTLComponent>(shuttle.Value))
        {
            NotifyPilot(uid, FailFtl);
            return;
        }

        if (!HasEnabledThrusters(shuttle.Value))
        {
            NotifyPilot(uid, FailEngines);
            return;
        }

        if (ownDockComp.Docked)
        {
            NotifyPilot(uid, FailOwnDocked);
            return;
        }

        if (targetDockComp.Docked)
        {
            NotifyPilot(uid, FailTargetDocked);
            return;
        }

        if (!ownXform.Anchored || !targetXform.Anchored)
        {
            NotifyPilot(uid, FailUnanchored);
            return;
        }

        if (HasDockedPort(shuttle.Value))
        {
            NotifyPilot(uid, FailShipDocked);
            return;
        }

        var ownPosition = _xform.GetWorldPosition(ownXform);
        var targetPosition = _xform.GetWorldPosition(targetXform);
        var distance = (targetPosition - ownPosition).Length();
        var maxStartDistance = _config.GetCVar(AquilaCVars.ShuttleAutoDockMaxDistance);

        if (distance > maxStartDistance)
        {
            NotifyPilot(uid,
                FailDistance,
                ("distance", $"{distance:0}"),
                ("max", $"{maxStartDistance:0}"));
            return;
        }

        if (_docking.CanDock((ownDock.Value, ownDockComp), (targetDock.Value, targetDockComp)))
        {
            _docking.Dock((ownDock.Value, ownDockComp), (targetDock.Value, targetDockComp));
            _console.RefreshShuttleConsoles();
            return;
        }

        var config = _docking.GetDockingConfig(
            shuttle.Value,
            targetGrid,
            ownDock.Value,
            ownDockComp,
            targetDock.Value,
            targetDockComp);

        if (config == null)
        {
            NotifyPilot(uid, FailConfig);
            return;
        }

        var targetGridXform = Transform(targetGrid);
        var autoDock = EnsureComp<ShuttleAutoDockingComponent>(uid);
        autoDock.Shuttle = shuttle.Value;
        autoDock.EffectiveConsole = effectiveConsole;
        autoDock.OwnDock = ownDock.Value;
        autoDock.TargetDock = targetDock.Value;
        autoDock.TargetGrid = targetGrid;
        autoDock.Pilot = TryGetPilot(uid, out var pilot) ? pilot : null;
        autoDock.TargetPosition = _xform.ToMapCoordinates(config.Coordinates);
        autoDock.TargetRotation = _xform.GetWorldRotation(targetGridXform) + config.Angle;
        var timeout = _config.GetCVar(AquilaCVars.ShuttleAutoDockTimeoutSeconds);
        autoDock.ExpiresAt = _timing.CurTime + TimeSpan.FromSeconds(timeout);

        if (autoDock.Pilot is { } startingPilot)
            _popup.PopupEntity(Loc.GetString(Start), startingPilot, startingPilot);

        _console.RefreshShuttleConsoles();
    }

    private void OnAutoDockCancel(EntityUid uid, ShuttleConsoleComponent component, ShuttleConsoleCancelAutoDockMessage args)
    {
        if (!TryComp<ShuttleAutoDockingComponent>(uid, out var autoDock))
            return;

        Stop(uid, autoDock, Cancel);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var toStop = new List<(EntityUid Console, LocId? Message)>();
        var query = EntityQueryEnumerator<ShuttleAutoDockingComponent>();
        while (query.MoveNext(out var console, out var autoDock))
        {
            if (!Validate(console, autoDock))
            {
                toStop.Add((console, Fail));
                continue;
            }

            if (TryDock(autoDock))
            {
                toStop.Add((console, null));
                continue;
            }

            ApplyMovement(autoDock);
        }

        foreach (var (console, message) in toStop)
        {
            if (TryComp<ShuttleAutoDockingComponent>(console, out var autoDock))
                Stop(console, autoDock, message);
        }
    }

    private bool Validate(EntityUid console, ShuttleAutoDockingComponent autoDock)
    {
        if (!Exists(autoDock.EffectiveConsole) ||
            !TryComp<ShuttleConsoleComponent>(autoDock.EffectiveConsole, out _) ||
            !TryComp<ShuttleComponent>(autoDock.Shuttle, out var shuttleComponent) ||
            !shuttleComponent.Enabled ||
            Transform(autoDock.EffectiveConsole).GridUid != autoDock.Shuttle ||
            !_docking.CanShuttleDock(autoDock.Shuttle) ||
            !Exists(autoDock.Shuttle) ||
            !this.IsPowered(console, EntityManager) ||
            Transform(autoDock.Shuttle).Anchored)
        {
            return false;
        }

        if (TryGetPilot(console, out var pilotUid) &&
            TryComp<PilotComponent>(pilotUid, out var pilot) &&
            HasManualInput(pilot))
        {
            return false;
        }

        if (!Exists(autoDock.Shuttle) ||
            !Exists(autoDock.OwnDock) ||
            !Exists(autoDock.TargetDock) ||
            !Exists(autoDock.TargetGrid) ||
            autoDock.ExpiresAt < _timing.CurTime)
        {
            return false;
        }

        if (!TryComp<DockingComponent>(autoDock.OwnDock, out var ownDock) ||
            !TryComp<DockingComponent>(autoDock.TargetDock, out var targetDock) ||
            ownDock.DockedWith != null ||
            targetDock.DockedWith != null ||
            Transform(autoDock.OwnDock).GridUid != autoDock.Shuttle ||
            Transform(autoDock.TargetDock).GridUid != autoDock.TargetGrid ||
            HasDockedPort(autoDock.Shuttle))
        {
            return false;
        }

        return !HasComp<FTLComponent>(autoDock.Shuttle) &&
               HasEnabledThrusters(autoDock.Shuttle);
    }

    private bool TryDock(ShuttleAutoDockingComponent autoDock)
    {
        if (!TryComp<DockingComponent>(autoDock.OwnDock, out var ownDock) ||
            !TryComp<DockingComponent>(autoDock.TargetDock, out var targetDock) ||
            !_docking.CanDock((autoDock.OwnDock, ownDock), (autoDock.TargetDock, targetDock)))
        {
            return false;
        }

        _docking.Dock((autoDock.OwnDock, ownDock), (autoDock.TargetDock, targetDock));
        return true;
    }

    private void ApplyMovement(ShuttleAutoDockingComponent autoDock)
    {
        if (!TryComp<PhysicsComponent>(autoDock.Shuttle, out var body))
            return;

        var shuttleXform = Transform(autoDock.Shuttle);
        var (worldPosition, worldRotation) = _xform.GetWorldPositionRotation(shuttleXform);
        var positionError = autoDock.TargetPosition.Position - worldPosition;
        var distance = positionError.Length();
        var tolerance = _config.GetCVar(AquilaCVars.ShuttleAutoDockTolerance);

        if (distance > tolerance)
        {
            var maxSpeed = _config.GetCVar(AquilaCVars.ShuttleAutoDockMaxSpeed);
            var distanceGain = _config.GetCVar(AquilaCVars.ShuttleAutoDockDistanceGain);
            var minimumSpeed = _config.GetCVar(AquilaCVars.ShuttleAutoDockMinimumSpeed);
            var speed = Math.Clamp(distance * distanceGain, minimumSpeed, maxSpeed);
            var velocity = positionError / distance * speed;
            _physics.SetLinearVelocity(autoDock.Shuttle, velocity, body: body);
        }
        else
        {
            _physics.SetLinearVelocity(autoDock.Shuttle, Vector2.Zero, body: body);
        }

        var rotationError = Angle.ShortestDistance(worldRotation, autoDock.TargetRotation);
        var maxAngularSpeed = _config.GetCVar(AquilaCVars.ShuttleAutoDockMaxAngularSpeed);
        var angularGain = _config.GetCVar(AquilaCVars.ShuttleAutoDockAngularGain);
        var angularVelocity = Math.Clamp((float) rotationError.Theta * angularGain, -maxAngularSpeed, maxAngularSpeed);
        _physics.SetAngularVelocity(autoDock.Shuttle, angularVelocity, body: body);
    }

    private void Stop(EntityUid console, ShuttleAutoDockingComponent autoDock, LocId? message)
    {
        if (TryComp<PhysicsComponent>(autoDock.Shuttle, out var body))
        {
            _physics.SetLinearVelocity(autoDock.Shuttle, Vector2.Zero, body: body);
            _physics.SetAngularVelocity(autoDock.Shuttle, 0f, body: body);
        }

        var pilot = autoDock.Pilot;
        RemComp<ShuttleAutoDockingComponent>(console);

        if (message != null && pilot is { } pilotUid && HasComp<PilotComponent>(pilotUid))
            _popup.PopupEntity(Loc.GetString(message.Value), pilotUid, pilotUid);

        _console.RefreshShuttleConsoles();
    }

    private void OnShuttleCollision(ShuttleCollisionEvent args)
    {
        var query = EntityQueryEnumerator<ShuttleAutoDockingComponent>();
        while (query.MoveNext(out var console, out var autoDock))
        {
            if (autoDock.Shuttle != args.Shuttle)
                continue;

            var otherGrid = Transform(args.Other).GridUid ?? args.Other;

            if (otherGrid == autoDock.TargetGrid && TryDock(autoDock))
            {
                Stop(console, autoDock, null);
                return;
            }

            Stop(console, autoDock, Fail);
            return;
        }
    }

    private bool TryGetEffectiveConsole(EntityUid console, out EntityUid effectiveConsole)
    {
        var linked = _console.GetDroneConsole(console);
        if (linked != null)
        {
            effectiveConsole = linked.Value;
            return true;
        }

        if (HasComp<DroneConsoleComponent>(console))
        {
            effectiveConsole = default;
            return false;
        }

        effectiveConsole = console;
        return true;
    }

    private bool HasDockedPort(EntityUid shuttle)
    {
        var query = AllEntityQuery<DockingComponent, TransformComponent>();
        while (query.MoveNext(out _, out var dock, out var xform))
        {
            if (xform.GridUid == shuttle && dock.DockedWith != null)
                return true;
        }

        return false;
    }

    private bool HasActiveAutoDock(EntityUid shuttle)
    {
        var query = EntityQueryEnumerator<ShuttleAutoDockingComponent>();
        while (query.MoveNext(out _, out var autoDock))
        {
            if (autoDock.Shuttle == shuttle)
                return true;
        }

        return false;
    }

    private bool TryGetPilot(EntityUid console, out EntityUid pilot)
    {
        var query = AllEntityQuery<PilotComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            if (component.Console != console)
                continue;

            pilot = uid;
            return true;
        }

        pilot = default;
        return false;
    }

    private bool HasEnabledThrusters(EntityUid shuttle)
    {
        var query = AllEntityQuery<ThrusterComponent, TransformComponent>();
        while (query.MoveNext(out _, out var thruster, out var xform))
        {
            if (xform.GridUid == shuttle && thruster.Enabled)
                return true;
        }

        return false;
    }

    private static bool HasManualInput(PilotComponent pilot)
    {
        return pilot.HeldButtons != ShuttleButtons.None ||
               pilot.CurTickStrafeMovement != Vector2.Zero ||
               pilot.CurTickRotationMovement != 0f ||
               pilot.CurTickBraking != 0f;
    }

    private void NotifyPilot(EntityUid console, LocId message, params (string, object)[] args)
    {
        if (!TryGetPilot(console, out var pilot))
            return;

        var text = args.Length == 0
            ? Loc.GetString(message)
            : Loc.GetString(message, args);

        _popup.PopupEntity(text, pilot, pilot);
    }
}

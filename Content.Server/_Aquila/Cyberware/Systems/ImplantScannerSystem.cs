using Content.Server._Aquila.Cyberware.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared._Aquila.Cyberware;
using Content.Shared._Aquila.Cyberware.Scanner.Events;
using Content.Shared._Aquila.Cyberware.Scanner.Types;
using Content.Shared.Body.Components;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Containers;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Cyberware.Systems;

/// <summary>
/// Стационарный сканер имплантов: консоль снимает пациента с капсулы, прячет его в контейнер и сканирует.
/// Глубокий скан облучает пациента и опознаёт скрытые импланты.
/// </summary>
public sealed class ImplantScannerSystem : EntitySystem
{
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly SharedBuckleSystem _buckle = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly CyberwareScannerSystem _cyberwareScanner = default!;
    [Dependency] private readonly DamageableSystem _damage = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly PowerReceiverSystem _power = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;

    private static readonly ProtoId<SinkPortPrototype> ImplantScannerPort = "ImplantScannerPort";
    private static readonly ProtoId<DamageTypePrototype> RadiationDamageType = "Radiation";
    private static readonly TimeSpan RadiationInterval = TimeSpan.FromSeconds(1);

    private const string OuterClothingSlot = "outerClothing";
    private const string BackSlot = "back";

    private static readonly LocId NoScannerMessage = "implant-scanner-popup-no-scanner";
    private static readonly LocId NoPowerMessage = "implant-scanner-popup-no-power";
    private static readonly LocId BusyMessage = "implant-scanner-popup-busy";
    private static readonly LocId NoPatientMessage = "implant-scanner-popup-no-patient";
    private static readonly LocId NotScannableMessage = "implant-scanner-popup-not-scannable";
    private static readonly LocId RemoveClothingMessage = "implant-scanner-popup-remove-clothing";
    private static readonly LocId EjectVerb = "implant-scanner-verb-occupant";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ImplantScannerConsoleComponent, NewLinkEvent>(OnNewLink);
        SubscribeLocalEvent<ImplantScannerConsoleComponent, PortDisconnectedEvent>(OnPortDisconnected);
        SubscribeLocalEvent<ImplantScannerConsoleComponent, ImplantScannerDoAfterEvent>(OnScanDoAfter);
        SubscribeLocalEvent<ImplantScannerConsoleComponent, EntityTerminatingEvent>(OnConsoleTerminating);
        SubscribeLocalEvent<ImplantScannerConsoleComponent, MapInitEvent>(OnConsoleMapInit);

        SubscribeLocalEvent<ImplantScannerComponent, StrappedEvent>(OnStrapped);
        SubscribeLocalEvent<ImplantScannerComponent, EntInsertedIntoContainerMessage>(OnBodyInserted);
        SubscribeLocalEvent<ImplantScannerComponent, EntRemovedFromContainerMessage>(OnBodyRemoved);
        SubscribeLocalEvent<ImplantScannerComponent, GetVerbsEvent<AlternativeVerb>>(OnEjectVerb);

        Subs.BuiEvents<ImplantScannerConsoleComponent>(CyberwareScannerUiKey.Key, subs =>
        {
            subs.Event<ImplantScannerStartMessage>(OnStartMessage);
        });
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<ImplantScannerConsoleComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            var consoleEnt = new Entity<ImplantScannerConsoleComponent>(uid, console);

            if (console.SeatTarget is { } seatTarget)
            {
                if (console.SeatTick != GameTick.Zero && _timing.CurTick < console.SeatTick)
                    continue;

                console.SeatTarget = null;
                console.SeatTick = GameTick.Zero;

                if (console.SeatCapsule is { } seatCapsule)
                {
                    console.SeatCapsule = null;
                    SeatPatient(seatCapsule, seatTarget);
                }
            }

            if (!console.Scanning)
                continue;

            if (console.ScanDoAfter is not { } scanDoAfter || !_doAfter.IsRunning(scanDoAfter))
            {
                var status = console.ScanDoAfter is { } id ? _doAfter.GetStatus(id) : DoAfterStatus.Invalid;
                var user = console.ScanUser ?? console.ScanTarget ?? uid;
                FinishScan(consoleEnt, console.ScanTarget, user, console.Deep, status == DoAfterStatus.Cancelled);
                continue;
            }

            if (console.InsertTick != GameTick.Zero)
            {
                if (_timing.CurTick < console.InsertTick)
                    continue;

                console.InsertTick = GameTick.Zero;

                if (console.ScanTarget is not { } hideTarget
                    || console.Scanner is not { } capsuleUid
                    || !TryHidePatient(capsuleUid, hideTarget))
                {
                    CancelScan(consoleEnt);
                    continue;
                }
            }

            if (!console.Deep || console.ScanTarget is not { } target)
                continue;

            if (!TryComp(console.Scanner, out ImplantScannerComponent? scanner) || Deleted(target))
            {
                CancelScan(consoleEnt);
                continue;
            }

            if (now < console.NextRadiationAt)
                continue;

            console.NextRadiationAt = now + RadiationInterval;

            var damage = new DamageSpecifier(_proto.Index(RadiationDamageType), GetRadiationPerSecond(scanner));
            _damage.TryChangeDamage(target, damage, interruptsDoAfters: false, origin: console.Scanner);
        }
    }

    /// <summary>
    /// Запускает сканирование пациента, уложенного на капсулу, с консоли.
    /// </summary>
    public bool TryStartScan(Entity<ImplantScannerConsoleComponent?> console, EntityUid user, bool deep)
    {
        if (!Resolve(console, ref console.Comp))
            return false;

        var consoleEnt = new Entity<ImplantScannerConsoleComponent>(console.Owner, console.Comp);

        if (!CanStartScan(consoleEnt, user, out var capsule, out var target))
            return false;

        return DoStartScan(consoleEnt, user, capsule, target, deep);
    }

    private bool CanStartScan(Entity<ImplantScannerConsoleComponent> console, EntityUid user, out EntityUid capsule, out EntityUid target)
    {
        capsule = default;
        target = default;

        if (!_interaction.InRangeUnobstructed(user, console.Owner))
            return false;

        if (console.Comp.Scanning)
        {
            _popup.PopupEntity(Loc.GetString(BusyMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        if (console.Comp.Scanner is not { } capsuleUid
            || Deleted(capsuleUid)
            || !HasComp<ImplantScannerComponent>(capsuleUid))
        {
            _popup.PopupEntity(Loc.GetString(NoScannerMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        capsule = capsuleUid;

        if (!_power.IsPowered(capsuleUid))
        {
            _popup.PopupEntity(Loc.GetString(NoPowerMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        if (!TryComp<StrapComponent>(capsuleUid, out var strap))
        {
            _popup.PopupEntity(Loc.GetString(NotScannableMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        EntityUid? patient = null;
        foreach (var buckled in strap.BuckledEntities)
        {
            patient = buckled;
            break;
        }

        if (patient is not { } targetUid)
        {
            _popup.PopupEntity(Loc.GetString(NoPatientMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        if (!_buckle.IsBuckled(targetUid) || !HasComp<BodyComponent>(targetUid))
        {
            _popup.PopupEntity(Loc.GetString(NotScannableMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        target = targetUid;

        if (_inventory.TryGetSlotEntity(targetUid, OuterClothingSlot, out _)
            || _inventory.TryGetSlotEntity(targetUid, BackSlot, out _))
        {
            _popup.PopupEntity(Loc.GetString(RemoveClothingMessage), console.Owner, user, PopupType.Medium);
            return false;
        }

        return true;
    }

    private bool DoStartScan(Entity<ImplantScannerConsoleComponent> console, EntityUid user, EntityUid capsule, EntityUid target, bool deep)
    {
        if (!TryComp(capsule, out ImplantScannerComponent? scanner)
            || !TryGetBodyContainer(capsule, out _))
            return false;

        var time = deep ? scanner.DeepScanTime : scanner.QuickScanTime;
        var doAfterComp = EnsureComp<DoAfterComponent>(console.Owner);
        console.Comp.ScanUser = user;

        var doAfter = new DoAfterArgs(EntityManager, console.Owner, time, new ImplantScannerDoAfterEvent(deep), console.Owner, target: target, used: console.Owner)
        {
            BreakOnMove = false,
            BreakOnDamage = false,
            DistanceThreshold = null,
            RequireCanInteract = false,
            NeedHand = false,
            MultiplyDelay = false,
        };

        if (!_doAfter.TryStartDoAfter(doAfter, out var id, doAfterComp))
            return false;

        console.Comp.Scanning = true;
        console.Comp.Deep = deep;
        console.Comp.ScanTarget = target;
        console.Comp.ScanDoAfter = id;
        console.Comp.NextRadiationAt = _timing.CurTime + RadiationInterval;
        console.Comp.InsertTick = _timing.CurTick + 1;
        console.Comp.ResultTarget = null;
        console.Comp.Result = null;

        if (!DetachPatient(target))
        {
            CancelScan(console);
            return false;
        }

        _appearance.SetData(capsule, ImplantScannerVisuals.Scanning, true);
        UpdateUi(console);

        return true;
    }

    /// <summary>
    /// Достаёт пациента из контейнера капсулы и укладывает его обратно на капсулу.
    /// </summary>
    public void EjectBody(Entity<ImplantScannerComponent?> scanner)
    {
        if (!Resolve(scanner, ref scanner.Comp))
            return;

        if (scanner.Comp.Console is { } consoleUid
            && TryComp(consoleUid, out ImplantScannerConsoleComponent? consoleComp)
            && consoleComp.Scanning)
        {
            CancelScan(new Entity<ImplantScannerConsoleComponent>(consoleUid, consoleComp));
            return;
        }

        if (!TryGetBodyContainer(scanner, out var container) || container.ContainedEntity is not { } contained)
            return;

        ExtractPatient(scanner.Owner, contained);
        SeatPatient(scanner.Owner, contained);
        UpdateConsoleUi(scanner.Owner);
    }

    private bool DetachPatient(EntityUid patient)
    {
        _buckle.Unbuckle(patient, null);
        return !_buckle.IsBuckled(patient);
    }

    private bool TryHidePatient(EntityUid capsule, EntityUid patient)
    {
        if (TerminatingOrDeleted(patient) || !TryGetBodyContainer(capsule, out var container))
            return false;

        if (!_container.Insert(patient, container))
            return false;

        return container.ContainedEntity == patient;
    }

    private void RestoreBody(Entity<ImplantScannerConsoleComponent> console, EntityUid capsule, EntityUid patient)
    {
        ExtractPatient(capsule, patient);

        if (TerminatingOrDeleted(patient)
            || TerminatingOrDeleted(capsule)
            || !HasComp<StrapComponent>(capsule))
            return;

        console.Comp.SeatCapsule = capsule;
        console.Comp.SeatTarget = patient;
        console.Comp.SeatTick = _timing.CurTick + 1;
    }

    private void ExtractPatient(EntityUid capsule, EntityUid patient)
    {
        if (TryGetBodyContainer(capsule, out var container) && container.ContainedEntity == patient)
            _container.Remove(patient, container);

        _physics.SetCanCollide(patient, true);
    }

    private void SeatPatient(EntityUid capsule, EntityUid patient)
    {
        if (TerminatingOrDeleted(patient)
            || TerminatingOrDeleted(capsule)
            || !HasComp<StrapComponent>(capsule)
            || _buckle.IsBuckled(patient))
            return;

        _buckle.TryBuckle(patient, null, capsule);
    }

    private bool TryGetBodyContainer(EntityUid uid, out ContainerSlot container)
    {
        if (_container.TryGetContainer(uid, ImplantScannerComponent.BodyContainerId, out var baseContainer)
            && baseContainer is ContainerSlot slot)
        {
            container = slot;
            return true;
        }

        container = default!;
        return false;
    }

    private void OnStartMessage(Entity<ImplantScannerConsoleComponent> ent, ref ImplantScannerStartMessage args)
    {
        TryStartScan(ent.AsNullable(), args.Actor, args.Deep);
    }

    private void OnScanDoAfter(Entity<ImplantScannerConsoleComponent> ent, ref ImplantScannerDoAfterEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        FinishScan(ent, args.Target, ent.Comp.ScanUser ?? args.User, args.Deep, args.Cancelled);
    }

    private void FinishScan(
        Entity<ImplantScannerConsoleComponent> console,
        EntityUid? target,
        EntityUid user,
        bool deep,
        bool cancelled)
    {
        var capsule = console.Comp.Scanner;

        StopScan(console);

        if (capsule is { } capsuleUid && target is { } restoreTarget && !TerminatingOrDeleted(restoreTarget))
            RestoreBody(console, capsuleUid, restoreTarget);

        if (TerminatingOrDeleted(console.Owner))
            return;

        if (cancelled || target is not { } resultTarget || Deleted(resultTarget))
        {
            console.Comp.ResultTarget = null;
            console.Comp.Result = null;
            UpdateUi(console);
            return;
        }

        List<EntProtoId>? concealed = null;
        var concealMantisBlades = false;

        if (capsule is { } capsuleEntity
            && !Deleted(capsuleEntity)
            && TryComp(capsuleEntity, out ImplantScannerComponent? capsuleComp)
            && _proto.TryIndex(capsuleComp.Concealment, out var concealment))
        {
            concealed = concealment.Concealed;
            concealMantisBlades = concealment.ConcealMantisBlades;
        }

        console.Comp.ResultTarget = resultTarget;
        console.Comp.Result = _cyberwareScanner.BuildScanState(
            resultTarget,
            Exists(user) ? user : resultTarget,
            deep,
            concealed,
            concealMantisBlades);

        UpdateUi(console);
    }

    private void OnNewLink(Entity<ImplantScannerConsoleComponent> ent, ref NewLinkEvent args)
    {
        if (args.SinkPort != ImplantScannerPort || !TryComp(args.Source, out ImplantScannerComponent? scanner))
            return;

        if (scanner.Console is { } previousConsole
            && previousConsole != ent.Owner
            && TryComp(previousConsole, out ImplantScannerConsoleComponent? previousComp)
            && previousComp.Scanner == args.Source)
        {
            previousComp.Scanner = null;
        }

        ent.Comp.Scanner = args.Source;
        scanner.Console = ent.Owner;
    }

    private void OnPortDisconnected(Entity<ImplantScannerConsoleComponent> ent, ref PortDisconnectedEvent args)
    {
        if (args.Port != ImplantScannerPort)
            return;

        if (TryComp(args.RemovedPortUid, out ImplantScannerComponent? removed) && removed.Console == ent.Owner)
            removed.Console = null;

        if (ent.Comp.Scanner != args.RemovedPortUid)
            return;

        CancelScan(ent);
        ent.Comp.Scanner = null;
    }

    private void OnStrapped(Entity<ImplantScannerComponent> ent, ref StrappedEvent args)
    {
        if (ent.Comp.Console is not { } consoleUid
            || !TryComp(consoleUid, out ImplantScannerConsoleComponent? consoleComp))
            return;

        if (consoleComp.ResultTarget == args.Buckle.Owner)
            return;

        consoleComp.ResultTarget = null;
        consoleComp.Result = null;
        UpdateConsoleUi(ent.Owner);
    }

    private void OnBodyInserted(Entity<ImplantScannerComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID != ImplantScannerComponent.BodyContainerId)
            return;

        UpdateConsoleUi(ent.Owner);
    }

    private void OnBodyRemoved(Entity<ImplantScannerComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != ImplantScannerComponent.BodyContainerId
            || ent.Comp.Console is not { } consoleUid
            || !TryComp(consoleUid, out ImplantScannerConsoleComponent? consoleComp))
            return;

        var console = new Entity<ImplantScannerConsoleComponent>(consoleUid, consoleComp);
        if (consoleComp.Scanning && consoleComp.ScanTarget == args.Entity)
            CancelScan(console);
        else
            UpdateUi(console);
    }

    private void OnEjectVerb(Entity<ImplantScannerComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess
            || !args.CanInteract
            || !TryGetBodyContainer(ent, out var container)
            || container.ContainedEntity == null)
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Act = () => EjectBody(ent.AsNullable()),
            Category = VerbCategory.Eject,
            Text = Loc.GetString(EjectVerb),
            Priority = 1,
        });
    }

    private void UpdateConsoleUi(EntityUid capsule)
    {
        if (!TryComp(capsule, out ImplantScannerComponent? scanner)
            || scanner.Console is not { } consoleUid
            || !TryComp(consoleUid, out ImplantScannerConsoleComponent? consoleComp))
            return;

        UpdateUi(new Entity<ImplantScannerConsoleComponent>(consoleUid, consoleComp));
    }

    private void OnConsoleMapInit(Entity<ImplantScannerConsoleComponent> ent, ref MapInitEvent args)
    {
        if (!TryComp(ent.Owner, out DeviceLinkSinkComponent? sink))
            return;

        foreach (var source in sink.LinkedSources)
        {
            if (!TryComp(source, out ImplantScannerComponent? scanner))
                continue;

            ent.Comp.Scanner = source;
            scanner.Console = ent.Owner;
            return;
        }
    }

    private void OnConsoleTerminating(Entity<ImplantScannerConsoleComponent> ent, ref EntityTerminatingEvent args)
    {
        if (ent.Comp.Scanner is not { } capsule || !TryComp(capsule, out ImplantScannerComponent? scanner))
            return;

        var target = ent.Comp.ScanTarget;

        scanner.Console = null;

        if (ent.Comp.Scanning)
        {
            StopScan(ent);

            if (target is { } targetUid && !TerminatingOrDeleted(targetUid))
            {
                ExtractPatient(capsule, targetUid);
                SeatPatient(capsule, targetUid);
            }
        }
        else
        {
            _appearance.SetData(capsule, ImplantScannerVisuals.Scanning, false);
        }

        ent.Comp.Scanner = null;
    }

    private void CancelScan(Entity<ImplantScannerConsoleComponent> console)
    {
        var doAfter = console.Comp.ScanDoAfter;
        if (doAfter != null && _doAfter.IsRunning(doAfter))
        {
            _doAfter.Cancel(doAfter);
            return;
        }

        var user = console.Comp.ScanUser ?? console.Comp.ScanTarget ?? console.Owner;
        FinishScan(console, console.Comp.ScanTarget, user, console.Comp.Deep, cancelled: true);
    }

    private void StopScan(Entity<ImplantScannerConsoleComponent> console)
    {
        if (console.Comp.Scanner is { } capsule)
            _appearance.SetData(capsule, ImplantScannerVisuals.Scanning, false);

        console.Comp.Scanning = false;
        console.Comp.Deep = false;
        console.Comp.ScanTarget = null;
        console.Comp.ScanUser = null;
        console.Comp.ScanDoAfter = null;
        console.Comp.NextRadiationAt = TimeSpan.Zero;
        console.Comp.InsertTick = GameTick.Zero;
    }

    private void UpdateUi(Entity<ImplantScannerConsoleComponent> console)
    {
        var targetName = GetTargetName(console.Comp);

        if (console.Comp.Scanning || console.Comp.Result is not { } result)
        {
            _ui.SetUiState(console.Owner, CyberwareScannerUiKey.Key, new ImplantScannerConsoleUiState(
                console.Comp.Scanning,
                console.Comp.Deep,
                targetName,
                new List<string>(),
                CyberwareScannerSystem.LevelNone,
                0,
                0,
                0f,
                0f,
                0,
                false,
                null,
                null,
                false));

            return;
        }

        _ui.SetUiState(console.Owner, CyberwareScannerUiKey.Key, new ImplantScannerConsoleUiState(
            false,
            result.Deep,
            targetName,
            result.Implants,
            result.Level,
            (int) result.Risk,
            (int) result.CriticalLevel,
            result.WarningLevel,
            result.Threshold,
            result.ImplantCount,
            result.Adapting,
            result.PsychosisStage,
            result.CureProgress,
            true));
    }

    private string GetTargetName(ImplantScannerConsoleComponent console)
    {
        if (console.ScanTarget is { } target && !Deleted(target))
            return Name(target);

        if (console.Scanner is { } capsule && TryComp<StrapComponent>(capsule, out var strap))
        {
            foreach (var buckled in strap.BuckledEntities)
                return Name(buckled);
        }

        return string.Empty;
    }

    private static float GetRadiationPerSecond(ImplantScannerComponent scanner)
    {
        return scanner.DeepScanTime > TimeSpan.Zero
            ? scanner.RadiationDamage / (float) scanner.DeepScanTime.TotalSeconds
            : scanner.RadiationDamage;
    }
}

using Content.Goobstation.Shared.MantisBlades;
using Content.Server._Aquila.Cyberware.Components;
using Content.Server.Administration.Managers;
using Content.Shared._Aquila.Cyberware;
using Content.Shared._Aquila.Cyberware.Components;
using Content.Shared.Administration;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Cuffs.Components;
using Content.Shared.DoAfter;
using Content.Shared.IdentityManagement;
using Content.Shared.Implants.Components;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Standing;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.Cyberware;

/// <summary>
/// Ручной сканер имплантов: показывает импланты в теле, уровень кибернагрузки и признаки киберпсихоза.
/// </summary>
public sealed class CyberwareScannerSystem : EntitySystem
{
    private static readonly LocId CyberwareScannerDeepCooldown = "cyberware-scanner-deep-cooldown";
    private static readonly LocId CyberwareScannerBeingScanned = "cyberware-scanner-being-scanned";
    private static readonly LocId CyberwareScannerDeepStarted = "cyberware-scanner-deep-started";
    private static readonly LocId MantisBladeName = "cyberware-scanner-mantis-blade";

    public static readonly LocId LevelNone = "cyberware-scanner-level-none";
    private static readonly LocId LevelLow = "cyberware-scanner-level-low";
    private static readonly LocId LevelElevated = "cyberware-scanner-level-elevated";
    private static readonly LocId LevelHigh = "cyberware-scanner-level-high";
    private static readonly LocId LevelCritical = "cyberware-scanner-level-critical";

    [Dependency] private readonly IAdminManager _admin = default!;
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly CyberLoadSystem _cyberLoad = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly StandingStateSystem _standing = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CyberwareScannerComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<CyberwareScannerComponent, CyberwareScanDoAfterEvent>(OnScanDoAfter);
    }

    /// <summary>
    /// Начинает сканирование цели. Цель видит, что её сканируют, если сканирует не администратор.
    /// Если цель лежит или связана, сканирование будет глубоким: дольше, и опознаёт скрытые импланты.
    /// </summary>
    public bool TryStartScan(Entity<CyberwareScannerComponent?> scanner, EntityUid user, EntityUid target)
    {
        if (!Resolve(scanner, ref scanner.Comp)
            || !HasComp<BodyComponent>(target))
            return false;

        var deep = target != user && CanDeepScan(target);
        if (deep
            && TryComp<ImplantsIdentifiedComponent>(target, out var identified)
            && _timing.CurTime < identified.NextDeepScan)
        {
            deep = false;
            _popup.PopupEntity(Loc.GetString(CyberwareScannerDeepCooldown), target, user, PopupType.Medium);
        }

        var time = deep ? scanner.Comp.DeepScanTime : scanner.Comp.ScanTime;
        var doAfter = new DoAfterArgs(EntityManager, user, time, new CyberwareScanDoAfterEvent(deep), scanner.Owner, target: target, used: scanner.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        };

        if (!_doAfter.TryStartDoAfter(doAfter))
            return false;

        if (user != target && !_admin.HasAdminFlag(user, AdminFlags.Admin))
        {
            _popup.PopupEntity(Loc.GetString(CyberwareScannerBeingScanned, ("user", Identity.Entity(user, EntityManager))),
                target,
                target,
                PopupType.MediumCaution);
        }

        if (deep)
            _popup.PopupEntity(Loc.GetString(CyberwareScannerDeepStarted), target, user, PopupType.Medium);

        return true;
    }

    private bool CanDeepScan(EntityUid target)
    {
        return _standing.IsDown(target)
            || TryComp<CuffableComponent>(target, out var cuffs) && cuffs.CuffedHandCount > 0;
    }

    private void OnAfterInteract(Entity<CyberwareScannerComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled
            || !args.CanReach
            || args.Target is not { } target)
            return;

        args.Handled = TryStartScan(ent.AsNullable(), args.User, target);
    }

    private void OnScanDoAfter(Entity<CyberwareScannerComponent> ent, ref CyberwareScanDoAfterEvent args)
    {
        if (args.Cancelled
            || args.Handled
            || args.Target is not { } target)
            return;

        args.Handled = true;

        _proto.TryIndex(ent.Comp.Concealment, out var concealment);

        var state = BuildScanState(
            target,
            args.User,
            args.Deep,
            concealment?.Concealed,
            concealment?.ConcealMantisBlades ?? false,
            ent.Comp.DeepScanCooldown);

        _ui.SetUiState(ent.Owner, CyberwareScannerUiKey.Key, state);
        _ui.OpenUi(ent.Owner, CyberwareScannerUiKey.Key, args.User);
    }

    /// <summary>
    /// Собирает результат сканирования цели для окна сканера.
    /// Имплант-скрыватель заставляет сканер показать чистое тело, как будто имплантов нет.
    /// </summary>
    /// <param name="target">Кого сканируют.</param>
    /// <param name="user">Кто сканирует.</param>
    /// <param name="deep">Было ли сканирование глубоким.</param>
    /// <param name="concealed">Импланты, которые быстрый скан не опознаёт; null означает, что скрытых нет.</param>
    /// <param name="concealMantisBlades">Считаются ли клинки богомола скрытыми.</param>
    /// <param name="deepScanCooldown">Через сколько цель снова можно глубоко сканировать; null не назначает кулдаун.</param>
    public CyberwareScannerUiState BuildScanState(
        EntityUid target,
        EntityUid user,
        bool deep,
        List<EntProtoId>? concealed = null,
        bool concealMantisBlades = false,
        TimeSpan? deepScanCooldown = null)
    {
        var targetName = Identity.Name(target, EntityManager, user);

        if (!_cyberLoad.TryGetLoad(target, out var load))
        {
            return new CyberwareScannerUiState(
                targetName,
                deep,
                0,
                0f,
                CyberLoadComponent.DefaultCriticalLevel,
                CyberLoadComponent.DefaultWarningLevel,
                CyberLoadComponent.DefaultThreshold,
                LevelNone,
                false,
                new List<string>(),
                null,
                null);
        }

        if (HasConcealmentImplants(target))
        {
            return new CyberwareScannerUiState(
                targetName,
                false,
                0,
                0f,
                load.CriticalLevel,
                load.WarningLevel,
                load.Threshold,
                LevelNone,
                false,
                new List<string>(),
                null,
                null);
        }

        var names = new List<string>();
        var identified = GetIdentified(target, deep, deepScanCooldown);
        CollectImplants(target, deep, concealed, ref identified, names);
        CollectHiddenOrgans(target, deep, concealed, ref identified, names);
        CollectArmBlades(target, deep, concealMantisBlades, ref identified, names);

        LocId? stageName = null;
        float? cureProgress = null;
        if (TryComp<CyberpsychosisComponent>(target, out var psychosis)
            && !string.IsNullOrEmpty(psychosis.Stage.Id)
            && _proto.TryIndex(psychosis.Stage, out var stage))
        {
            stageName = stage.Name;
            if (psychosis.CureProgress > TimeSpan.Zero && psychosis.CureTime > TimeSpan.Zero)
                cureProgress = Math.Clamp((float) (psychosis.CureProgress / psychosis.CureTime), 0f, 1f);
        }

        return new CyberwareScannerUiState(
            targetName,
            deep,
            load.ImplantCount,
            _cyberLoad.GetRisk((target, load)),
            load.CriticalLevel,
            load.WarningLevel,
            load.Threshold,
            GetLevel((target, load)),
            load.Strain > 0f,
            names,
            stageName,
            cureProgress);
    }

    private bool HasConcealmentImplants(EntityUid target)
    {
        if (!_container.TryGetContainer(target, ImplanterComponent.ImplantSlotId, out var implants))
            return false;

        foreach (var implant in implants.ContainedEntities)
        {
            if (HasComp<ImplantConcealmentComponent>(implant))
                return true;
        }

        return false;
    }

    private ImplantsIdentifiedComponent? GetIdentified(EntityUid target, bool deep, TimeSpan? deepScanCooldown)
    {
        if (!deep)
            return CompOrNull<ImplantsIdentifiedComponent>(target);

        var identified = EnsureComp<ImplantsIdentifiedComponent>(target);
        if (deepScanCooldown is { } cooldown)
            identified.NextDeepScan = _timing.CurTime + cooldown;

        return identified;
    }

    private void CollectImplants(EntityUid target, bool deep, List<EntProtoId>? concealed, ref ImplantsIdentifiedComponent? identified, List<string> names)
    {
        if (!_container.TryGetContainer(target, ImplanterComponent.ImplantSlotId, out var implants))
            return;

        foreach (var implant in implants.ContainedEntities)
        {
            if (!HasComp<SubdermalImplantComponent>(implant))
                continue;

            if (!IdentifyImplant(target, implant, IsConcealed(concealed, implant), deep, ref identified))
                continue;

            names.Add(Name(implant));
        }
    }

    private void CollectHiddenOrgans(EntityUid target, bool deep, List<EntProtoId>? concealed, ref ImplantsIdentifiedComponent? identified, List<string> names)
    {
        foreach (var (organ, _, _) in _body.GetBodyOrganEntityComps<IdentificationRequiredComponent>(target))
        {
            if (!IdentifyImplant(target, organ, IsConcealed(concealed, organ), deep, ref identified))
                continue;

            names.Add(Name(organ));
        }
    }

    private void CollectArmBlades(EntityUid target, bool deep, bool concealMantisBlades, ref ImplantsIdentifiedComponent? identified, List<string> names)
    {
        foreach (var (arm, _, _) in _body.GetBodyChildrenOfTypeWithComponent<MantisBladeArmComponent>(target, BodyPartType.Arm))
        {
            if (!IdentifyImplant(target, arm, concealMantisBlades, deep, ref identified))
                continue;

            names.Add(Loc.GetString(MantisBladeName, ("arm", Name(arm))));
        }
    }

    private bool IdentifyImplant(EntityUid target, EntityUid implant, bool isConcealed, bool deep, ref ImplantsIdentifiedComponent? identified)
    {
        if (identified != null && identified.Identified.Contains(implant))
            return true;

        if (isConcealed && !deep)
            return false;

        identified ??= EnsureComp<ImplantsIdentifiedComponent>(target);
        identified.Identified.Add(implant);
        Dirty(target, identified);
        return true;
    }

    private bool IsConcealed(List<EntProtoId>? concealed, EntityUid implant)
    {
        if (concealed == null || MetaData(implant).EntityPrototype is not { } proto)
            return false;

        foreach (var (parent, _) in _proto.EnumerateAllParents<EntityPrototype>(proto.ID, true))
        {
            if (concealed.Contains(parent))
                return true;
        }

        return false;
    }

    private LocId GetLevel(Entity<CyberLoadComponent> ent)
    {
        var risk = _cyberLoad.GetRisk(ent.AsNullable());

        if (risk <= 0f)
            return LevelNone;

        if (risk < ent.Comp.WarningLevel)
            return LevelLow;

        if (risk < ent.Comp.Threshold)
            return LevelElevated;

        return risk < ent.Comp.CriticalLevel ? LevelHigh : LevelCritical;
    }
}

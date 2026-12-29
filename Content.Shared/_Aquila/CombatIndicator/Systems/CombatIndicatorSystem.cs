using Content.Shared._Shitmed.Medical.Surgery.Consciousness;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared._Aquila.CombatIndicator.Components;
using Content.Shared._Aquila.CombatIndicator.Events;
using Content.Shared._Aquila.CombatIndicator.Types;
using Content.Shared.ActionBlocker;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Bed.Sleep;
using Content.Shared.CombatMode;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.StatusIcon.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;

namespace Content.Shared._Aquila.CombatIndicator.Systems;

/// <summary>
/// Управляет ручным индикатором готовности к бою: тумблер, статус-иконка, звук и сброс при потере контроля.
/// </summary>
public sealed class CombatIndicatorSystem : EntitySystem
{
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly ActionBlockerSystem _actionBlocker = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CombatModeComponent, ComponentStartup>(OnCombatModeStartup);
        SubscribeLocalEvent<MindContainerComponent, MindAddedMessage>(OnMindAdded);
        SubscribeLocalEvent<MindContainerComponent, PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<CombatIndicatorComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<CombatIndicatorComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<CombatIndicatorComponent, CombatIndicatorToggleActionEvent>(OnToggleAction);
        SubscribeLocalEvent<CombatIndicatorComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<CombatIndicatorComponent, ConsciousnessUpdatedEvent>(OnConsciousnessUpdated);
        SubscribeLocalEvent<SleepingComponent, ComponentStartup>(OnSleepingStartup);
        SubscribeLocalEvent<CombatIndicatorComponent, PlayerDetachedEvent>(OnPlayerDetached);
        SubscribeLocalEvent<CombatIndicatorComponent, MindRemovedMessage>(OnMindRemoved);
    }

    /// <summary>
    /// Проверяет, включён ли индикатор боя у сущности.
    /// </summary>
    /// <param name="ent">Сущность с индикатором.</param>
    /// <returns>Истина, если индикатор включён.</returns>
    public bool IsActive(Entity<CombatIndicatorComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        return ent.Comp.IsActive;
    }

    /// <summary>
    /// Включает или выключает индикатор боя, обновляя действие, внешний вид и звук.
    /// </summary>
    /// <param name="ent">Сущность с индикатором.</param>
    /// <param name="active">Новое состояние индикатора.</param>
    public void SetActive(Entity<CombatIndicatorComponent?> ent, bool active)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        if (ent.Comp.IsActive == active)
            return;

        ent.Comp.IsActive = active;
        DirtyField(ent.Owner, ent.Comp, nameof(CombatIndicatorComponent.IsActive));
        _actions.SetToggled(ent.Comp.ToggleActionEntity, active);
        _appearance.SetData(ent.Owner, CombatIndicatorVisuals.Active, active);

        if (active)
            _audio.PlayPredicted(ent.Comp.ActivationSound, ent.Owner, ent.Owner);
    }

    private void OnCombatModeStartup(Entity<CombatModeComponent> ent, ref ComponentStartup args)
    {
        if (!CanShowIndicator(ent))
            return;

        EnsureIndicator(ent);
    }

    private void OnMindAdded(Entity<MindContainerComponent> ent, ref MindAddedMessage args)
    {
        if (!ent.Comp.HasMind)
            return;

        if (!CanShowIndicator(ent.Owner))
            return;

        EnsureIndicator(ent.Owner);
    }

    private void OnPlayerAttached(EntityUid uid, MindContainerComponent mindContainer, ref PlayerAttachedEvent args)
    {
        if (!mindContainer.HasMind)
            return;

        if (!CanShowIndicator(uid))
            return;

        EnsureIndicator(uid);
    }

    private void OnStartup(Entity<CombatIndicatorComponent> ent, ref ComponentStartup args)
    {
        EnsureComp<StatusIconComponent>(ent.Owner);
        EnsureComp<AppearanceComponent>(ent.Owner);
        EnsureToggleAction(ent);
    }

    private void OnShutdown(Entity<CombatIndicatorComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.ToggleActionEntity is { } action && TryComp<ActionComponent>(action, out var actionComp))
        {
            _actions.RemoveAction(ent.Owner, action);

            if (actionComp.Container == ent.Owner)
                QueueDel(action);
        }

        if (args.LifeStage < EntityLifeStage.Terminating)
            _appearance.RemoveData(ent.Owner, CombatIndicatorVisuals.Active);
    }

    private void OnToggleAction(Entity<CombatIndicatorComponent> ent, ref CombatIndicatorToggleActionEvent args)
    {
        if (args.Handled)
            return;

        if (!ent.Comp.IsActive && !CanActivate(ent.Owner))
            return;

        args.Handled = true;
        SetActive(ent.AsNullable(), !ent.Comp.IsActive);
    }

    private bool CanActivate(EntityUid uid)
    {
        if (!_actionBlocker.CanConsciouslyPerformAction(uid))
            return false;

        return !TryComp<ConsciousnessComponent>(uid, out var consciousness) || consciousness.IsConscious;
    }

    private void OnMobStateChanged(Entity<CombatIndicatorComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Alive)
            SetActive(ent.AsNullable(), false);
    }

    private void OnConsciousnessUpdated(Entity<CombatIndicatorComponent> ent, ref ConsciousnessUpdatedEvent args)
    {
        if (!args.IsConscious)
            SetActive(ent.AsNullable(), false);
    }

    private void OnSleepingStartup(Entity<SleepingComponent> ent, ref ComponentStartup args)
    {
        if (TryComp<CombatIndicatorComponent>(ent, out var indicator))
            SetActive(new Entity<CombatIndicatorComponent?>(ent.Owner, indicator), false);
    }

    private void OnPlayerDetached(Entity<CombatIndicatorComponent> ent, ref PlayerDetachedEvent args)
    {
        RemComp<CombatIndicatorComponent>(ent);
    }

    private void OnMindRemoved(Entity<CombatIndicatorComponent> ent, ref MindRemovedMessage args)
    {
        RemComp<CombatIndicatorComponent>(ent);
    }

    private void EnsureIndicator(EntityUid uid)
    {
        if (TryComp<CombatIndicatorComponent>(uid, out var indicator))
        {
            EnsureToggleAction((uid, indicator));
            return;
        }

        EnsureComp<CombatIndicatorComponent>(uid);
    }

    private void EnsureToggleAction(Entity<CombatIndicatorComponent> ent)
    {
        if (!CanShowIndicator(ent.Owner))
            return;

        if (ent.Comp.ToggleActionEntity is { } existing && TryComp<ActionComponent>(existing, out var existingAction))
        {
            if (existingAction.AttachedEntity == ent.Owner)
                return;

            if (existingAction.Container != ent.Owner)
                ent.Comp.ToggleActionEntity = null;
        }
        else
        {
            ent.Comp.ToggleActionEntity = null;
        }

        _actions.AddAction(ent.Owner, ref ent.Comp.ToggleActionEntity, ent.Comp.ToggleAction);
        DirtyField(ent.Owner, ent.Comp, nameof(CombatIndicatorComponent.ToggleActionEntity));
    }

    private bool CanShowIndicator(EntityUid uid)
    {
        if (!HasComp<ActorComponent>(uid))
            return false;

        if (!HasComp<CombatModeComponent>(uid))
            return false;

        if (!HasComp<ActionsComponent>(uid))
            return false;

        return HasMind(uid);
    }

    private bool HasMind(EntityUid uid)
    {
        if (!TryComp<MindContainerComponent>(uid, out var mind))
            return false;

        return mind.HasMind;
    }
}

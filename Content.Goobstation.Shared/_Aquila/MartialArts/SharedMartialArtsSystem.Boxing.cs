using Content.Goobstation.Common.MartialArts;
using Content.Goobstation.Shared.MartialArts.Components;
using Content.Goobstation.Shared.MartialArts.Events;
using Content.Shared.Damage;
using Content.Shared.Damage.Events;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Interaction.Events;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared.MartialArts;

public abstract partial class SharedMartialArtsSystem
{
    private static readonly EntProtoId BoxingSpeedEffect = "BoxingStatusEffectSpeed";
    private static readonly EntProtoId BoxingGuardEffect = "BoxingGuard";

    private void InitializeBoxing()
    {
        SubscribeLocalEvent<CanPerformComboComponent, BoxingDoublePerformedEvent>(OnBoxingDouble);
        SubscribeLocalEvent<CanPerformComboComponent, BoxingUppercutPerformedEvent>(OnBoxingUppercut);
        SubscribeLocalEvent<CanPerformComboComponent, BoxingGuardPerformedEvent>(OnBoxingGuard);
        SubscribeLocalEvent<CanPerformComboComponent, BoxingEarClapPerformedEvent>(OnBoxingEarClap);
        SubscribeLocalEvent<CanPerformComboComponent, BoxingEighthCountPerformedEvent>(OnBoxingEighthCount);

        SubscribeLocalEvent<GrantBoxingComponent, UseInHandEvent>(OnGrantCQCUse);

        SubscribeLocalEvent<MartialArtsKnowledgeComponent, AfterComboCheckEvent>(OnBoxingAttackPerformed);

        SubscribeLocalEvent<BoxingGuardComponent, DamageModifyEvent>(OnBoxingDamageModify);
        SubscribeLocalEvent<BoxingGuardComponent, BeforeStaminaDamageEvent>(OnBoxingBeforeStamina);
    }

    private void ApplyOrRefreshMoveSpeed(EntityUid uid, float multiplier, TimeSpan duration)
    {
        duration = TimeSpan.FromSeconds(Math.Clamp(duration.TotalSeconds, 0f, 5f));
        _movementMod.TryUpdateMovementSpeedModDuration(uid, BoxingSpeedEffect, duration, multiplier, multiplier);
    }

    private void OnBoxingAttackPerformed(Entity<MartialArtsKnowledgeComponent> ent, ref AfterComboCheckEvent args)
    {
        if (ent.Comp.MartialArtsForm != MartialArtsForms.Boxing
            || args.Type != ComboAttackType.Harm
            || args.Performer != args.Weapon
            || args.Target == args.Performer
            || !TryComp<MeleeWeaponComponent>(args.Weapon, out var melee)
            || !TryComp<CanPerformComboComponent>(ent, out var combo)
            || combo.LastAttacks.Count != 1)
            return;

        var fireRate = TimeSpan.FromSeconds(1f / _melee.GetAttackRate(args.Weapon, args.Performer, melee));
        var minFireRate = TimeSpan.FromSeconds(1f / 8f);

        if (fireRate.TotalSeconds - fireRate.TotalSeconds / 2f <= minFireRate.TotalSeconds)
            return;

        melee.NextAttack -= fireRate / 2f;
        Dirty(args.Weapon, melee);
    }

    private void OnBoxingDamageModify(Entity<BoxingGuardComponent> ent, ref DamageModifyEvent args)
    {
        if (ent.Comp.DamageMultiplier >= 1f)
            return;

        var modifierSet = new DamageModifierSet();
        foreach (var type in args.Damage.DamageDict.Keys)
            modifierSet.Coefficients[(ProtoId<DamageTypePrototype>) type] = ent.Comp.DamageMultiplier;

        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage, modifierSet);
    }

    private void OnBoxingBeforeStamina(Entity<BoxingGuardComponent> ent, ref BeforeStaminaDamageEvent args)
    {
        args.Value *= ent.Comp.StaminaResistance;
    }

    private void OnBoxingDouble(Entity<CanPerformComboComponent> ent, ref BoxingDoublePerformedEvent args)
    {
        if (!_proto.TryIndex(ent.Comp.BeingPerformed, out var proto)
            || !TryUseMartialArt(ent, proto, out var target, out _))
            return;

        var state = EnsureComp<BoxingComboStateComponent>(ent);

        if (state.DoublePerformed && _timing.CurTime <= state.DoubleExpire)
        {
            state.DoublePerformed = false;
            ent.Comp.LastAttacks.Clear();
            ent.Comp.LastAttacks.Add(ComboAttackType.Harm);
            Dirty(ent);
            Dirty(ent, state);
            return;
        }

        state.DoublePerformed = true;
        state.DoubleExpire = _timing.CurTime + TimeSpan.FromSeconds(5);
        Dirty(ent, state);

        ApplyOrRefreshMoveSpeed(ent, args.MoveSpeedMultiplier, args.MoveSpeedDuration);

        _audio.PlayPvs(args.Sound, target);
        ComboPopup(ent, target, proto.ID);
    }

    private void OnBoxingUppercut(Entity<CanPerformComboComponent> ent, ref BoxingUppercutPerformedEvent args)
    {
        if (!_proto.TryIndex(ent.Comp.BeingPerformed, out var proto)
            || !TryUseMartialArt(ent, proto, out var target, out var downed))
            return;

        if (TryComp<BoxingComboStateComponent>(ent, out var state))
        {
            state.DoublePerformed = false;
            state.DoubleExpire = TimeSpan.Zero;
            Dirty(ent, state);
        }

        if (downed)
        {
            _popupSystem.PopupEntity(Loc.GetString("martial-arts-fail-target-standing"), ent, ent);
            ent.Comp.LastAttacks.Clear();
            Dirty(ent);
            return;
        }

        var mapPos = _transform.GetMapCoordinates(ent).Position;
        var hitPos = _transform.GetMapCoordinates(target).Position;
        var dir = (hitPos - mapPos).Normalized();

        if (TryComp<PullableComponent>(target, out var pullable))
            _pulling.TryStopPull(target, pullable, ent, true);

        _stun.TryKnockdown(target, proto.ParalyzeTime, true, true, proto.DropItems);
        DoDamage(ent, target, proto.DamageType, proto.ExtraDamage, out _);
        _stamina.TakeStaminaDamage(target, proto.StaminaDamage, source: ent);
        _grabThrowing.Throw(target, ent, dir, proto.ThrownSpeed, behavior: proto.DropItems);

        _audio.PlayPvs(args.Sound, target);
        ComboPopup(ent, target, proto.ID);
        ent.Comp.LastAttacks.Clear();
    }

    private void OnBoxingGuard(Entity<CanPerformComboComponent> ent, ref BoxingGuardPerformedEvent args)
    {
        if (!_proto.TryIndex(ent.Comp.BeingPerformed, out var proto)
            || !TryUseMartialArt(ent, proto, out var target, out _))
            return;

        if (TryComp<BoxingComboStateComponent>(ent, out var state))
        {
            state.DoublePerformed = false;
            Dirty(ent, state);
        }

        _newStatus.TryUpdateStatusEffectDuration(ent, BoxingGuardEffect, args.GuardDuration);

        DoDamage(ent, target, proto.DamageType, proto.ExtraDamage, out _);
        _stamina.TakeStaminaDamage(target, proto.StaminaDamage, source: ent);

        _audio.PlayPvs(args.Sound, target);
        ComboPopup(ent, target, proto.ID);
        ent.Comp.LastAttacks.Clear();
    }

    private void OnBoxingEarClap(Entity<CanPerformComboComponent> ent, ref BoxingEarClapPerformedEvent args)
    {
        if (!_proto.TryIndex(ent.Comp.BeingPerformed, out var proto)
            || !TryUseMartialArt(ent, proto, out var target, out _))
            return;

        if (TryComp<BoxingComboStateComponent>(ent, out var state))
        {
            state.DoublePerformed = false;
            Dirty(ent, state);
        }

        _movementMod.TryUpdateMovementSpeedModDuration(target, MartsGenericSlow, args.SlowDownTime,
            args.WalkSpeedModifier, args.SprintSpeedModifier);
        _modifier.RefreshMovementSpeedModifiers(target);

        DoDamage(ent, target, proto.DamageType, proto.ExtraDamage, out _);
        _stamina.TakeStaminaDamage(target, proto.StaminaDamage, source: ent);

        _audio.PlayPvs(args.Sound, target);
        ComboPopup(ent, target, proto.ID);
        ent.Comp.LastAttacks.Clear();
    }

    private void OnBoxingEighthCount(Entity<CanPerformComboComponent> ent, ref BoxingEighthCountPerformedEvent args)
    {
        if (!_proto.TryIndex(ent.Comp.BeingPerformed, out var proto)
            || !TryUseMartialArt(ent, proto, out var target, out _)
            || target != ent.Owner)
            return;

        if (!_standingState.IsDown(ent.Owner))
        {
            _popupSystem.PopupEntity(Loc.GetString("boxing-count-fail-standing"), ent, ent);
            return;
        }

        if (TryComp<BoxingComboStateComponent>(ent, out var state))
        {
            state.DoublePerformed = false;
            Dirty(ent, state);
        }

        RemCompDeferred<KnockedDownComponent>(ent);
        _standingState.Stand(ent);
        _newStatus.TryUpdateStatusEffectDuration(ent, BoxingGuardEffect, args.GuardDuration);

        ent.Comp.LastAttacks.Clear();
    }
}

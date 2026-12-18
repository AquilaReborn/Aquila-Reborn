// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Nutrition;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Лечит съевшего еду с SotHealOnEaten: после последнего куска каждый вид урона уменьшается на заданное число.
/// </summary>
public sealed class SotHealOnEatenSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly IngestionSystem _ingestion = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotHealOnEatenComponent, IngestedEvent>(OnIngested);
    }

    private void OnIngested(Entity<SotHealOnEatenComponent> ent, ref IngestedEvent args)
    {
        // IngestedEvent приходит на каждый укус, а лечить нужно только когда еда съедена целиком.
        // К этому моменту съеденная часть уже отделена от раствора, поэтому пустота раствора надёжно говорит о последнем куске.
        if (!TryComp<EdibleComponent>(ent, out var edible) || !_ingestion.IsEmpty((ent.Owner, edible)))
            return;

        // args.Target - тот, кто ест; args.User - тот, кто кормит (это могут быть разные сущности).
        Heal(args.Target, ent.Comp.Amount, args.User);
    }

    private void Heal(EntityUid target, FixedPoint2 amount, EntityUid origin)
    {
        if (amount <= FixedPoint2.Zero || !TryComp<DamageableComponent>(target, out var damageable))
            return;

        // Все виды урона, которые поддерживает контейнер цели (в словаре они лежат даже с нулевым значением).
        var heal = new DamageSpecifier();
        foreach (var type in damageable.Damage.DamageDict.Keys)
        {
            heal.DamageDict[type] = -amount;
        }

        // Как в HealEvenly: лечим тело целиком, без учёта сопротивлений. Урон не уйдёт ниже нуля.
        _damageable.ChangeDamage(
            (target, damageable),
            heal,
            ignoreResistances: true,
            interruptsDoAfters: false,
            origin: origin,
            targetPart: TargetBodyPart.All,
            splitDamage: SplitDamageBehavior.SplitEnsureAllOrganic);
    }
}

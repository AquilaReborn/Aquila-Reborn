// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Nutrition;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;

namespace Content.Shared._Aquila.EventContent.Atlas739.Systems;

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
        // IngestedEvent fires on every bite, but healing should happen only when the food is fully eaten.
        // By then the eaten portion is already split out of the solution, so an empty solution means the last bite.
        if (!TryComp<EdibleComponent>(ent, out var edible) || !_ingestion.IsEmpty((ent.Owner, edible)))
            return;

        if (!TryComp<DamageableComponent>(args.Target, out var damageable))
            return;

        // args.Target is the eater; args.User is the one feeding (they can be different entities).
        TryHeal((args.Target, damageable), ent.Comp.Amount, args.User);
    }

    private bool TryHeal(Entity<DamageableComponent> target, FixedPoint2 amount, EntityUid origin)
    {
        if (!CanHeal(amount))
            return false;

        DoHeal(target.Owner, target.Comp, amount, origin);
        return true;
    }

    private static bool CanHeal(FixedPoint2 amount)
    {
        return amount > FixedPoint2.Zero;
    }

    private void DoHeal(EntityUid target, DamageableComponent damageable, FixedPoint2 amount, EntityUid origin)
    {
        // All damage types supported by the target's container (present in the dictionary even at zero).
        var heal = new DamageSpecifier();
        foreach (var type in damageable.Damage.DamageDict.Keys)
        {
            heal.DamageDict[type] = -amount;
        }

        // Like HealEvenly: heal the whole body without resistances. Damage never goes below zero.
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

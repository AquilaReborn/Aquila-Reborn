using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Bible;
using Content.Server.Heretic.Components;
using Content.Shared._Aquila.Heretic.Events;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;

namespace Content.Server.Heretic.EntitySystems;

public sealed partial class EldritchInfluenceSystem
{
    private void InitializeAquila()
    {
        SubscribeLocalEvent<EldritchInfluenceComponent, AfterInteractUsingEvent>(OnFractureBibleInteract);
        SubscribeLocalEvent<RealityFractureCleanseDoAfterEvent>(OnFractureCleanseDoAfter);
    }

    private void OnFractureBibleInteract(Entity<EldritchInfluenceComponent> ent, ref AfterInteractUsingEvent args)
    {
        if (args.Handled || !args.CanReach || !ent.Comp.Spent)
            return;

        if (!HasComp<BibleComponent>(args.Used))
            return;

        if (!HasComp<BibleUserComponent>(args.User))
            return;

        var doAfterArgs = new DoAfterArgs(EntityManager, args.User, ent.Comp.CleanseTime,
            new RealityFractureCleanseDoAfterEvent(), ent, target: ent, used: args.Used)
        {
            NeedHand = true,
            BreakOnHandChange = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            Broadcast = true,
        };

        args.Handled = _doafter.TryStartDoAfter(doAfterArgs);
    }

    private void OnFractureCleanseDoAfter(RealityFractureCleanseDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        if (!TryComp<EldritchInfluenceComponent>(target, out var influence) || !influence.Spent)
            return;

        _audio.PlayPvs(influence.CleanseSound, target);
        QueueDel(target);
        args.Handled = true;
    }
}

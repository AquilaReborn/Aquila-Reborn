using Content.Server._Aquila.Movement.Components;
using Content.Shared._Aquila.CCVars;
using Content.Shared._vg.TileMovement;
using Content.Shared.Ghost;
using Content.Shared.Mobs.Components;
using Robust.Shared.Configuration;

namespace Content.Server._Aquila.Movement;

/// <summary>
/// Включает и выключает потайловую ходьбу у всех мобов на сервере по CVar <see cref="AquilaCVars.TileMovement"/>.
/// Компонент выдаётся только этой системой, поэтому при выключении снимается только с помеченных сущностей.
/// </summary>
public sealed class TileMovementCvarSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, AquilaCVars.TileMovement, OnTileMovementChanged, true);
        SubscribeLocalEvent<MobStateComponent, ComponentStartup>(OnMobStateStartup);
    }

    private void OnTileMovementChanged(bool enabled)
    {
        if (enabled)
        {
            var mobs = AllEntityQuery<MobStateComponent>();
            while (mobs.MoveNext(out var uid, out _))
                EnableTileMovement(uid);

            return;
        }

        var marked = new List<EntityUid>();
        var query = AllEntityQuery<TileMovementCvarComponent>();
        while (query.MoveNext(out var uid, out _))
            marked.Add(uid);

        foreach (var uid in marked)
        {
            RemComp<TileMovementComponent>(uid);
            RemComp<TileMovementCvarComponent>(uid);
        }
    }

    private void OnMobStateStartup(Entity<MobStateComponent> ent, ref ComponentStartup args)
    {
        if (!_cfg.GetCVar(AquilaCVars.TileMovement))
            return;

        EnableTileMovement(ent.Owner);
    }

    private void EnableTileMovement(EntityUid uid)
    {
        if (HasComp<GhostComponent>(uid) || HasComp<TileMovementComponent>(uid))
            return;

        EnsureComp<TileMovementComponent>(uid);
        EnsureComp<TileMovementCvarComponent>(uid);
    }
}

// Работа выполнена Claude (Anthropic).

using Content.Server.Destructible;
using Content.Server.Destructible.Thresholds.Behaviors;
using Content.Shared._Aquila.EventContent.Atlas739.Components;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Запрет гиба для игроков фракций (флаг SotFaction.PreventGib).
///     Человек разрывается по порогу разрушения (Destructible) с поведением GibBehavior. При старте компонента
///     SotFaction мы убираем эти поведения из ЭКЗЕМПЛЯРА компонента Destructible владельца: прототип и остальные
///     существа не затрагиваются. Урон по-прежнему убивает, но тело остаётся целым.
///     Другие источники гиба (GibOnRoundEnd, экспериментальный телепортёр, прямые вызовы GibBody) не затронуты.
/// </summary>
public sealed class SotFactionSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotFactionComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(Entity<SotFactionComponent> ent, ref ComponentStartup args)
    {
        if (!ent.Comp.PreventGib || !TryComp<DestructibleComponent>(ent, out var destructible))
            return;

        foreach (var threshold in destructible.Thresholds)
        {
            threshold.Behaviors.RemoveAll(behavior => behavior is GibBehavior);
        }
    }
}

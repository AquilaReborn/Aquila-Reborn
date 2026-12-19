// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared.Examine;

namespace Content.Shared._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Общая часть знаков дока: хранит состояние и передаёт его в спрайт (Appearance).
///     Сигналы от шлюзов обрабатывает серверная SotDockSignSystem.
/// </summary>
public abstract class SharedSotDockSignSystem : EntitySystem
{
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;

    private static readonly LocId OccupiedExamineMessage = "sot-dock-sign-examine-occupied";
    private static readonly LocId FreeExamineMessage = "sot-dock-sign-examine-free";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotDockSignComponent, ExaminedEvent>(OnExamined);
    }

    /// <summary>
    ///     К описанию знака добавляется строка о состоянии дока. Берётся из Appearance, а не из компонента,
    ///     потому что Appearance синхронизируется с клиентом, а Occupied нет.
    /// </summary>
    private void OnExamined(Entity<SotDockSignComponent> ent, ref ExaminedEvent args)
    {
        _appearance.TryGetData<bool>(ent, SotDockSignVisuals.Occupied, out var occupied);

        args.PushMarkup(Loc.GetString(occupied
            ? OccupiedExamineMessage
            : FreeExamineMessage));
    }

    /// <summary>Меняет показание знака. Ничего не делает, если оно не изменилось.</summary>
    public void SetOccupied(Entity<SotDockSignComponent> sign, bool occupied)
    {
        if (sign.Comp.Occupied == occupied)
            return;

        sign.Comp.Occupied = occupied;
        _appearance.SetData(sign, SotDockSignVisuals.Occupied, occupied);
    }
}

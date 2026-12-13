// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Examine;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Общая часть знаков дока: хранит состояние и передаёт его в спрайт (Appearance).
///     Сигналы от шлюзов обрабатывает серверная SotDockSignSystem.
/// </summary>
public abstract class SharedSotDockSignSystem : EntitySystem
{
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;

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
            ? "sot-dock-sign-examine-occupied"
            : "sot-dock-sign-examine-free"));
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

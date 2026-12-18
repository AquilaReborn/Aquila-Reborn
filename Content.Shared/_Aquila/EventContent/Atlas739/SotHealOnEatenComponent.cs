// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.FixedPoint;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Еда, которая после того, как её съели целиком, лечит съевшего: каждый вид урона на заданное количество.
///     Лечится тот, кто ест (а не тот, кто кормит), поэтому насильно накормленный тоже вылечится.
///     Работает на сущностях с EdibleComponent. Лечение идёт один раз, когда съеден последний кусок.
///
///     Пример для прототипа еды:
///       - type: SotHealOnEaten
///         amount: 10          # каждый вид урона (Blunt, Heat, Poison и т.д.) уменьшится на 10
/// </summary>
[RegisterComponent, Access(typeof(SotHealOnEatenSystem))]
public sealed partial class SotHealOnEatenComponent : Component
{
    /// <summary>На сколько вылечить КАЖДЫЙ вид урона. Меньше нуля и ноль ничего не лечат.</summary>
    [DataField(required: true)]
    public FixedPoint2 Amount;
}

// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Aquila.EventContent.Atlas739.Components;

/// <summary>
///     Маркер для дверей SoT, построенных на материальных дверях (SotDoorBase). Клиент подставляет таким дверям
///     анимацию отказа. Без неё при попытке открыть дверь без доступа клиент пытался проиграть пустую анимацию
///     и падал, потому что анимацию отказа создаёт только AirlockSystem для компонента Airlock, а у материальных дверей его нет.
/// </summary>
[RegisterComponent]
public sealed partial class SotDoorDenyAnimationComponent : Component
{
}

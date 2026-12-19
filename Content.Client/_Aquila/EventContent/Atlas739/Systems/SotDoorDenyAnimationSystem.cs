// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared.Doors.Components;
using Robust.Client.Animations;

namespace Content.Client._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Даёт дверям SoT на основе материальных дверей анимацию отказа. DoorSystem при отказе в доступе проигрывает
///     DoorComponent.DenyingAnimation, но заполняет её только AirlockSystem (для компонента Airlock). У наших дверей
///     Airlock нет, поэтому анимация оставалась пустой (null) и вызывала ошибку.
///     Анимация намеренно пустая (у спрайтов материальных дверей нет состояния отказа), а обратную связь даёт звук отказа.
/// </summary>
public sealed class SotDoorDenyAnimationSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        // Startup идёт после ComponentInit, где DoorSystem готовит остальные анимации.
        SubscribeLocalEvent<SotDoorDenyAnimationComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(Entity<SotDoorDenyAnimationComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<DoorComponent>(ent, out var door))
            return;

        door.DenyingAnimation = new Animation
        {
            Length = door.DenyDuration
        };
    }
}

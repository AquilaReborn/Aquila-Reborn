// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.DeviceLinking.Systems;
using Content.Server.Shuttles.Components;
using Content.Shared._Aquila.EventContent.Atlas739;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.DeviceNetwork;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.EventContent.Atlas739;

/// <summary>
///     Знаки дока SoT. Знак привязывается мультитулом к стыковочному шлюзу (порт DockStatus), и меняет спрайт:
///     «свободен», пока к шлюзу ничего не пристыковано, и «занят», когда пристыкован корабль.
///     Сигнал меняет знак сразу, а раз в полсекунды состояние сверяется с самими шлюзами
///     (иначе знак не узнал бы о корабле, стоящем в доке с начала раунда, и ошибся бы при нескольких шлюзах).
/// </summary>
public sealed class SotDockSignSystem : SharedSotDockSignSystem
{
    [Dependency] private readonly DeviceLinkSystem _deviceLink = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(0.5);
    private TimeSpan _nextUpdate;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotDockSignComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<SotDockSignComponent, SignalReceivedEvent>(OnSignalReceived);
    }

    private void OnInit(Entity<SotDockSignComponent> ent, ref ComponentInit args)
    {
        _deviceLink.EnsureSinkPorts(ent, ent.Comp.StatusPort);
    }

    private void OnSignalReceived(Entity<SotDockSignComponent> ent, ref SignalReceivedEvent args)
    {
        if (args.Port != ent.Comp.StatusPort)
            return;

        var state = SignalState.Momentary;
        args.Data?.TryGetValue(DeviceNetworkConstants.LogicState, out state);

        if (state == SignalState.High)
            SetOccupied(ent, true);
        else if (state == SignalState.Low)
            SetOccupied(ent, false);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;

        _nextUpdate = now + UpdateInterval;

        // Знаки, к которым привязан хотя бы один занятый шлюз.
        var occupied = new HashSet<EntityUid>();
        var docks = EntityQueryEnumerator<DockingSignalControlComponent, DockingComponent, DeviceLinkSourceComponent>();
        while (docks.MoveNext(out var dockUid, out var control, out var dock, out var source))
        {
            if (!dock.Docked)
                continue;

            foreach (var sink in _deviceLink.GetLinkedSinks((dockUid, source), control.DockStatusSignalPort))
            {
                occupied.Add(sink);
            }
        }

        var signs = EntityQueryEnumerator<SotDockSignComponent>();
        while (signs.MoveNext(out var signUid, out var sign))
        {
            SetOccupied((signUid, sign), occupied.Contains(signUid));
        }
    }
}

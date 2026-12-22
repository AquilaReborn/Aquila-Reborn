// Работа выполнена Claude (Anthropic).

using Content.Server.DeviceLinking.Systems;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Events;
using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Systems;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Знаки дока SoT. Знак привязывается мультитулом к стыковочному шлюзу (порт DockStatus), и меняет спрайт:
///     "свободен", пока к шлюзу ничего не пристыковано, и "занят", когда пристыкован корабль.
///     Состояние знака пересчитывается по событиям стыковки, привязки портов и появления знака или шлюза.
/// </summary>
public sealed class SotDockSignSystem : SharedSotDockSignSystem
{
    [Dependency] private readonly DeviceLinkSystem _deviceLink = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotDockSignComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<SotDockSignComponent, ComponentStartup>(OnSignStartup);
        SubscribeLocalEvent<SotDockSignComponent, MapInitEvent>(OnSignMapInit);
        SubscribeLocalEvent<SotDockSignComponent, SignalReceivedEvent>(OnSignalReceived);
        SubscribeLocalEvent<SotDockSignComponent, NewLinkEvent>(OnNewLink);
        SubscribeLocalEvent<SotDockSignComponent, PortDisconnectedEvent>(OnPortDisconnected);
        SubscribeLocalEvent<DockingSignalControlComponent, ComponentStartup>(OnDockStartup);
        SubscribeLocalEvent<DockingSignalControlComponent, ComponentShutdown>(OnDockShutdown);
        SubscribeLocalEvent<DockEvent>(OnDocked);
        SubscribeLocalEvent<UndockEvent>(OnUndocked);
    }

    private void OnInit(Entity<SotDockSignComponent> ent, ref ComponentInit args)
    {
        _deviceLink.EnsureSinkPorts(ent, ent.Comp.StatusPort);
    }

    private void OnSignStartup(Entity<SotDockSignComponent> ent, ref ComponentStartup args)
    {
        RefreshSign(ent);
    }

    private void OnSignMapInit(Entity<SotDockSignComponent> ent, ref MapInitEvent args)
    {
        RefreshSign(ent);
    }

    private void OnDockStartup(Entity<DockingSignalControlComponent> ent, ref ComponentStartup args)
    {
        RefreshAllSigns();
    }

    private void OnDockShutdown(Entity<DockingSignalControlComponent> ent, ref ComponentShutdown args)
    {
        RefreshAllSigns();
    }

    private void OnDocked(DockEvent args)
    {
        RefreshAllSigns();
    }

    private void OnUndocked(UndockEvent args)
    {
        RefreshAllSigns();
    }

    private void OnSignalReceived(Entity<SotDockSignComponent> ent, ref SignalReceivedEvent args)
    {
        if (args.Port != ent.Comp.StatusPort)
            return;

        RefreshSign(ent);
    }

    private void OnNewLink(Entity<SotDockSignComponent> ent, ref NewLinkEvent args)
    {
        if (args.Sink != ent.Owner || args.SinkPort != ent.Comp.StatusPort)
            return;

        RefreshSign(ent);
    }

    private void OnPortDisconnected(Entity<SotDockSignComponent> ent, ref PortDisconnectedEvent args)
    {
        if (args.Port != ent.Comp.StatusPort)
            return;

        // The link is removed from LinkedPorts after this event, so ignore the disconnecting source here.
        SetOccupied(ent, IsOccupied(ent.Owner, ent.Comp, args.RemovedPortUid));
    }

    private void RefreshAllSigns()
    {
        var signs = EntityQueryEnumerator<SotDockSignComponent>();
        while (signs.MoveNext(out var signUid, out var sign))
        {
            SetOccupied((signUid, sign), IsOccupied(signUid, sign));
        }
    }

    private void RefreshSign(Entity<SotDockSignComponent> sign)
    {
        SetOccupied(sign, IsOccupied(sign.Owner, sign.Comp));
    }

    private bool IsOccupied(EntityUid signUid, SotDockSignComponent sign, EntityUid? ignoredDock = null)
    {
        var docks = EntityQueryEnumerator<DockingSignalControlComponent, DockingComponent, DeviceLinkSourceComponent>();
        while (docks.MoveNext(out var dockUid, out var control, out var dock, out var source))
        {
            if (dockUid == ignoredDock || !dock.Docked)
                continue;

            var links = _deviceLink.GetLinks(dockUid, signUid, source);
            if (links.Count == 0)
                continue;

            foreach (var (sourcePort, sinkPort) in links)
            {
                if (sourcePort == control.DockStatusSignalPort && sinkPort == sign.StatusPort)
                    return true;
            }
        }

        return false;
    }
}

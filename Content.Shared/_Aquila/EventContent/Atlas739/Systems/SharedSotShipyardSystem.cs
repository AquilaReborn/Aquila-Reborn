// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared.Popups;
using Content.Shared.UserInterface;

namespace Content.Shared._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Общая часть верфи SoT: консоль открывается только игроками своей фракции
///     (работает и на клиенте, и на сервере, как у песочных часов).
///     Вся логика покупки лежит в серверной SotShipyardSystem.
/// </summary>
public abstract class SharedSotShipyardSystem : EntitySystem
{
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    protected static readonly LocId WrongFactionMessage = "sot-shipyard-popup-wrong-faction";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotShipyardConsoleComponent, ActivatableUIOpenAttemptEvent>(OnOpenAttempt);
    }

    /// <summary>true, если у игрока есть SotFaction и она совпадает со стороной.</summary>
    public bool IsOwnFaction(Entity<SotFactionComponent?> user, SotSide side)
    {
        if (!Resolve(user, ref user.Comp, false))
            return false;

        return user.Comp.Side == side;
    }

    private void OnOpenAttempt(EntityUid uid, SotShipyardConsoleComponent comp, ActivatableUIOpenAttemptEvent args)
    {
        if (args.Cancelled || IsOwnFaction(args.User, comp.Side))
            return;

        args.Cancel();

        if (args.Silent)
            return;

        _popup.PopupClient(Loc.GetString(WrongFactionMessage), uid, args.User);
    }
}

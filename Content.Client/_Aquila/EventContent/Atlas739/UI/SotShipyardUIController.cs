using System.Linq;
using Content.Client.Stylesheets;
using Content.Shared._Aquila.EventContent.Atlas739.Prototypes;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared._Aquila.EventContent.Atlas739.UI;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.Controllers;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using static Robust.Client.UserInterface.Control;

namespace Content.Client._Aquila.EventContent.Atlas739.UI;

/// <summary>
///     Хранит состояние окна верфи SoT и перестраивает его при получении нового состояния от сервера.
/// </summary>
public sealed class SotShipyardUIController : UIController
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private static readonly LocId BalanceText = "sot-shipyard-balance";
    private static readonly LocId BalanceNoneText = "sot-shipyard-balance-none";
    private static readonly LocId DockMissingText = "sot-shipyard-dock-missing";
    private static readonly LocId DockFreeText = "sot-shipyard-dock-free";
    private static readonly LocId DockOccupiedText = "sot-shipyard-dock-occupied";
    private static readonly LocId ProposalText = "sot-shipyard-proposal";
    private static readonly LocId ActionBuyText = "sot-shipyard-action-buy";
    private static readonly LocId ActionRecreateText = "sot-shipyard-action-recreate";
    private static readonly LocId ActionSellText = "sot-shipyard-action-sell";
    private static readonly LocId VoteText = "sot-shipyard-button-vote";
    private static readonly LocId VoteRevokeText = "sot-shipyard-button-vote-revoke";
    private static readonly LocId CancelText = "sot-shipyard-button-cancel";
    private static readonly LocId VotesText = "sot-shipyard-votes";
    private static readonly LocId VotesWaitText = "sot-shipyard-votes-wait";
    private static readonly LocId TabBuyText = "sot-shipyard-tab-buy";
    private static readonly LocId TabShipsText = "sot-shipyard-tab-ships";
    private static readonly LocId IdOptionText = "sot-shipyard-id-option";
    private static readonly LocId IdLabelText = "sot-shipyard-id-label";
    private static readonly LocId IdNoneText = "sot-shipyard-id-none";
    private static readonly LocId BuyButtonText = "sot-shipyard-button-buy";
    private static readonly LocId RecreateButtonText = "sot-shipyard-button-recreate";
    private static readonly LocId SellButtonText = "sot-shipyard-button-sell";
    private static readonly LocId VesselRowText = "sot-shipyard-vessel-row";
    private static readonly LocId SizeSmallText = "sot-shipyard-size-small";
    private static readonly LocId SizeMediumText = "sot-shipyard-size-medium";
    private static readonly LocId SizeLargeText = "sot-shipyard-size-large";
    private static readonly LocId ShipDockedText = "sot-shipyard-ship-docked";
    private static readonly LocId ShipAwayText = "sot-shipyard-ship-away";
    private static readonly LocId ShipsNoneText = "sot-shipyard-ships-none";
    private static readonly LocId ShipRowText = "sot-shipyard-ship-row";
    private static readonly LocId UnknownVesselText = "sot-shipyard-vessel-unknown";

    private readonly Dictionary<SotShipyardWindow, SotShipyardWindowSession> _sessions = new();

    /// <summary>
    ///     Подключает окно верфи к контроллеру и задаёт начальные подписи вкладок.
    /// </summary>
    /// <param name="window">Окно, открытое для консоли верфи.</param>
    public void Attach(SotShipyardWindow window)
    {
        if (_sessions.ContainsKey(window))
            return;

        var session = new SotShipyardWindowSession();
        Action closeHandler = () => Release(window);
        session.CloseHandler = closeHandler;
        window.OnClose += closeHandler;
        _sessions.Add(window, session);

        TabContainer.SetTabTitle(window.BuyTab, Loc.GetString(TabBuyText));
        TabContainer.SetTabTitle(window.ShipsTab, Loc.GetString(TabShipsText, ("count", 0)));
    }

    /// <summary>
    ///     Применяет новое состояние верфи и перестраивает содержимое окна.
    /// </summary>
    /// <param name="window">Окно, которому принадлежит состояние.</param>
    /// <param name="state">Новое состояние от сервера.</param>
    public void UpdateState(SotShipyardWindow window, SotShipyardBuiState state)
    {
        if (!_sessions.TryGetValue(window, out var session))
            return;

        foreach (var (key, collapsible) in session.Collapsibles)
        {
            if (collapsible.BodyVisible)
                session.Expanded.Add(key);
            else
                session.Expanded.Remove(key);
        }

        session.Collapsibles.Clear();

        RefreshHeader(window, state);
        RefreshVessels(window, session, state);
        RefreshShips(window, session, state);
    }

    /// <summary>
    ///     Отключает окно верфи от контроллера и очищает его состояние.
    /// </summary>
    /// <param name="window">Закрытое окно верфи.</param>
    public void Release(SotShipyardWindow window)
    {
        if (!_sessions.Remove(window, out var session))
            return;

        if (session.CloseHandler != null)
            window.OnClose -= session.CloseHandler;

        session.Collapsibles.Clear();
        session.ChosenShipIds.Clear();
        session.Expanded.Clear();
    }

    private void RefreshHeader(SotShipyardWindow window, SotShipyardBuiState state)
    {
        window.BalanceLabel.Text = state.HasAccount
            ? Loc.GetString(BalanceText, ("balance", state.Balance))
            : Loc.GetString(BalanceNoneText);

        window.DockLabel.Text = Loc.GetString(DockText(state.Dock));

        var hasProposal = state.ProposalAction != null;
        window.ProposalBox.Visible = hasProposal;
        if (!hasProposal)
            return;

        window.ProposalLabel.SetMessage(FormattedMessage.FromUnformatted(Loc.GetString(
            ProposalText,
            ("name", state.ProposerName),
            ("action", DescribeProposal(state)))));

        window.VotesBar.Value = state.Required <= 0 ? 0f : Math.Clamp(state.Votes / (float) state.Required, 0f, 1f);
        window.VotesLabel.Text = FormatVotes(state, _timing.CurTime);
        window.VoteButton.Text = Loc.GetString(LocalPlayerVoted(state) ? VoteRevokeText : VoteText);
        window.CancelButton.Text = Loc.GetString(CancelText);
    }

    private string DescribeProposal(SotShipyardBuiState state)
    {
        var id = state.ProposalShipId ?? string.Empty;
        switch (state.ProposalAction)
        {
            case SotShipyardAction.Buy:
            {
                SotVesselPrototype? vessel = null;
                if (state.ProposalVessel != null)
                    _proto.TryIndex<SotVesselPrototype>(state.ProposalVessel, out vessel);

                var vesselName = vessel != null
                    ? Loc.GetString(vessel.Name)
                    : Loc.GetString(UnknownVesselText);
                return Loc.GetString(ActionBuyText, ("vessel", vesselName), ("id", id));
            }
            case SotShipyardAction.Recreate:
                return Loc.GetString(ActionRecreateText, ("id", id));
            case SotShipyardAction.Sell:
                return Loc.GetString(ActionSellText, ("id", id));
            default:
                return string.Empty;
        }
    }

    /// <summary>Вкладка покупки: каждый корабль каталога раскрывается в меню с выбором ID и кнопкой покупки.</summary>
    private void RefreshVessels(SotShipyardWindow window, SotShipyardWindowSession session, SotShipyardBuiState state)
    {
        window.VesselList.RemoveAllChildren();

        var canBuy = state.HasAccount
                     && !state.Busy
                     && state.Dock == SotShipyardDockStatus.Free
                     && state.FreeShipIds.Count > 0;

        var freeIds = state.FreeShipIds;
        foreach (var vessel in _proto.EnumeratePrototypes<SotVesselPrototype>()
                     .Where(v => v.Side == state.Side)
                     .OrderBy(v => v.Size)
                     .ThenBy(v => v.Price)
                     .ThenBy(v => v.ID))
        {
            var vesselId = vessel.ID;
            var body = CreateBodyBox();

            var option = new OptionButton { HorizontalExpand = true };
            var chosen = session.ChosenShipIds.GetValueOrDefault(vesselId);
            var selectedIndex = chosen != null ? freeIds.IndexOf(chosen) : -1;
            if (selectedIndex < 0 && freeIds.Count > 0)
                selectedIndex = 0;

            for (var i = 0; i < freeIds.Count; i++)
            {
                option.AddItem(Loc.GetString(IdOptionText, ("id", freeIds[i])), i);
            }

            if (selectedIndex >= 0)
            {
                option.SelectId(selectedIndex);
                session.ChosenShipIds[vesselId] = freeIds[selectedIndex];
            }
            else
            {
                session.ChosenShipIds.Remove(vesselId);
            }

            option.OnItemSelected += args =>
            {
                if (!option.TrySelectId(args.Id))
                    return;

                if (args.Id >= 0 && args.Id < freeIds.Count)
                    session.ChosenShipIds[vesselId] = freeIds[args.Id];
            };

            body.AddChild(new Label { Text = Loc.GetString(freeIds.Count > 0 ? IdLabelText : IdNoneText) });
            if (freeIds.Count > 0)
                body.AddChild(option);

            var button = new Button
            {
                Text = Loc.GetString(BuyButtonText),
                Disabled = !canBuy || state.Balance < vessel.Price,
                HorizontalExpand = true,
            };
            button.OnPressed += _ =>
            {
                var index = option.SelectedId;
                if (index < 0 || index >= freeIds.Count)
                    return;

                window.RequestAction(SotShipyardAction.Buy, vesselId, freeIds[index]);
            };
            body.AddChild(button);

            var title = Loc.GetString(VesselRowText,
                ("name", Loc.GetString(vessel.Name)),
                ("size", Loc.GetString(SizeText(vessel.Size))),
                ("price", vessel.Price));

            window.VesselList.AddChild(MakeCollapsible(session, $"v:{vesselId}", title, body, vessel.Description));
        }
    }

    /// <summary>Вкладка "Мои корабли": каждый корабль раскрывается в меню с действиями.</summary>
    private void RefreshShips(SotShipyardWindow window, SotShipyardWindowSession session, SotShipyardBuiState state)
    {
        window.ShipList.RemoveAllChildren();
        TabContainer.SetTabTitle(window.ShipsTab, Loc.GetString(TabShipsText, ("count", state.Ships.Count)));

        if (state.Ships.Count == 0)
        {
            window.ShipList.AddChild(new Label
            {
                Text = Loc.GetString(ShipsNoneText),
                HorizontalAlignment = HAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0),
            });
            return;
        }

        foreach (var ship in state.Ships)
        {
            var shipId = ship.ShipId;
            _ = _proto.TryIndex<SotVesselPrototype>(ship.Vessel, out var vessel);
            var name = vessel != null
                ? Loc.GetString(vessel.Name)
                : Loc.GetString(UnknownVesselText);

            var fee = (int) Math.Ceiling(ship.Price * state.RecreateFeeRate);
            var refund = (int) (ship.Price * state.SellRate);

            var body = CreateBodyBox();

            var dockLabel = new Label
            {
                Text = Loc.GetString(ship.Docked ? ShipDockedText : ShipAwayText),
            };
            dockLabel.AddStyleClass(StyleClass.LabelSubText);
            body.AddChild(dockLabel);

            var recreate = new Button
            {
                Text = Loc.GetString(RecreateButtonText, ("price", fee)),
                Disabled = state.Busy || !ship.Docked || state.Balance < fee,
                HorizontalExpand = true,
            };
            recreate.OnPressed += _ => window.RequestAction(SotShipyardAction.Recreate, null, shipId);
            body.AddChild(recreate);

            var sell = new Button
            {
                Text = Loc.GetString(SellButtonText, ("price", refund)),
                Disabled = state.Busy,
                HorizontalExpand = true,
            };
            sell.OnPressed += _ => window.RequestAction(SotShipyardAction.Sell, null, shipId);
            body.AddChild(sell);

            var title = Loc.GetString(ShipRowText, ("id", shipId), ("name", name));
            window.ShipList.AddChild(MakeCollapsible(session, $"s:{shipId}", title, body, vessel?.Description));
        }
    }

    /// <summary>
    ///     Меню-"вкладка" корабля. Описание корабля показывается подсказкой при наведении на заголовок,
    ///     а не внутри меню, потому что оно может быть очень длинным.
    /// </summary>
    private Collapsible MakeCollapsible(SotShipyardWindowSession session, string key, string title, Control content, LocId? description)
    {
        var heading = new CollapsibleHeading(title);
        heading.AddStyleClass(ContainerButton.StyleClassButton);
        heading.MinHeight = 32;
        heading.Label.HorizontalExpand = true;
        heading.Label.ClipText = true;

        if (description is { } descriptionId)
        {
            var tooltip = new Tooltip { MaxWidth = 420f };
            tooltip.SetMessage(FormattedMessage.FromUnformatted(Loc.GetString(descriptionId)));
            heading.TooltipSupplier = _ => tooltip;
        }

        var body = new CollapsibleBody();
        body.AddChild(content);

        var collapsible = new Collapsible(heading, body)
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            BodyVisible = session.Expanded.Contains(key),
        };

        session.Collapsibles[key] = collapsible;
        return collapsible;
    }

    private static BoxContainer CreateBodyBox()
    {
        return new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 4,
            Margin = new Thickness(8, 4, 8, 4),
        };
    }

    private bool LocalPlayerVoted(SotShipyardBuiState state)
    {
        if (_player.LocalEntity is not { } local)
            return false;

        return state.Voters.Contains(EntityManager.GetNetEntity(local));
    }

    private static LocId DockText(SotShipyardDockStatus dock)
    {
        return dock switch
        {
            SotShipyardDockStatus.Missing => DockMissingText,
            SotShipyardDockStatus.Free => DockFreeText,
            SotShipyardDockStatus.Occupied => DockOccupiedText,
            _ => DockMissingText,
        };
    }

    private static LocId SizeText(SotVesselSize size)
    {
        return size switch
        {
            SotVesselSize.Small => SizeSmallText,
            SotVesselSize.Medium => SizeMediumText,
            SotVesselSize.Large => SizeLargeText,
            _ => SizeSmallText,
        };
    }

    /// <summary>Строка под полосой голосов. Если большинство уже есть, но минимальное время ещё не прошло, показывает ожидание.</summary>
    private string FormatVotes(SotShipyardBuiState state, TimeSpan now)
    {
        if (state.Votes >= state.Required && state.ProposalReadyAt is { } ready && ready > now)
        {
            var wait = Math.Max(1, (int) Math.Ceiling((ready - now).TotalSeconds));
            return Loc.GetString(VotesWaitText, ("votes", state.Votes), ("required", state.Required), ("seconds", wait));
        }

        return Loc.GetString(VotesText, ("votes", state.Votes), ("required", state.Required), ("seconds", RemainingSeconds(state, now)));
    }

    private static int RemainingSeconds(SotShipyardBuiState state, TimeSpan now)
    {
        if (state.ProposalExpires is not { } expires)
            return 0;

        return Math.Max(0, (int) Math.Ceiling((expires - now).TotalSeconds));
    }
}

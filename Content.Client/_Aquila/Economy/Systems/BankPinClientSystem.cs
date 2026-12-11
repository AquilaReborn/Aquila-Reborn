using Content.Client.Gameplay;
using Content.Shared._Aquila.Economy.Events;
using Robust.Client.State;
using Robust.Shared.Player;

namespace Content.Client._Aquila.Economy.Systems;

/// <summary>
/// Сообщает серверу, что клиент вошёл в игру и готов принять PIN счёта: только после этого сервер показывает попап,
/// иначе при позднем подключении он теряется во время загрузки.
/// </summary>
public sealed class BankPinClientSystem : EntitySystem
{
    [Dependency] private readonly IStateManager _state = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnLocalPlayerAttached);
        _state.OnStateChanged += OnStateChanged;
    }

    public override void Shutdown()
    {
        _state.OnStateChanged -= OnStateChanged;
        base.Shutdown();
    }

    private void OnLocalPlayerAttached(LocalPlayerAttachedEvent args)
    {
        RequestPin();
    }

    private void OnStateChanged(StateChangedEventArgs args)
    {
        if (args.NewState is GameplayState)
            RequestPin();
    }

    private void RequestPin()
    {
        if (_state.CurrentState is not GameplayState)
            return;

        RaiseNetworkEvent(new BankPinRequestEvent());
    }
}

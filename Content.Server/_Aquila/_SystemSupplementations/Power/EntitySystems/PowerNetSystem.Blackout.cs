using Content.Server._Aquila.Power.Components;
using Content.Server.Power.Components;
using Content.Server.Power.Pow3r;
using Content.Server.Station.Components;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Station.Components;
using Robust.Shared.Timing;

namespace Content.Server.Power.EntitySystems
{
    public sealed partial class PowerNetSystem : SharedPowerNetSystem
    {
        [Dependency] private readonly IGameTiming _timing = default!;

        /// <summary>
        /// Помечает энергосеть как отключённую во время блэкаута.
        /// </summary>
        /// <param name="network">Энергосеть.</param>
        /// <param name="disabled">Признак отключения.</param>
        internal void SetNetworkBlackout(PowerState.Network network, bool disabled)
        {
            if (disabled)
            {
                _powerState.BlackoutNetworks.Add(network.Id);
                network.LastCombinedLoad = 0f;
                network.LastCombinedSupply = 0f;
                network.LastCombinedMaxSupply = 0f;
                return;
            }

            _powerState.BlackoutNetworks.Remove(network.Id);
        }

        /// <summary>
        /// Снимает флаги блэкаута со всех энергосетей.
        /// </summary>
        internal void ClearNetworkBlackouts()
        {
            _powerState.BlackoutNetworks.Clear();
        }

        private bool AquilaIsReceiverNetworkBlackedOut(ApcPowerReceiverComponent receiver)
        {
            if (_powerState.BlackoutNetworks.Count == 0)
                return false;

            var networkId = receiver.NetworkLoad.LinkedNetwork;
            return networkId != default && _powerState.IsNetworkBlackedOut(networkId);
        }

        private bool AquilaIsReceiverBlackedOut(EntityUid uid, ApcPowerReceiverComponent receiver)
        {
            if (AquilaIsReceiverNetworkBlackedOut(receiver))
                return true;

            if (_powerState.BlackoutNetworks.Count == 0)
                return false;

            if (Transform(uid).GridUid is not { } grid
                || !HasComp<BecomesStationComponent>(grid)
                || !TryComp<StationMemberComponent>(grid, out var member))
                return false;

            var now = _timing.CurTime;
            return TryComp<StationBlackoutComponent>(member.Station, out var comp)
                   && now >= comp.StartTime
                   && now < comp.EndTime;
        }
    }
}

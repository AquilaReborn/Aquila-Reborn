using Robust.Shared.ViewVariables;

namespace Content.Server.Power.Pow3r
{
    public sealed partial class PowerState
    {
        /// <summary>
        /// Идентификаторы энергосетей, отключённых во время блэкаута.
        /// </summary>
        [ViewVariables]
        public HashSet<NodeId> BlackoutNetworks { get; } = new();

        /// <summary>
        /// Проверяет, отключена ли энергосеть во время блэкаута.
        /// </summary>
        /// <param name="networkId">Идентификатор энергосети.</param>
        /// <returns><see langword="true"/>, если сеть отключена.</returns>
        public bool IsNetworkBlackedOut(NodeId networkId)
        {
            return BlackoutNetworks.Contains(networkId);
        }
    }
}

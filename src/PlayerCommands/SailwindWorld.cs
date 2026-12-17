// Reads the live island registry and finds the selected island's mission office.
namespace SailCLI
{
    internal sealed class SailwindWorld : IPlayerWorld
    {
        public bool IsLoaded =>
            GameState.playing
            && !GameState.currentlyLoading
            && Refs.islands != null
            && Port.ports != null;
        public float Now => UnityEngine.Time.realtimeSinceStartup;
        public int IslandCount => Refs.islands?.Length ?? 0;

        public string IslandName(int index) =>
            Refs.islands[index] ? Refs.islands[index].name : null;

        public bool TryGetIsland(int index, out ITradeOffice office)
        {
            office = null;
            var island = Refs.islands[index];
            var horizon = island.GetComponent<IslandHorizon>();
            if (!horizon || Port.ports == null)
                return false;
            foreach (var port in Port.ports)
            {
                if (
                    port
                    && (
                        port.transform.IsChildOf(island)
                        || (horizon.economy && port.island == horizon.economy)
                    )
                    && port.GetComponent<IslandMissionOffice>()
                )
                {
                    office = new TradeOffice(horizon: horizon, port: port);
                    break;
                }
            }
            return true;
        }
    }
}

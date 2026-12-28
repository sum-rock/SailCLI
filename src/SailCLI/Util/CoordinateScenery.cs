// Keeps coordinate placement tied to the same player and boat during island loading.
using UnityEngine;

namespace SailCLI.Util
{
    internal sealed class CoordinateScenery : IslandDestination
    {
        private readonly Transform current = GameState.currentBoat;
        private readonly Transform last = GameState.lastBoat;

        public CoordinateScenery(IslandHorizon horizon)
            : base(horizon) { }

        public override bool CanMove =>
            base.CanMove
            && horizon.isActiveAndEnabled
            && current == GameState.currentBoat
            && last == GameState.lastBoat;

        public override bool IsReady => base.IsReady && horizon.SceneLoaded();
    }
}

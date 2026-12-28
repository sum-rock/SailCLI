// Shares island streaming and visibility settings between trade offices and shipyards.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailCLI.Util
{
    internal abstract class IslandDestination : IIslandDestination
    {
        protected readonly IslandHorizon horizon;

        protected IslandDestination(IslandHorizon horizon) => this.horizon = horizon;

        public virtual bool CanMove => horizon && PlayerPlacement.Available;
        public virtual bool IsReady =>
            SceneManager.GetSceneByBuildIndex(horizon.islandIndex).isLoaded
            && !GameState.waitingForShift
            && !FloatingOriginManager.ShiftingThisFrame;
        public float Distance =>
            Vector3.Distance(horizon.GetPosition(), Refs.observerMirror.transform.position);
        public IslandDistances Distances
        {
            get =>
                new IslandDistances(
                    horizon.islandLoadDistance,
                    horizon.fullyEmergedDistance,
                    horizon.fullySunkDistance
                );
            set
            {
                if (!horizon)
                    return;
                horizon.islandLoadDistance = value.Load;
                horizon.fullyEmergedDistance = value.Emerged;
                horizon.fullySunkDistance = value.Sunk;
            }
        }
    }
}

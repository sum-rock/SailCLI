// Wakes distance-hidden boats for a single placement and restores visibility on failure.
using UnityEngine;

namespace SailCLI.Util
{
    internal sealed class BoatVisibility
    {
        private readonly BoatRefs boat;
        private BoatHorizon horizon;
        private BoatHorizonPerformanceSwitcher switcher;

        public BoatVisibility(BoatRefs boat) => this.boat = boat;

        public bool CanActivate
        {
            get
            {
                if (boat.gameObject.activeInHierarchy)
                    return true;
                if (boat.gameObject.activeSelf)
                    return false;
                if (!horizon)
                    FindHorizon();
                return horizon
                    && switcher
                    && switcher.isActiveAndEnabled
                    && horizon.transform.parent == boat.transform
                    && horizon.distanceToPlayer >= horizon.fullySunkDistance;
            }
        }

        public ConsoleLine WithActiveBoat(System.Func<ConsoleLine> action)
        {
            if (boat.gameObject.activeInHierarchy)
                return action();

            if (!CanActivate)
                return ConsoleLine.Error("The boat is inactive.");

            bool moved = false;
            try
            {
                boat.gameObject.SetActive(true);
                if (!boat.gameObject.activeInHierarchy)
                    return ConsoleLine.Error("The boat is still inactive.");

                var result = action();
                if (!result.IsError)
                {
                    moved = true;
                    // The switcher uses cached distance until the next horizon check.
                    horizon.distanceToPlayer = Vector3.Distance(
                        horizon.transform.position,
                        Refs.observerMirror.transform.position
                    );
                }
                return result;
            }
            finally
            {
                if (!moved && boat)
                    boat.gameObject.SetActive(false);
            }
        }

        private void FindHorizon()
        {
            foreach (var manager in Object.FindObjectsOfType<BoatHorizonPerformanceSwitcher>())
            {
                if (!manager.isActiveAndEnabled || manager.horizons == null)
                    continue;
                foreach (var candidate in manager.horizons)
                {
                    if (!candidate || candidate.transform.parent != boat.transform)
                        continue;
                    horizon = candidate;
                    switcher = manager;
                    return;
                }
            }
        }
    }
}

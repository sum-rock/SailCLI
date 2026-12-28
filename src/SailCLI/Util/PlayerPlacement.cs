// Keeps the controller and observer in sync when leaving a boat or boarding another.
using UnityEngine;

namespace SailCLI.Util
{
    internal static class PlayerPlacement
    {
        public static bool Available =>
            GameState.playing
            && !GameState.currentlyLoading
            && !GameState.recovering
            && !GameState.sleeping
            && !GameState.inBed
            && !GameState.onRatlines
            && !GameState.currentShipyard
            && Refs.charController
            && Refs.charController.enabled
            && Refs.observerMirror;

        public static Placement Move(Vector3 position, Quaternion rotation)
        {
            var controller = Refs.charController;
            if (GameState.currentBoat && !Disembark())
                return Placement.CannotDisembark;

            controller.enabled = false;
            try
            {
                controller.transform.SetPositionAndRotation(position, rotation);
                Refs.observerMirror.transform.SetPositionAndRotation(position, rotation);
            }
            finally
            {
                controller.enabled = true;
            }
            WorldOrigin.Recenter();
            return Placement.Moved;
        }

        private static bool Disembark()
        {
            // Use the active embark component so its own boat tracking is cleared too.
            var embarker = UnityEngine.Object.FindObjectOfType<PlayerEmbarkerNew>();
            if (
                embarker
                && embarker.isActiveAndEnabled
                && embarker.playerController == Refs.charController.transform
            )
                embarker.SendMessage("PlayerDisembark");
            else
            {
                var observer = Refs.observerMirror;
                var trigger = observer.GetComponentInChildren<PlayerEmbarkTriggerNew>();
                if (trigger && trigger.isActiveAndEnabled)
                    trigger.SendMessage("ExitBoat");
                else
                {
                    var legacy = observer.GetComponentInChildren<PlayerEmbarkDisembarkTrigger>();
                    if (legacy && legacy.isActiveAndEnabled)
                        legacy.SendMessage("ExitBoat");
                }
            }
            return !GameState.currentBoat;
        }
    }
}

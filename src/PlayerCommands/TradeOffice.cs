// Adapts Sailwind scenery, collision and player controls to the island move.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailCLI
{
    internal sealed class TradeOffice : ITradeOffice
    {
        private readonly IslandHorizon horizon;
        private readonly Port port;

        public TradeOffice(IslandHorizon horizon, Port port)
        {
            this.horizon = horizon;
            this.port = port;
        }

        public bool CanMove =>
            GameState.playing
            && !GameState.currentlyLoading
            && !GameState.recovering
            && !GameState.sleeping
            && !GameState.inBed
            && !GameState.onRatlines
            && !GameState.currentShipyard
            && Refs.charController
            && Refs.charController.enabled
            && Refs.observerMirror
            && horizon
            && port;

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

        public bool IsReady
        {
            get
            {
                var clerk = port.GetDude();
                return SceneManager.GetSceneByBuildIndex(horizon.islandIndex).isLoaded
                    && clerk
                    && clerk.gameObject.activeInHierarchy
                    && !FloatingOriginManager.ShiftingThisFrame;
            }
        }

        public Placement TryPlace(float distance)
        {
            var controller = Refs.charController;
            Physics.SyncTransforms();
            if (
                !FindStandingPose(
                    port.GetDude().transform,
                    distance,
                    controller,
                    out var position,
                    out var rotation
                )
            )
                return Placement.Blocked;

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

        private static bool FindStandingPose(
            Transform clerk,
            float distance,
            CharacterController controller,
            out Vector3 position,
            out Quaternion rotation
        )
        {
            position = default;
            rotation = Quaternion.identity;
            var front = Vector3.ProjectOnPlane(clerk.forward, Vector3.up).normalized;
            if (front == Vector3.zero)
                return false;
            rotation = Quaternion.LookRotation(-front);
            float height = controller.height;
            float radius = controller.radius;
            var origin = clerk.position + front * distance + Vector3.up;
            if (
                !Physics.Raycast(
                    origin,
                    Vector3.down,
                    out var hit,
                    4f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
                || Vector3.Angle(hit.normal, Vector3.up) > controller.slopeLimit
            )
                return false;

            var feet = hit.point + Vector3.up * (controller.skinWidth + 0.05f);
            if (
                Physics.CheckCapsule(
                    feet + Vector3.up * radius,
                    feet + Vector3.up * (height - radius),
                    radius,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
                return false;

            position = feet + Vector3.up * (height / 2f) - rotation * controller.center;
            return true;
        }
    }
}

// Adapts Sailwind scenery, collision and player controls to the island move.
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.Player
{
    internal sealed class TradeOffice : IslandDestination, ITradeOffice
    {
        private readonly Port port;

        public TradeOffice(IslandHorizon horizon, Port port)
            : base(horizon)
        {
            this.port = port;
        }

        public override bool CanMove => base.CanMove && port;
        public override bool IsReady =>
            base.IsReady && port.GetDude() && port.GetDude().gameObject.activeInHierarchy;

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

            var result = PlayerPlacement.Move(position, rotation);
            if (result == Placement.Moved)
            {
                // The scenery switcher runs before IslandHorizon refreshes this in LateUpdate.
                horizon.currentDistance = Distance;
            }
            return result;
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

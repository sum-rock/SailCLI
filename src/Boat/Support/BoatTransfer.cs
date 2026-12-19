// Moves the hull and its attached bodies together between physics steps.
using System.Collections.Generic;
using UnityEngine;

namespace SailCLI.Boat
{
    internal sealed class BoatTransfer : IBoatTransfer
    {
        public string Label { get; private set; }
        private readonly List<BodyState> bodies = new List<BodyState>();

        private readonly struct BodyState
        {
            public readonly Rigidbody Body;
            public readonly RigidbodySafetyMonitor Monitor;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly Vector3 Velocity;
            public readonly Vector3 AngularVelocity;
            public readonly bool Sleeping;
            public readonly Vector3 Target;
            public readonly Quaternion Heading;

            public BodyState(Rigidbody body, Vector3 origin, Vector3 target, Quaternion delta)
            {
                Body = body;
                Monitor = body.GetComponent<RigidbodySafetyMonitor>();
                Position = body.position;
                Rotation = body.rotation;
                Velocity = body.velocity;
                AngularVelocity = body.angularVelocity;
                Sleeping = body.IsSleeping();
                Target = target + delta * (Position - origin);
                Heading = delta * Rotation;
            }

            public bool Valid()
            {
                return Finite(Position)
                    && Finite(Target)
                    && ValidRotation(Rotation)
                    && ValidRotation(Heading)
                    && BoatSafety.ValidMotion(
                        speed: Velocity.magnitude,
                        angularSpeed: AngularVelocity.magnitude,
                        maxSpeed: Monitor ? Monitor.maxVelocity : float.MaxValue,
                        maxAngularSpeed: Monitor ? Monitor.maxAngularVelocity : float.MaxValue
                    );
            }

            public void Set(bool restore)
            {
                var position = restore ? Position : Target;
                var rotation = restore ? Rotation : Heading;
                Body.transform.SetPositionAndRotation(position, rotation);
                Body.position = position;
                Body.rotation = rotation;
                if (Body.isKinematic)
                    return;
                Body.velocity = restore ? Velocity : Vector3.zero;
                Body.angularVelocity = restore ? AngularVelocity : Vector3.zero;
                if (restore && Sleeping)
                    Body.Sleep();
                else
                    Body.WakeUp();
            }
        }

        public string Prepare(BoatRefs boat, Pose release, bool playerAboard)
        {
            var saved = boat.GetComponent<SaveableObject>();
            Label = saved ? $"{boat.name} (ID {saved.sceneIndex})" : boat.name;
            var hull = boat.GetComponent<Rigidbody>();
            var damage = boat.GetComponent<BoatDamage>();
            var localItems = boat.GetComponent<BoatLocalItems>();
            var physics = boat.GetComponent<BoatPhysicsSwitcher>();
            var horizon = boat.GetComponentInChildren<BoatHorizon>();
            if (
                !hull
                || GameState.changingStartRegion
                || Time.timeScale <= 0f
                || GameState.waitingForShift
                || FloatingOriginManager.ShiftingThisFrame
                || GameState.justStarted
                || GameState.loadingBoatLocalItems
                || (damage && damage.sunk)
                || (physics && physics.paused)
                || !BoatSafety.CanTransferHull(
                    kinematic: hull.isKinematic,
                    playerAboard: playerAboard,
                    distant: horizon && horizon.isActiveAndEnabled && !horizon.closeToPlayer,
                    itemsReady: !localItems || localItems.SafeToEnableBoatPhysics()
                )
            )
                return "Boat physics are not ready. Wait for the boat to be active and afloat.";

            var ropes = boat.GetComponent<BoatMooringRopes>();
            var anchor = ropes ? ropes.GetAnchorController() : null;
            if (ropes && (ropes.AnyRopeMoored() || (anchor && anchor.currentLength > 0f)))
                return "Unmoor the boat and raise the anchor before moving it.";

            if (!ValidRotation(hull.rotation))
                return "Invalid boat rotation.";

            var delta = release.rotation * Quaternion.Inverse(hull.rotation);
            var attached = new List<Rigidbody>(boat.GetComponentsInChildren<Rigidbody>());
            // Anchors can be parented outside the hull while still joined to it.
            if (anchor && anchor.joint)
            {
                var body = anchor.joint.GetComponent<Rigidbody>();
                if (body && !attached.Contains(body))
                    attached.Add(body);
            }
            foreach (var body in attached)
            {
                var shifting = body.GetComponent<ShiftingRigidbody>();
                if (shifting && shifting.IsShifting())
                {
                    // Sailwind marks inactive bodies during a world shift but skips
                    // their momentum restoration. Finish it before recording the pose.
                    if (!body.gameObject.activeInHierarchy)
                        return $"Cannot finish the world shift for inactive boat part {body.name}.";
                    shifting.RestoreMomentum();
                    if (shifting.IsShifting())
                        return $"Boat part {body.name} is still shifting. Move cancelled.";
                }
                var state = new BodyState(body, hull.position, release.position, delta);
                if (!state.Valid())
                    return "Unsafe boat position, rotation or velocity. Move cancelled.";
                bodies.Add(state);
            }

            return null;
        }

        public static string PlacementError(
            BoatRefs boat,
            Pose release,
            List<BoatRefs> group = null,
            bool boarding = false
        )
        {
            if (!Finite(release.position) || !ValidRotation(release.rotation))
                return "invalid release position or rotation";
            var hull = boat.GetComponent<CapsuleCollider>();
            if (!hull)
                return "missing hull collider";
            // A hull capsule can be entirely below a hill without intersecting its surface.
            if (group != null)
            {
                foreach (
                    var hit in Physics.RaycastAll(
                        release.position + Vector3.up * 1000f,
                        Vector3.down,
                        1000f,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore
                    )
                )
                {
                    if (
                        hit.collider.attachedRigidbody
                        || hit.collider is CharacterController
                        || hit.transform.IsChildOf(Refs.observerMirror.transform)
                        || group.Contains(hit.collider.GetComponentInParent<BoatRefs>())
                    )
                        continue;
                    return $"blocked by {hit.collider.name}";
                }
            }
            var scale = boat.transform.lossyScale;
            var center = release.position + release.rotation * Vector3.Scale(hull.center, scale);
            var axis =
                hull.direction == 0 ? Vector3.right
                : hull.direction == 1 ? Vector3.up
                : Vector3.forward;
            var radius = Mathf.Max(
                0.5f,
                hull.radius
                    * Mathf.Max(scale[(hull.direction + 1) % 3], scale[(hull.direction + 2) % 3])
            );
            var offset =
                release.rotation
                * axis
                * Mathf.Max(0f, hull.height * scale[hull.direction] / 2f - radius);
            foreach (
                var collider in Physics.OverlapCapsule(
                    center - offset,
                    center + offset,
                    radius,
                    Physics.AllLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                if (
                    boarding
                    && (
                        collider.transform.IsChildOf(Refs.charController.transform)
                        || collider.transform.IsChildOf(Refs.observerMirror.transform)
                    )
                )
                    continue;
                if (group != null && group.Contains(collider.GetComponentInParent<BoatRefs>()))
                    continue;
                if (
                    !collider.transform.IsChildOf(boat.transform)
                    && !Physics.GetIgnoreLayerCollision(
                        hull.gameObject.layer,
                        collider.gameObject.layer
                    )
                )
                    return $"blocked by {collider.name}";
            }
            return null;
        }

        public void Apply() => SetBodies(restore: false);

        public void Restore() => SetBodies(restore: true);

        private void SetBodies(bool restore)
        {
            foreach (var state in bodies)
                state.Set(restore);
            Physics.SyncTransforms();
        }

        // Refresh the monitors before another physics step compares the move with the old pose.
        public bool ResetSafeState()
        {
            bool valid = true;
            foreach (var state in bodies)
            {
                if (state.Monitor && !state.Body.isKinematic)
                    valid &= state.Monitor.ResetSafeState();
            }
            return valid;
        }

        private static bool Finite(Vector3 value) => value.sqrMagnitude < float.PositiveInfinity;

        private static bool ValidRotation(Quaternion value)
        {
            return BoatSafety.ValidRotation(Quaternion.Dot(value, value));
        }
    }
}

// Applies optional helm acceleration once per physics step on the current boat.
using UnityEngine;

namespace SailCLI.Boat
{
    internal static class BoatDrive
    {
        private static float acceleration;
        private static Transform current;
        private static Rigidbody hull;
        private static GPButtonSteeringWheel[] wheels;
        private static RigidbodySafetyMonitor monitor;

        public static void Set(float speed)
        {
            acceleration = speed;
            current = null;
            hull = null;
            wheels = null;
            monitor = null;
        }

        public static void Step()
        {
            if (
                acceleration <= 0
                || !GameState.playing
                || GameState.currentlyLoading
                || !GameState.currentBoat
                || GameState.inCursorMenu
                || GameState.wasInSettingsMenu
                || GameState.sleeping
                || GameState.recovering
                || GameState.waitingForShift
                || FloatingOriginManager.ShiftingThisFrame
                || !Sun.sun
                || Sun.sun.IsPaused()
            )
                return;
            bool forward = Input.GetKey(KeyCode.W);
            bool reverse = Input.GetKey(KeyCode.S);
            if (forward == reverse)
                return;
            if (current != GameState.currentBoat)
            {
                current = GameState.currentBoat;
                var boat = current.GetComponentInParent<BoatRefs>();
                hull = boat ? boat.GetComponent<Rigidbody>() : null;
                monitor = boat ? boat.GetComponent<RigidbodySafetyMonitor>() : null;
                wheels = boat
                    ? boat.GetComponentsInChildren<GPButtonSteeringWheel>(includeInactive: true)
                    : null;
            }

            if (!hull || hull.isKinematic || wheels == null)
                return;
            foreach (var wheel in wheels)
            {
                if (
                    !wheel
                    || !wheel.isActiveAndEnabled
                    || !(wheel.IsStickyClicked() || wheel.IsCliked())
                )
                    continue;
                var direction = forward ? hull.transform.forward : -hull.transform.forward;
                float limit = monitor ? monitor.maxVelocity : 100f;
                var velocity = hull.velocity;
                float force = BoatCommand.SetDrive.Acceleration(
                    requested: acceleration,
                    speedSquared: velocity.sqrMagnitude,
                    alongDrive: Vector3.Dot(velocity, direction),
                    limit: limit,
                    step: Time.fixedDeltaTime
                );
                if (force > 0)
                    hull.AddForce(direction * force, ForceMode.Acceleration);
                return;
            }
        }
    }
}

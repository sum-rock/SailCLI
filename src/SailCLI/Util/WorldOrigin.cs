// Requests one native floating-origin shift after a successful player or boat teleport.
using System.Reflection;
using UnityEngine;

namespace SailCLI.Util
{
    internal static class WorldOrigin
    {
        private static readonly MethodInfo ShiftSmoothly = typeof(FloatingOriginManager).GetMethod(
            "ShiftSmoothly",
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: new[] { typeof(int), typeof(int) },
            modifiers: null
        );

        public static void Recenter()
        {
            var manager = FloatingOriginManager.instance;
            if (
                !manager
                || !manager.isActiveAndEnabled
                || manager.debugManualShifting
                || GameState.justStarted
                || GameState.waitingForShift
                || FloatingOriginManager.ShiftingThisFrame
                || !Refs.observerMirror
            )
                return;
            // Aboard a boat, the controller is on the separate walk collider.
            var position = Refs.observerMirror.transform.position;
            if (
                !OriginShift.TryPlan(
                    position.x,
                    position.z,
                    manager.shiftDistance,
                    out int x,
                    out int z
                )
            )
                return;

            // Keep the game's ocean, physics and save offsets synchronized. If the private
            // method is unavailable, Sailwind still recenters through its normal Update.
            if (ShiftSmoothly == null)
                return;
            try
            {
                ShiftSmoothly.Invoke(manager, new object[] { x, z });
            }
            catch (TargetInvocationException error)
            {
                Debug.LogException(error.InnerException ?? error);
            }
        }
    }
}

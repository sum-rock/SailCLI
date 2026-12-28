// Checks proposed body states against the active monitor's speed limits before committing a move.
namespace SailCLI.Boat
{
    internal static class BoatSafety
    {
        // A distant hull can stay kinematic with its cargo cached until Sailwind wakes it.
        public static bool CanTransferHull(
            bool kinematic,
            bool playerAboard,
            bool distant,
            bool itemsReady
        ) => kinematic ? !playerAboard && distant : itemsReady;

        public static bool ValidRotation(float squaredNorm) =>
            squaredNorm >= 0.5f && squaredNorm <= 1.5f;

        public static bool ValidMotion(
            float speed,
            float angularSpeed,
            float maxSpeed,
            float maxAngularSpeed
        )
        {
            return speed >= 0f
                && speed < float.PositiveInfinity
                && speed <= maxSpeed
                && angularSpeed >= 0f
                && angularSpeed < float.PositiveInfinity
                && angularSpeed <= maxAngularSpeed;
        }
    }
}

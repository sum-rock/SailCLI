// Combines a long island jump into one horizontal shift in Sailwind's grid units.
using System;

namespace SailCLI.Player
{
    internal static class OriginShift
    {
        public static bool TryPlan(float x, float z, float distance, out int stepsX, out int stepsZ)
        {
            stepsX = stepsZ = 0;
            if (!(distance > 0f) || float.IsInfinity(distance))
                return false;

            double dx = Steps(x, distance);
            double dz = Steps(z, distance);
            if (!(Math.Abs(dx) <= int.MaxValue && Math.Abs(dz) <= int.MaxValue))
                return false;

            stepsX = (int)dx;
            stepsZ = (int)dz;
            return stepsX != 0 || stepsZ != 0;
        }

        private static double Steps(float coordinate, float distance)
        {
            if (Math.Abs(coordinate) <= distance)
                return 0;
            return Math.Round(-(double)coordinate / distance, MidpointRounding.AwayFromZero);
        }
    }
}

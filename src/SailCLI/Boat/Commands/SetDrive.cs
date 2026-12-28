// Configures temporary forward and reverse acceleration at the helm.
using System;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal static partial class BoatCommand
    {
        internal static class SetDrive
        {
            public const string Syntax = "boat set drive <speed>";

            // Leave room for sideways motion while allowing braking at the speed limit.
            public static float Acceleration(
                float requested,
                float speedSquared,
                float alongDrive,
                float limit,
                float step
            )
            {
                float lateralSquared = Math.Max(0, speedSquared - alongDrive * alongDrive);
                if (step <= 0 || limit <= 0 || speedSquared > limit * limit)
                    return 0;
                float maxAlong = (float)Math.Sqrt(Math.Max(0, limit * limit - lateralSquared));
                return Math.Min(requested, Math.Max(0, maxAlong - alongDrive) / step);
            }

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (args.Length != 4 || !Movement.TryNumber(args[3], out float speed) || speed < 0)
                    return ConsoleLine.Error("Usage: " + Syntax + ". Use zero to disable.");
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before setting drive speed.");
                world.SetDrive(speed);
                return speed == 0
                    ? "Boat drive disabled."
                    : FormattableString.Invariant(
                        $"Boat drive set to {speed}. Use W/S while holding the wheel."
                    );
            }
        }
    }
}

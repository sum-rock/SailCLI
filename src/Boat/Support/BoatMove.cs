// Commits prepared hull transfers together, rolling back on physics or boarding failure.
using System;
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal interface IBoatTransfer
    {
        string Label { get; }
        void Apply();
        bool ResetSafeState();
        void Restore();
    }

    internal static class BoatMove
    {
        public const float NearbyRadius = 100f;

        public static bool IncludeNearby(bool owned, float squaredDistance) =>
            owned && squaredDistance <= NearbyRadius * NearbyRadius;

        public static ConsoleLine Commit(
            IReadOnlyList<IBoatTransfer> boats,
            Func<ConsoleLine> finish
        )
        {
            int applied = 0;
            bool accepted = false;
            try
            {
                while (applied < boats.Count)
                {
                    var boat = boats[applied++];
                    boat.Apply();
                    if (!boat.ResetSafeState())
                        return ConsoleLine.Error(
                            boats.Count == 1
                                ? "Boat physics rejected the move. Restored the original position."
                                : $"Boat physics rejected the move for {boat.Label}. Restored the group."
                        );
                }
                var result = finish();
                accepted = !result.IsError;
                return result;
            }
            finally
            {
                if (!accepted)
                {
                    bool restored = true;
                    while (applied > 0)
                    {
                        var boat = boats[--applied];
                        boat.Restore();
                        restored &= boat.ResetSafeState();
                    }
                    if (!restored)
                        throw new InvalidOperationException(
                            "Could not restore the boat's safe physics state."
                        );
                }
            }
        }
    }
}

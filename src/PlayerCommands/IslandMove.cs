// Waits for the destination, tries standing positions and restores the island's visibility.
using System;

namespace SailCLI
{
    internal enum Placement
    {
        Blocked,
        CannotDisembark,
        Moved,
    }

    internal readonly struct IslandDistances
    {
        public readonly float Load;
        public readonly float Emerged;
        public readonly float Sunk;

        public IslandDistances(float load, float emerged, float sunk)
        {
            Load = load;
            Emerged = emerged;
            Sunk = sunk;
        }
    }

    internal interface ITradeOffice
    {
        bool CanMove { get; }
        bool IsReady { get; }
        float Distance { get; }
        IslandDistances Distances { get; set; }
        Placement TryPlace(float distance);
    }

    internal sealed class IslandMove : IDisposable
    {
        private readonly string name;
        private readonly ITradeOffice office;
        private readonly float deadline;
        private IslandDistances original;
        private bool loading;
        private int readyFrames;

        public IslandMove(string name, ITradeOffice office, float now)
        {
            this.name = name;
            this.office = office;
            deadline = now + 30f;
        }

        public void Dispose()
        {
            if (loading)
                office.Distances = original;
        }

        public string Update(float now)
        {
            if (!office.CanMove)
                return "Cannot move the player right now.";
            if (now >= deadline)
                return $"Timed out loading the trade office on {name}.";

            if (!loading)
            {
                // Let IslandHorizon own scene loading, cooldowns and unloading.
                float distance = office.Distance + 1000f;
                original = office.Distances;
                loading = true;
                office.Distances = new IslandDistances(
                    load: Math.Max(distance, original.Load),
                    emerged: Math.Max(distance, original.Emerged),
                    sunk: Math.Max(distance, original.Sunk)
                );
                return null;
            }

            if (!office.IsReady)
            {
                readyFrames = 0;
                return null;
            }

            // IslandSceneryScene follows its parent's position in Update.
            if (++readyFrames < 3)
                return null;

            foreach (float distance in new[] { 2f, 2.5f, 1.5f, 3f })
            {
                switch (office.TryPlace(distance))
                {
                    case Placement.Moved:
                        return $"Moved to the trade office on {name}.";
                    case Placement.CannotDisembark:
                        return "Could not disembark. Leave the boat and try again.";
                }
            }
            return $"No clear standing space in front of the trade office on {name}.";
        }
    }
}

// Waits for island scenery, runs the command's arrival step and restores visibility.
using System;
using SailCLI.Boat;

namespace SailCLI.Util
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

    internal interface IIslandDestination
    {
        bool CanMove { get; }
        bool IsReady { get; }
        float Distance { get; }
        IslandDistances Distances { get; set; }
    }

    internal enum BoatTarget
    {
        Dock,
        Shipyard,
    }

    internal interface IBoatDestination : IIslandDestination, IBoatTransfer
    {
        bool PlayerAboard { get; }
        string UnavailableReason { get; }
        ConsoleLine WithActiveBoat(Func<ConsoleLine> action);
        string Prepare(BoatTarget target);
        void Recenter();
    }

    internal interface ITradeOffice : IIslandDestination
    {
        Placement TryPlace(float distance);
    }

    internal abstract class IslandMove : IDisposable
    {
        protected readonly string name;
        private readonly IIslandDestination[] destinations;
        private readonly float deadline;
        private readonly IslandDistances[] original;
        private int loading;
        private int readyFrames;

        protected abstract string Location { get; }
        protected abstract string Unavailable { get; }
        protected abstract ConsoleLine Arrive();
        public string StartMessage => $"Locating {Location}...";

        protected IslandMove(string name, IIslandDestination destination, float now)
            : this(name, new[] { destination }, now) { }

        protected IslandMove(string name, IIslandDestination[] destinations, float now)
        {
            this.name = name;
            this.destinations = destinations;
            original = new IslandDistances[destinations.Length];
            deadline = now + 30f;
        }

        public void Dispose()
        {
            while (loading > 0)
            {
                loading--;
                destinations[loading].Distances = original[loading];
            }
        }

        public ConsoleLine? Update(float now)
        {
            if (Array.Exists(destinations, destination => !destination.CanMove))
                return ConsoleLine.Error(Unavailable);
            if (now >= deadline)
                return ConsoleLine.Error($"Timed out loading {Location}.");

            if (loading == 0)
            {
                // Let IslandHorizon own scene loading, cooldowns and unloading.
                foreach (var destination in destinations)
                {
                    float distance = destination.Distance + 1000f;
                    var saved = destination.Distances;
                    original[loading++] = saved;
                    destination.Distances = new IslandDistances(
                        load: Math.Max(distance, saved.Load),
                        emerged: Math.Max(distance, saved.Emerged),
                        sunk: Math.Max(distance, saved.Sunk)
                    );
                }
                return null;
            }

            if (Array.Exists(destinations, destination => !destination.IsReady))
            {
                readyFrames = 0;
                return null;
            }

            // IslandSceneryScene follows its parent's position in Update.
            if (++readyFrames < 3)
                return null;

            return Arrive();
        }
    }
}

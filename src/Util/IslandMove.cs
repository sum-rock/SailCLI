// Waits for island scenery, runs the command's arrival step and restores visibility.
using System;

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

    internal interface IBoatDestination : IIslandDestination
    {
        bool PlayerAboard { get; }
        string UnavailableReason { get; }
        ConsoleLine WithActiveBoat(Func<ConsoleLine> action);
        string Prepare(BoatTarget target);
        void Apply();
        bool ResetSafeState();
        void Recenter();
        void Restore();
    }

    internal interface ITradeOffice : IIslandDestination
    {
        Placement TryPlace(float distance);
    }

    internal abstract class IslandMove : IDisposable
    {
        protected readonly string name;
        private readonly IIslandDestination destination;
        private readonly float deadline;
        private IslandDistances original;
        private bool loading;
        private int readyFrames;

        protected abstract string Location { get; }
        protected abstract string Unavailable { get; }
        protected abstract ConsoleLine Arrive();
        public string StartMessage => $"Locating the {Location} on {name}...";

        protected IslandMove(string name, IIslandDestination destination, float now)
        {
            this.name = name;
            this.destination = destination;
            deadline = now + 30f;
        }

        public void Dispose()
        {
            if (loading)
                destination.Distances = original;
        }

        public ConsoleLine? Update(float now)
        {
            if (!destination.CanMove)
                return ConsoleLine.Error(Unavailable);
            if (now >= deadline)
                return ConsoleLine.Error($"Timed out loading the {Location} on {name}.");

            if (!loading)
            {
                // Let IslandHorizon own scene loading, cooldowns and unloading.
                float distance = destination.Distance + 1000f;
                original = destination.Distances;
                loading = true;
                destination.Distances = new IslandDistances(
                    load: Math.Max(distance, original.Load),
                    emerged: Math.Max(distance, original.Emerged),
                    sunk: Math.Max(distance, original.Sunk)
                );
                return null;
            }

            if (!destination.IsReady)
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

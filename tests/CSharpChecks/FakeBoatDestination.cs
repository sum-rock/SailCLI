// Records placement and safety checks, including failed and partially applied moves.
using System;
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.Tests
{
    internal sealed class FakeBoatDestination : IBoatDestination
    {
        public string Label { get; set; } = "Test boat";
        public bool PlayerAboard { get; set; }
        public bool CanMove => UnavailableReason == null;
        public string UnavailableReason { get; set; }
        public bool Active { get; set; } = true;

        public ConsoleLine WithActiveBoat(Func<ConsoleLine> action)
        {
            bool wasActive = Active;
            Active = true;
            try
            {
                return action();
            }
            finally
            {
                Active = wasActive || AtDestination;
            }
        }

        public bool IsReady { get; set; } = true;
        public float Distance => 20000f;
        public IslandDistances Distances { get; set; } = new(1800f, 1000f, 10000f);
        public string Error { get; set; }
        public bool RejectMove { get; set; }
        public bool ThrowOnApply { get; set; }
        public bool AtDestination { get; private set; }
        public List<string> Calls { get; } = new();

        public BoatTarget? Target { get; private set; }

        public string Prepare(BoatTarget target)
        {
            if (!Active)
                throw new InvalidOperationException("Cannot prepare an inactive boat.");
            Target = target;
            Calls.Add("prepare");
            return Error;
        }

        public void Apply()
        {
            Calls.Add("apply");
            AtDestination = true;
            if (ThrowOnApply)
                throw new InvalidOperationException();
        }

        public bool ResetSafeState()
        {
            Calls.Add("reset");
            return !AtDestination || !RejectMove;
        }

        public void Recenter() => Calls.Add("recenter");

        public void Restore()
        {
            Calls.Add("restore");
            AtDestination = false;
        }
    }
}

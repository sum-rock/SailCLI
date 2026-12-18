// Records placement and safety checks, including failed and partially applied moves.
using System;
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.Tests
{
    internal sealed class FakeShipyard : IShipyardDestination
    {
        public bool PlayerAboard { get; set; }
        public bool CanMove { get; set; } = true;
        public bool IsReady { get; set; } = true;
        public float Distance => 20000f;
        public IslandDistances Distances { get; set; } = new(1800f, 1000f, 10000f);
        public string Error { get; set; }
        public bool RejectMove { get; set; }
        public bool ThrowOnApply { get; set; }
        public bool AtYard { get; private set; }
        public List<string> Calls { get; } = new();

        public string Prepare()
        {
            Calls.Add("prepare");
            return Error;
        }

        public void Apply()
        {
            Calls.Add("apply");
            AtYard = true;
            if (ThrowOnApply)
                throw new InvalidOperationException();
        }

        public bool ResetSafeState()
        {
            Calls.Add("reset");
            return !AtYard || !RejectMove;
        }

        public void Recenter() => Calls.Add("recenter");

        public void Restore()
        {
            Calls.Add("restore");
            AtYard = false;
        }
    }
}

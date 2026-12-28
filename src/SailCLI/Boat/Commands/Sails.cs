// Adjusts reefing lines and reports how many sails changed on the current boat.
using System;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal static partial class BoatCommand
    {
        internal sealed class Sails
        {
            public const string Syntax = "boat sails <set|strike>";
            private readonly bool unfurl;
            private bool found;
            private int changed;

            public Sails(bool unfurl) => this.unfurl = unfurl;

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                const string usage = "Usage: " + Syntax + ".";
                if (args.Length != 3)
                    return ConsoleLine.Error(usage);
                bool unfurl = args[2].Equals("set", StringComparison.OrdinalIgnoreCase);
                if (!unfurl && !args[2].Equals("strike", StringComparison.OrdinalIgnoreCase))
                    return ConsoleLine.Error(usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before adjusting sails.");
                return world.SetSails(unfurl);
            }

            public void Apply(ref float length, bool reverseReefing)
            {
                found = true;
                float target = unfurl != reverseReefing ? 1f : 0f;
                if (length == target)
                    return;
                length = target;
                changed++;
            }

            public ConsoleLine Result()
            {
                if (!found)
                    return ConsoleLine.Error("This boat has no controllable sails.");
                if (changed == 0)
                    return unfurl ? "All sails are already set." : "All sails are already furled.";
                return $"{(unfurl ? "Set" : "Struck")} {changed} {(changed == 1 ? "sail" : "sails")}.";
            }
        }
    }
}

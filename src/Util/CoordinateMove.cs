// Defers coordinate placement until every island within loading range has settled.
using System;

namespace SailCLI.Util
{
    internal sealed class CoordinateMove : IslandMove
    {
        private readonly Func<ConsoleLine> arrive;

        public CoordinateMove(
            Coordinates coords,
            IIslandDestination[] scenery,
            float now,
            Func<ConsoleLine> arrive
        )
            : base(coords.ToString(), scenery, now) => this.arrive = arrive;

        protected override string Location => $"scenery at {name}";
        protected override string Unavailable =>
            "The player, boat or destination changed. Move cancelled.";

        protected override ConsoleLine Arrive() => arrive();
    }
}

// Verifies boat selection, scene readiness and transactional physics updates.
using System;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class BoatCommandsTests
    {
        private const string Command = "boat moveto shipyard 3";
        private readonly FakeWorld world = new();
        private readonly Movement movement;
        private readonly IslandDistances original;
        private FakeShipyard Yard => world.Yard;

        public BoatCommandsTests()
        {
            movement = new Movement(world);
            original = Yard.Distances;
        }

        private string Execute(string command)
        {
            var args = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return args[0].Equals("player", StringComparison.OrdinalIgnoreCase)
                ? PlayerCommand.Execute(args, movement)
                : BoatCommand.Execute(args, movement);
        }

        private void Start()
        {
            Assert.Equal("Locating the shipyard on Reef...", Execute(Command));
            Assert.Equal(3, world.ShipyardIsland);
            Assert.Null(movement.Update());
            Assert.Equal(21000f, Yard.Distances.Load);
        }

        private string Finish()
        {
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            string result = movement.Update();
            Assert.Equal(original, Yard.Distances);
            Assert.Null(movement.Update());
            return result;
        }

        [Theory]
        [InlineData("player moveto boat 42")]
        [InlineData("PLAYER  MOVETO BOAT \"42\"")]
        public void UsesBoatSceneIndexIndependentlyOfIslandCount(string command)
        {
            Assert.Equal("Moved to boat 42.", Execute(command));
            Assert.Equal(42, world.BoardingTarget);
            Assert.Null(world.ShipyardIsland);
        }

        [Theory]
        [InlineData("player moveto boat")]
        [InlineData("player moveto boat -1")]
        [InlineData("boat moveto shipyard West")]
        [InlineData("boat moveto shipyard -1 3")]
        [InlineData("boat moveto shipyard boat 3")]
        [InlineData("boat moveto shipyard 42 3 4")]
        [InlineData("boat moveto shipyard 42 -1")]
        [InlineData("boat moveto shipyard 3 extra")]
        [InlineData("boat moveto island 1")]
        [InlineData("player moveto shipyard 1")]
        public void MalformedCommandsNeverMoveAnything(string command)
        {
            Assert.StartsWith("Usage:", Execute(command));
            Assert.Null(world.ShipyardIsland);
            Assert.Null(world.BoardingTarget);
        }

        [Fact]
        public void RejectsUnknownIdsAndMissingBoat()
        {
            Assert.StartsWith("Unknown boat", Execute("player moveto boat 9"));
            Assert.StartsWith("Unknown island", Execute("boat moveto shipyard 2"));
            Assert.Null(world.ShipyardIsland);
            world.Aboard = false;
            Assert.StartsWith("Board a boat", Execute(Command));
            Assert.Null(movement.Update());
            Assert.Empty(Yard.Calls);
        }

        [Theory]
        [InlineData(false, 42)]
        [InlineData(true, 77)]
        public void MovesSelectedBoatWithoutMovingOrRecenteringPlayer(bool aboard, int id)
        {
            world.Aboard = aboard;
            Assert.Equal(
                "Locating the shipyard on Reef...",
                Execute($"boat moveto shipyard {id} 3")
            );
            Assert.Equal(id, world.ShipyardBoat);
            Assert.Equal(3, world.ShipyardIsland);
            Assert.Null(movement.Update());
            Assert.Equal($"Moved boat {id} to the shipyard on Reef.", Finish());
            Assert.Null(world.BoardingTarget);
            Assert.Equal(new[] { "prepare", "apply", "reset" }, Yard.Calls);
        }

        [Fact]
        public void ExplicitCurrentBoatStillRecentersAfterPhysicsAcceptsMove()
        {
            Assert.StartsWith("Locating", Execute("BOAT MOVETO SHIPYARD \"42\" 3"));
            Assert.Null(movement.Update());
            Assert.StartsWith("Moved boat 42", Finish());
            Assert.Equal(new[] { "prepare", "apply", "reset", "recenter" }, Yard.Calls);
        }

        [Fact]
        public void InvalidSelectionNeverFallsBackToCurrentBoat()
        {
            Assert.StartsWith("Unknown boat", Execute("boat moveto shipyard 99 3"));
            Assert.StartsWith("Unknown island", Execute("boat moveto shipyard 42 99"));
            Assert.False(movement.Pending);
            Assert.Null(world.ShipyardBoat);
            Assert.Empty(Yard.Calls);
        }

        [Fact]
        public void RemoteTransferRollsBackOnRejectedPhysics()
        {
            Yard.RejectMove = true;
            Assert.StartsWith("Locating", Execute("boat moveto shipyard 77 3"));
            Assert.Null(movement.Update());
            Assert.StartsWith("Boat physics rejected", Finish());
            Assert.False(Yard.AtYard);
            Assert.Equal(new[] { "prepare", "apply", "reset", "restore", "reset" }, Yard.Calls);
        }

        [Fact]
        public void WaitsForShipyardWithoutRequiringTradeOffice()
        {
            Yard.IsReady = false;
            Start();
            Assert.Null(movement.Update());
            Assert.StartsWith("A move", Execute("player moveto boat 42"));
            Assert.Null(world.BoardingTarget);
            Yard.IsReady = true;
            Assert.Equal("Moved the boat to the shipyard on Reef.", Finish());
            Assert.True(Yard.AtYard);
            Assert.Equal(new[] { "prepare", "apply", "reset", "recenter" }, Yard.Calls);
        }

        [Fact]
        public void PendingPlayerMoveBlocksShipyardMoveUntilCancelled()
        {
            Assert.StartsWith("Locating the trade office", Execute("player moveto island 1"));
            Assert.StartsWith("A move is already in progress", Execute(Command));
            Assert.Null(world.ShipyardIsland);
            movement.Cancel();
            Assert.StartsWith("Locating the shipyard", Execute(Command));
        }

        [Fact]
        public void LeavingBoatCancelsPendingMove()
        {
            Start();
            Yard.CanMove = false;
            Assert.StartsWith("Cannot move the boat", movement.Update());
            Assert.Empty(Yard.Calls);
            Assert.Equal(original, Yard.Distances);
        }

        [Fact]
        public void LoadTimeoutRestoresIslandVisibility()
        {
            Start();
            world.Now += 30;
            Assert.StartsWith("Timed out loading the shipyard", movement.Update());
            Assert.Empty(Yard.Calls);
            Assert.Equal(original, Yard.Distances);
        }

        [Theory]
        [InlineData("No shipyard")]
        [InlineData("Occupied")]
        [InlineData("Unsafe physics")]
        public void FailedPreflightLeavesBoatUntouched(string error)
        {
            Start();
            Yard.Error = error;
            Assert.Equal(error, Finish());
            Assert.Equal(new[] { "prepare" }, Yard.Calls);
        }

        [Fact]
        public void RejectedPlacementRestoresBoatAndResetsOriginalSafeState()
        {
            Start();
            Yard.RejectMove = true;
            Assert.StartsWith("Boat physics rejected", Finish());
            Assert.False(Yard.AtYard);
            Assert.Equal(new[] { "prepare", "apply", "reset", "restore", "reset" }, Yard.Calls);
        }

        [Fact]
        public void InterruptedTransferRollsBackBeforeReleasingDestination()
        {
            Start();
            Yard.ThrowOnApply = true;
            Assert.Throws<InvalidOperationException>(() => Finish());
            Assert.False(Yard.AtYard);
            Assert.Equal(new[] { "prepare", "apply", "restore", "reset" }, Yard.Calls);
            Assert.Equal(original, Yard.Distances);
        }
    }
}

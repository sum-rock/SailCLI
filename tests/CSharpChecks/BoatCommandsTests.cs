// Verifies sail control, boat selection, scene readiness and transactional physics updates.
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
        private FakeBoatDestination Destination => world.Destination;

        public BoatCommandsTests()
        {
            movement = new Movement(world);
            original = Destination.Distances;
        }

        private string Execute(string command) => ExecuteLine(command).Text;

        private ConsoleLine ExecuteLine(string command)
        {
            var args = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return args[0].Equals("player", StringComparison.OrdinalIgnoreCase)
                ? PlayerCommand.Execute(args, movement)
                : BoatCommand.Execute(args, movement);
        }

        [Fact]
        public void AdjustsBothReefingDirectionsAndCountsOnlyChanges()
        {
            world.Reefs = new[] { (0.4f, false), (0f, true) };
            Assert.Equal("Set 1 sail.", Execute("boat SAILS Set"));
            Assert.Equal(new[] { (1f, false), (0f, true) }, world.Reefs);
            Assert.Equal("All sails are already set.", Execute("boat sails set"));
            Assert.Equal("Struck 2 sails.", Execute("boat sails STRIKE"));
            Assert.Equal(new[] { (0f, false), (1f, true) }, world.Reefs);
            Assert.Equal("All sails are already furled.", Execute("boat sails strike"));
            Assert.Equal("Set 2 sails.", Execute("boat sails set"));
            Assert.Equal(new[] { (1f, false), (0f, true) }, world.Reefs);
        }

        [Theory]
        [InlineData("boat sails")]
        [InlineData("boat sails furl")]
        [InlineData("boat sails strike 42")]
        [InlineData("boat sails 42 set")]
        public void RejectsInvalidSailCommands(string command)
        {
            world.Reefs = new[] { (0.5f, false) };
            var result = ExecuteLine(command);
            Assert.True(result.IsError);
            Assert.Equal("Usage: boat sails <set|strike>.", result.Text);
            Assert.Equal(0.5f, world.Reefs[0].Length);
        }

        [Fact]
        public void RequiresLoadedWorldAndCurrentBoatWithSails()
        {
            world.IsLoaded = false;
            Assert.StartsWith("Load a world", Execute("boat sails set"));
            world.IsLoaded = true;
            world.Aboard = false;
            Assert.StartsWith("Board a boat", Execute("boat sails strike"));
            world.Aboard = true;
            var result = ExecuteLine("boat sails set");
            Assert.True(result.IsError);
            Assert.Contains("no controllable sails", result.Text);
        }

        [Fact]
        public void LeavesSailsAloneDuringMove()
        {
            world.Reefs = new[] { (1f, false) };
            Start();
            Assert.Equal("A move is already in progress.", Execute("boat sails strike"));
            Assert.Equal(1f, world.Reefs[0].Length);
        }

        private void Start()
        {
            Assert.Equal("Locating the shipyard at Reef Harbor...", Execute(Command));
            Assert.Equal(3, world.DestinationPort);
            Assert.Null(movement.Update());
            Assert.Equal(21000f, Destination.Distances.Load);
        }

        private string Finish()
        {
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            string result = movement.Update()?.Text;
            Assert.Equal(original, Destination.Distances);
            Assert.Null(movement.Update());
            return result;
        }

        [Theory]
        [InlineData("boat moveto shipyard", true)]
        [InlineData("boat moveto dock 1", true)]
        [InlineData("player moveto boat 9", true)]
        [InlineData("player moveto boat 42", false)]
        [InlineData("boat moveto port 8", false)]
        public void FlagsCommandErrorsWithoutColoringProgressOrSuccess(string command, bool error)
        {
            Assert.Equal(error, ExecuteLine(command).IsError);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnlyRejectedTransfersReturnAnError(bool rejected)
        {
            Destination.RejectMove = rejected;
            Start();
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Assert.Equal(rejected, movement.Update()?.IsError);
        }

        [Theory]
        [InlineData("player moveto boat 42")]
        [InlineData("PLAYER  MOVETO BOAT \"42\"")]
        public void UsesBoatSceneIndexIndependentlyOfIslandCount(string command)
        {
            Assert.Equal("Moved to boat 42.", Execute(command));
            Assert.Equal(42, world.BoardingTarget);
            Assert.Null(world.DestinationPort);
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
        [InlineData("boat moveto island 3")]
        [InlineData("boat moveto port")]
        [InlineData("boat moveto port Reef")]
        [InlineData("boat moveto port -1")]
        [InlineData("boat moveto port -1 3")]
        [InlineData("boat moveto port boat 3")]
        [InlineData("boat moveto port 42 -1")]
        [InlineData("boat moveto port 42 3 4")]
        [InlineData("player moveto shipyard 1")]
        public void MalformedCommandsNeverMoveAnything(string command)
        {
            Assert.StartsWith("Usage:", Execute(command));
            Assert.Null(world.DestinationPort);
            Assert.Null(world.BoardingTarget);
        }

        [Theory]
        [InlineData("boat moveto port 3")]
        [InlineData("BOAT MOVETO PORT \"3\"")]
        public void MovesCurrentBoatToDockWithoutTradeOffice(string command)
        {
            Destination.IsReady = false;
            Assert.Equal("Locating the dock at Reef Harbor...", Execute(command));
            Assert.Equal(3, world.DestinationPort);
            Assert.Equal(42, world.SelectedBoat);
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Assert.Empty(Destination.Calls);
            Destination.IsReady = true;
            Assert.Equal("Moved the boat to the dock at Reef Harbor.", Finish());
            Assert.Equal(BoatTarget.Dock, Destination.Target);
            Assert.Equal(new[] { "prepare", "apply", "reset", "recenter" }, Destination.Calls);
        }

        [Theory]
        [InlineData("port")]
        [InlineData("shipyard")]
        public void UsesPortIdsIndependentOfIslandIndexes(string target)
        {
            Assert.StartsWith("Unknown port", Execute($"boat moveto {target} 1"));
            Assert.False(movement.Pending);
            Assert.Contains("at West Bay", Execute($"boat moveto {target} 8"));
            Assert.Equal(8, world.DestinationPort);
        }

        [Fact]
        public void DockMoveRequiresKnownPortAndCurrentBoat()
        {
            Assert.StartsWith("Unknown port", Execute("boat moveto port 2"));
            world.Aboard = false;
            Assert.StartsWith("Board a boat", Execute("boat moveto port 3"));
            Assert.False(movement.Pending);
            Assert.Empty(Destination.Calls);
        }

        [Theory]
        [InlineData("No clear dock at Reef Harbor.")]
        [InlineData("Port \"Reef Harbor\" has no dock.")]
        public void UnavailableDockDoesNotMoveBoat(string error)
        {
            Destination.Error = error;
            Assert.StartsWith("Locating the dock", Execute("boat moveto port 3"));
            Assert.Null(movement.Update());
            Assert.Equal(error, Finish());
            Assert.Equal(BoatTarget.Dock, Destination.Target);
            Assert.Equal(new[] { "prepare" }, Destination.Calls);
        }

        [Fact]
        public void RejectedDockPlacementRollsBackWithoutRecentering()
        {
            Destination.RejectMove = true;
            Assert.StartsWith("Locating the dock", Execute("boat moveto port 3"));
            Assert.Null(movement.Update());
            Assert.StartsWith("Boat physics rejected", Finish());
            Assert.False(Destination.AtDestination);
            Assert.Equal(
                new[] { "prepare", "apply", "reset", "restore", "reset" },
                Destination.Calls
            );
        }

        [Fact]
        public void RejectsUnknownIdsAndMissingBoat()
        {
            Assert.StartsWith("Unknown boat", Execute("player moveto boat 9"));
            Assert.StartsWith("Unknown port", Execute("boat moveto shipyard 2"));
            Assert.Null(world.DestinationPort);
            world.Aboard = false;
            Assert.StartsWith("Board a boat", Execute(Command));
            Assert.Null(movement.Update());
            Assert.Empty(Destination.Calls);
        }

        [Theory]
        [InlineData(false, 42, "shipyard", "shipyard")]
        [InlineData(true, 77, "shipyard", "shipyard")]
        [InlineData(false, 42, "port", "dock")]
        [InlineData(true, 77, "port", "dock")]
        public void MovesSelectedBoatWithoutMovingOrRecenteringPlayer(
            bool aboard,
            int id,
            string target,
            string location
        )
        {
            world.Aboard = aboard;
            Assert.Equal(
                $"Locating the {location} at Reef Harbor...",
                Execute($"boat moveto {target} {id} 3")
            );
            Assert.Equal(id, world.SelectedBoat);
            Assert.Equal(3, world.DestinationPort);
            Assert.Null(movement.Update());
            Assert.Equal($"Moved boat {id} to the {location} at Reef Harbor.", Finish());
            Assert.Equal(
                target == "port" ? BoatTarget.Dock : BoatTarget.Shipyard,
                Destination.Target
            );
            Assert.Null(world.BoardingTarget);
            Assert.Equal(new[] { "prepare", "apply", "reset" }, Destination.Calls);
        }

        [Theory]
        [InlineData("BOAT MOVETO SHIPYARD \"42\" 3")]
        [InlineData("BOAT MOVETO PORT \"42\" 3")]
        public void ExplicitCurrentBoatStillRecentersAfterPhysicsAcceptsMove(string command)
        {
            Assert.StartsWith("Locating", Execute(command));
            Assert.Null(movement.Update());
            Assert.StartsWith("Moved boat 42", Finish());
            Assert.Equal(new[] { "prepare", "apply", "reset", "recenter" }, Destination.Calls);
        }

        [Fact]
        public void InvalidSelectionNeverFallsBackToCurrentBoat()
        {
            Assert.StartsWith("Unknown boat", Execute("boat moveto port 99 3"));
            Assert.StartsWith("Unknown port", Execute("boat moveto port 42 99"));
            Assert.StartsWith("Unknown boat", Execute("boat moveto shipyard 99 3"));
            Assert.StartsWith("Unknown port", Execute("boat moveto shipyard 42 99"));
            Assert.False(movement.Pending);
            Assert.Null(world.SelectedBoat);
            Assert.Empty(Destination.Calls);
        }

        [Fact]
        public void RemoteTransferRollsBackOnRejectedPhysics()
        {
            Destination.RejectMove = true;
            Assert.StartsWith("Locating", Execute("boat moveto shipyard 77 3"));
            Assert.Null(movement.Update());
            Assert.StartsWith("Boat physics rejected", Finish());
            Assert.False(Destination.AtDestination);
            Assert.Equal(
                new[] { "prepare", "apply", "reset", "restore", "reset" },
                Destination.Calls
            );
        }

        [Fact]
        public void WaitsForShipyardWithoutRequiringTradeOffice()
        {
            Destination.IsReady = false;
            Start();
            Assert.Null(movement.Update());
            Assert.StartsWith("A move", Execute("player moveto boat 42"));
            Assert.Null(world.BoardingTarget);
            Destination.IsReady = true;
            Assert.Equal("Moved the boat to the shipyard at Reef Harbor.", Finish());
            Assert.Equal(BoatTarget.Shipyard, Destination.Target);
            Assert.True(Destination.AtDestination);
            Assert.Equal(new[] { "prepare", "apply", "reset", "recenter" }, Destination.Calls);
        }

        [Fact]
        public void PendingPlayerMoveBlocksShipyardMoveUntilCancelled()
        {
            Assert.StartsWith("Locating the trade office", Execute("player moveto port 8"));
            Assert.StartsWith("A move is already in progress", Execute(Command));
            Assert.Null(world.DestinationPort);
            movement.Cancel();
            Assert.StartsWith("Locating the shipyard", Execute(Command));
        }

        [Fact]
        public void ReportsWhyTheSelectedBoatCannotMove()
        {
            Destination.UnavailableReason = "The selected boat is no longer loaded.";
            Execute("boat moveto port 77 3");
            Assert.Equal(
                "Cannot move boat 77. The selected boat is no longer loaded.",
                movement.Update()?.Text
            );
            Assert.Equal(original, Destination.Distances);
            Assert.Empty(Destination.Calls);
        }

        [Theory]
        [InlineData("port")]
        [InlineData("shipyard")]
        public void WakesDistantBoatOnlyForPlacement(string target)
        {
            Destination.Active = false;
            Destination.IsReady = false;
            Execute($"boat moveto {target} 77 3");
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Assert.False(Destination.Active);
            Destination.IsReady = true;
            Assert.StartsWith("Moved boat 77", Finish());
            Assert.True(Destination.Active);
            Assert.Null(world.BoardingTarget);
            Assert.Equal(new[] { "prepare", "apply", "reset" }, Destination.Calls);
        }

        [Fact]
        public void WaitsForThreeReadyFramesAfterAWorldShift()
        {
            Destination.Active = false;
            Execute("boat moveto port 77 3");
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Destination.IsReady = false;
            Assert.Null(movement.Update());
            Destination.IsReady = true;
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Assert.False(Destination.Active);
            Assert.Empty(Destination.Calls);
            Assert.Equal("Moved boat 77 to the dock at Reef Harbor.", movement.Update()?.Text);
            Assert.Equal(original, Destination.Distances);
        }

        [Fact]
        public void RejectedDistantMoveRestoresHiddenBoat()
        {
            Destination.Active = false;
            Destination.RejectMove = true;
            Execute("boat moveto port 77 3");
            Assert.Null(movement.Update());
            Assert.StartsWith("Boat physics rejected", Finish());
            Assert.False(Destination.Active);
            Assert.False(Destination.AtDestination);
        }

        [Fact]
        public void LeavingBoatCancelsPendingMove()
        {
            Start();
            Destination.UnavailableReason = "You left the boat.";
            Assert.StartsWith("Cannot move the boat", movement.Update()?.Text);
            Assert.Empty(Destination.Calls);
            Assert.Equal(original, Destination.Distances);
        }

        [Fact]
        public void LoadTimeoutRestoresIslandVisibility()
        {
            Start();
            world.Now += 30;
            Assert.StartsWith("Timed out loading the shipyard", movement.Update()?.Text);
            Assert.Empty(Destination.Calls);
            Assert.Equal(original, Destination.Distances);
        }

        [Theory]
        [InlineData("No shipyard")]
        [InlineData("Occupied")]
        [InlineData("Unsafe physics")]
        public void FailedPreflightLeavesBoatUntouched(string error)
        {
            Start();
            Destination.Error = error;
            Assert.Equal(error, Finish());
            Assert.Equal(new[] { "prepare" }, Destination.Calls);
        }

        [Fact]
        public void RejectedPlacementRestoresBoatAndResetsOriginalSafeState()
        {
            Start();
            Destination.RejectMove = true;
            Assert.StartsWith("Boat physics rejected", Finish());
            Assert.False(Destination.AtDestination);
            Assert.Equal(
                new[] { "prepare", "apply", "reset", "restore", "reset" },
                Destination.Calls
            );
        }

        [Fact]
        public void InterruptedTransferRollsBackBeforeReleasingDestination()
        {
            Start();
            Destination.ThrowOnApply = true;
            Assert.Throws<InvalidOperationException>(() => Finish());
            Assert.False(Destination.AtDestination);
            Assert.Equal(new[] { "prepare", "apply", "restore", "reset" }, Destination.Calls);
            Assert.Equal(original, Destination.Distances);
        }
    }
}

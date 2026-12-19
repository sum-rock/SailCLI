// Covers geographic input, navigation readings and rollback of direct boat moves.
using System;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class NavigationTests
    {
        private readonly FakeWorld world = new();
        private readonly Movement movement;

        public NavigationTests() => movement = new Movement(world);

        private ConsoleLine Execute(string input)
        {
            string[] args = input.Split(' ');
            return args[0] == "boat"
                ? BoatCommand.Execute(args, movement)
                : PlayerCommand.Execute(args, movement);
        }

        [Fact]
        public void MovesToIndexedObjectWithoutStartingAnIslandMove()
        {
            var result = Execute("player MOVETO OBJECT 45");
            Assert.False(result.IsError);
            Assert.Equal(45, world.ObjectTarget);
            Assert.False(movement.Pending);
        }

        [Fact]
        public void ReportsMissingObjectWithoutMoving()
        {
            var result = Execute("player moveto object 999");
            Assert.True(result.IsError);
            Assert.Equal("Unknown object 999.", result.Text);
            Assert.Null(world.ObjectTarget);
        }

        [Theory]
        [InlineData("26 -12")]
        [InlineData("46 32")]
        public void AcceptsWorldBorder(string coords)
        {
            Assert.False(Execute("player moveto coords " + coords).IsError);
            Assert.False(Execute("boat moveto coords " + coords).IsError);
        }

        [Theory]
        [InlineData("25.99 0")]
        [InlineData("46.01 0")]
        [InlineData("36 -12.01")]
        [InlineData("36 32.01")]
        public void RejectsMovesBeyondWorldBorder(string coords)
        {
            Assert.True(Execute("player moveto coords " + coords).IsError);
            Assert.True(Execute("boat moveto coords 77 " + coords + " nearby").IsError);
            Assert.Null(world.TargetCoords);
            Assert.False(movement.Pending);
        }

        [Fact]
        public void NearbyBoatOffsetCanCrossTheBorder()
        {
            var corner = new Coordinates(46, -12);
            Assert.False(corner.OffsetBy(east: -10, north: 0).InWorld);
            Assert.False(corner.OffsetBy(east: 0, north: 10).InWorld);
            Assert.True(corner.OffsetBy(east: 10, north: -10).InWorld);
        }

        [Fact]
        public void ResolvesLiveBoatNamesWithoutGuessingAnId()
        {
            world.RegisteredBoats = new[] { (932, "Trade-Cog"), (40, "Another") };
            Assert.False(Execute("boat moveto player cog").IsError);
            Assert.Equal(932, world.SelectedBoat);
            world.RegisteredBoats = new[] { (12, "Trade-Cog"), (23, "Cog") };
            Assert.True(Execute("boat moveto player COG").IsError);
            Assert.True(Execute("boat moveto player junk").IsError);
            Assert.Equal(932, world.SelectedBoat);
            Assert.False(Execute("boat moveto player 23").IsError);
            Assert.Equal(23, world.SelectedBoat);
        }

        [Theory]
        [InlineData("boat moveto coords 77 32 4 nearby")]
        [InlineData("player moveto coords 32 4")]
        public void WaitsForEveryIslandAndRestoresVisibility(string command)
        {
            var second = new FakeBoatDestination { IsReady = false };
            world.Scenery = new IIslandDestination[] { world, second };
            var firstDistances = world.Distances;
            var secondDistances = second.Distances;
            Assert.False(Execute(command).IsError);
            Assert.True(movement.Pending);
            Assert.Null(movement.Update());
            Assert.NotEqual(firstDistances, world.Distances);
            Assert.NotEqual(secondDistances, second.Distances);
            for (int i = 0; i < 4; i++)
                Assert.Null(movement.Update());
            Assert.Null(world.TargetCoords);
            second.IsReady = true;
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            Assert.False(movement.Update().Value.IsError);
            Assert.Equal(new Coordinates(32, 4), world.TargetCoords.Value);
            Assert.Equal(firstDistances, world.Distances);
            Assert.Equal(secondDistances, second.Distances);
            Assert.False(movement.Pending);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void FailedSceneryWaitNeverMovesThePlayer(bool timeout)
        {
            world.Scenery = new IIslandDestination[] { world };
            var original = world.Distances;
            Execute("player moveto coords 32 4");
            Assert.Null(movement.Update());
            if (timeout)
                world.Now += 31;
            else
                world.CanMove = false;
            Assert.True(movement.Update().Value.IsError);
            Assert.Null(world.TargetCoords);
            Assert.Equal(original, world.Distances);
            Assert.False(movement.Pending);
        }

        [Fact]
        public void CancellingBoatMoveRestoresEveryIslandAndReleasesPendingMove()
        {
            var second = new FakeBoatDestination();
            world.Scenery = new IIslandDestination[] { world, second };
            var original = world.Distances;
            var other = second.Distances;
            Assert.StartsWith("Locating scenery at", Execute("boat moveto coords 77 30 4").Text);
            Assert.Null(movement.Update());
            movement.Cancel();
            Assert.False(movement.Pending);
            Assert.Null(movement.Update());
            Assert.Null(world.SelectedBoat);
            Assert.Equal(original, world.Distances);
            Assert.Equal(other, second.Distances);
        }

        [Fact]
        public void UsesLatitudeFirstAndEastPositive()
        {
            Assert.False(Execute("player moveto coords 35.5 -1.25").IsError);
            var coords = world.TargetCoords.Value;
            Assert.Equal("35.50000 -1.25000", coords.ToString());
            Assert.Equal((-11250f, -4500f), coords.OffsetFrom(new Coordinates(36, 0)));
            Assert.False(movement.Pending);
            Assert.StartsWith("Latitude", Execute("player get coords").Text);
        }

        [Theory]
        [InlineData("player moveto up", 5)]
        [InlineData("player MOVETO UP 2.5", 2.5f)]
        public void RaisesPlayer(string command, float expected)
        {
            Assert.False(Execute(command).IsError);
            Assert.Equal(expected, world.Height);
        }

        [Theory]
        [InlineData("player get heading port Gold Rock City", "heading port Gold Rock City")]
        [InlineData("player GET DISTANCE PORT 12", "distance port 12")]
        [InlineData("player get distance port \"Sen'na\"", "distance port Sen'na")]
        [InlineData("player get distance boat dhow", "distance boat dhow")]
        [InlineData("player get heading island 0", "heading island 0")]
        [InlineData("player get distance object 45", "distance object 45")]
        public void ResolvesNavigationArguments(string command, string expected) =>
            Assert.Equal(expected, Execute(command).Text);

        [Theory]
        [InlineData(0, 1, 0)]
        [InlineData(1, 0, 90)]
        [InlineData(0, -1, 180)]
        [InlineData(-1, 0, 270)]
        [InlineData(-1, 1, 315)]
        public void MeasuresClockwiseFromNorth(float east, float north, int degrees) =>
            Assert.Equal($"Heading: {degrees}°.", Coordinates.Reading(true, east, north, 0).Text);

        [Fact]
        public void MeasuresHorizontalDistanceAndRejectsUndefinedBearing()
        {
            Assert.True(Coordinates.Reading(true, 0, 0, 0).IsError);
            Assert.Equal("Distance: 5 m (0.00056°).", Coordinates.Reading(false, 3, 4, 0).Text);
            Assert.Equal(
                "Distance: 139.957 miles (1°).",
                Coordinates.Reading(false, 0, 9000, 0.008f).Text
            );
        }

        [Theory]
        [InlineData("boat moveto coords 31 2.5", 42, false)]
        [InlineData("boat moveto coords 31 2.5 nearby", 42, true)]
        [InlineData("boat moveto coords 77 31 2.5", 77, false)]
        [InlineData("boat moveto coords COG 31 2.5 NEARBY", 40, true)]
        public void DistinguishesBoatFromLatitude(string command, int expected, bool nearby)
        {
            Assert.False(Execute(command).IsError);
            Assert.Equal(expected, world.SelectedBoat);
            Assert.Equal(nearby, world.Nearby);
            Assert.Equal(new Coordinates(31, 2.5f), world.TargetCoords.Value);
        }

        [Theory]
        [InlineData("boat moveto player", 42)]
        [InlineData("boat moveto player 77", 77)]
        [InlineData("boat moveto player junk", 80)]
        public void RequestsBoardingAtPlayer(string command, int expected)
        {
            Assert.False(Execute(command).IsError);
            Assert.Equal(expected, world.SelectedBoat);
            Assert.Null(world.TargetCoords);
            Assert.False(world.Nearby);
        }

        [Theory]
        [InlineData("player moveto object")]
        [InlineData("player moveto object -1")]
        [InlineData("player moveto object anchor")]
        [InlineData("player moveto object 45 extra")]
        [InlineData("player moveto coords NaN 0")]
        [InlineData("player moveto coords 0 Infinity")]
        [InlineData("player moveto coords 91 0")]
        [InlineData("player moveto coords 0 -181")]
        [InlineData("player moveto coords 1")]
        [InlineData("player moveto coords 2 4 nearby")]
        [InlineData("player moveto up 0")]
        [InlineData("player moveto up -3")]
        [InlineData("player moveto up 1 2")]
        [InlineData("player get coords 4")]
        [InlineData("player get heading port")]
        [InlineData("player get distance object -1")]
        [InlineData("player get distance island 1 2")]
        [InlineData("player get distance ship 1")]
        [InlineData("boat moveto coords")]
        [InlineData("boat moveto coords 42 0 NaN")]
        [InlineData("boat moveto coords 1 2 bogus")]
        [InlineData("boat moveto coords -1 2 3")]
        [InlineData("boat moveto player nearby")]
        [InlineData("boat moveto player 42 77")]
        public void RejectsMalformedInputs(string command)
        {
            Assert.True(Execute(command).IsError);
            Assert.Null(world.ObjectTarget);
            Assert.Null(world.Height);
            Assert.Null(world.SelectedBoat);
            Assert.Null(world.TargetCoords);
        }

        [Theory]
        [InlineData("player moveto object 45")]
        [InlineData("player moveto up")]
        [InlineData("player moveto coords 36 0")]
        [InlineData("boat moveto player")]
        [InlineData("boat moveto coords 36 2 nearby")]
        public void GuardsMovesWhileLoadingOrAlreadyMoving(string command)
        {
            world.IsLoaded = false;
            Assert.True(Execute(command).IsError);
            Assert.True(Execute("player get coords").IsError);
            world.IsLoaded = true;
            Assert.False(Execute("boat moveto island 3").IsError);
            Assert.Equal("A move is already in progress.", Execute(command).Text);
            Assert.False(Execute("player get coords").IsError);
        }

        [Theory]
        [InlineData(true, 100, true)]
        [InlineData(false, 50, false)]
        [InlineData(true, 100.1f, false)]
        public void OnlyIncludesOwnedBoatsWithinRadius(bool owned, float meters, bool expected) =>
            Assert.Equal(expected, BoatMove.IncludeNearby(owned, meters * meters));

        [Fact]
        public void CommitsAllBoatsBeforeFinishing()
        {
            var first = new FakeBoatDestination();
            var second = new FakeBoatDestination();
            var result = BoatMove.Commit(
                new[] { first, second },
                () =>
                {
                    Assert.True(first.AtDestination && second.AtDestination);
                    return "Done.";
                }
            );
            Assert.False(result.IsError);
            Assert.True(first.AtDestination && second.AtDestination);
        }

        [Fact]
        public void RollsBackAllAppliedBoatsWhenSecondHullFails()
        {
            var first = new FakeBoatDestination();
            var second = new FakeBoatDestination { RejectMove = true, Label = "Blocked boat" };
            var third = new FakeBoatDestination();
            var result = BoatMove.Commit(
                new[] { first, second, third },
                () => throw new InvalidOperationException()
            );
            Assert.True(result.IsError);
            Assert.Contains("Blocked boat", result.Text);
            Assert.False(first.AtDestination);
            Assert.False(second.AtDestination);
            Assert.Empty(third.Calls);
        }

        [Fact]
        public void RestoresBoatIfNoClearDeckSpace()
        {
            var boat = new FakeBoatDestination();
            var result = BoatMove.Commit(new[] { boat }, () => ConsoleLine.Error("No clear deck."));
            Assert.True(result.IsError);
            Assert.False(boat.AtDestination);
        }
    }
}

// Exercises player commands across simulated frames without loading Sailwind or Unity.
using System;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class PlayerCommandsTests
    {
        private const string Command = "player moveto island 1";
        private const string Started = "Locating the trade office on West Bay...";
        private const string Moved = "Moved to the trade office on West Bay.";
        private readonly FakeWorld world = new();
        private readonly PlayerCommands player;
        private readonly IslandDistances original;

        public PlayerCommandsTests()
        {
            player = new PlayerCommands(world: world);
            original = world.Distances;
        }

        private void StartLoading()
        {
            Assert.Equal(Started, player.Execute(Command));
            Assert.Null(player.Update());
            Assert.Equal(new IslandDistances(41000f, 41000f, 41000f), world.Distances);
        }

        private string Finish()
        {
            Assert.Null(player.Update());
            Assert.Null(player.Update());
            string result = player.Update();
            Assert.Equal(original, world.Distances);
            Assert.Null(player.Update());
            return result;
        }

        [Theory]
        [InlineData("player moveto island \"West Bay\"")]
        [InlineData("PLAYER   MoveTo ISLAND \"west bay\"")]
        [InlineData("player moveto island \"1\"")]
        [InlineData(Command)]
        public void ResolvesNamesAndIds(string command)
        {
            Assert.Equal(Started, player.Execute(command));
            Assert.Null(player.Update());
            Assert.Equal(Moved, Finish());
            Assert.Equal(new[] { 2f }, world.Attempts);
        }

        [Theory]
        [InlineData("player moveto island")]
        [InlineData("player moveto island \"\"")]
        [InlineData("player moveto island \"   \"")]
        [InlineData("player moveto island \"West Bay")]
        [InlineData("player moveto island West Bay")]
        [InlineData("player moveto island \"1\" extra")]
        [InlineData("player moveto boat 1")]
        public void RejectsMalformedCommands(string command)
        {
            Assert.StartsWith("Usage:", player.Execute(command));
            Assert.Null(player.Update());
            Assert.Equal(original, world.Distances);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("2")]
        [InlineData("-1")]
        [InlineData("99")]
        [InlineData("West")]
        public void RejectsUnknownOrPartialTargets(string target)
        {
            Assert.StartsWith("Unknown island", player.Execute("player moveto island " + target));
            Assert.Null(player.Update());
        }

        [Fact]
        public void DuplicateNamesRequireId()
        {
            world.Names[3] = "WEST BAY";
            Assert.StartsWith(
                "Multiple islands",
                player.Execute("player moveto island \"West Bay\"")
            );
            Assert.Equal(Started, player.Execute(Command));
        }

        [Fact]
        public void RequiresLoadedWorld()
        {
            world.IsLoaded = false;
            Assert.StartsWith("Load a world", player.Execute(Command));
            Assert.Null(player.Update());
        }

        [Fact]
        public void UnavailableIslandReportsLoadFailure()
        {
            world.IslandAvailable = false;
            Assert.Equal("Cannot load island \"West Bay\".", player.Execute(Command));
            Assert.Null(player.Update());
        }

        [Fact]
        public void MissingOfficeDoesNotStartLoading()
        {
            Assert.Equal(
                "Island \"Reef\" has no trade office.",
                player.Execute("player moveto island reef")
            );
            Assert.Null(player.Update());
            Assert.Empty(world.Attempts);
            Assert.Equal(original, world.Distances);
        }

        [Fact]
        public void NearbyMovePreservesLargerVisibilityDistances()
        {
            world.Distance = 0f;
            player.Execute(Command);
            Assert.Null(player.Update());
            Assert.Equal(original, world.Distances);
            Assert.Equal(Moved, Finish());
        }

        [Fact]
        public void ReadinessMustBeContinuousAndConcurrentMovesAreRejected()
        {
            StartLoading();
            Assert.Null(player.Update());
            Assert.Null(player.Update());
            world.IsReady = false;
            Assert.Null(player.Update());
            Assert.Equal(
                "A move is already in progress.",
                player.Execute("player moveto island Reef")
            );
            world.IsReady = true;
            Assert.Equal(Moved, Finish());
            Assert.Single(world.Attempts);
        }

        [Fact]
        public void UnavailableClerkTimesOutAndAllowsRetry()
        {
            world.IsReady = false;
            StartLoading();
            world.Now += 29f;
            Assert.Null(player.Update());
            world.Now += 1f;
            Assert.StartsWith("Timed out", player.Update());
            Assert.Empty(world.Attempts);
            Assert.Equal(original, world.Distances);
            Assert.Equal(Started, player.Execute(Command));
        }

        [Fact]
        public void CancellationRestoresVisibilityAndStopsPendingMove()
        {
            StartLoading();
            player.Cancel();
            Assert.Equal(original, world.Distances);
            Assert.Null(player.Update());
            Assert.Equal(Started, player.Execute(Command));
        }

        [Fact]
        public void InvalidPlayerStateInterruptsLoading()
        {
            StartLoading();
            world.CanMove = false;
            Assert.StartsWith("Cannot move", player.Update());
            Assert.Empty(world.Attempts);
            Assert.Equal(original, world.Distances);
        }

        [Fact]
        public void StopsAtFirstClearPosition()
        {
            world.Place = distance => distance == 2.5f ? Placement.Moved : Placement.Blocked;
            StartLoading();
            Assert.Equal(Moved, Finish());
            Assert.Equal(new[] { 2f, 2.5f }, world.Attempts);
        }

        [Fact]
        public void ReportsBlockedCounterAfterTryingEveryPosition()
        {
            world.Place = _ => Placement.Blocked;
            StartLoading();
            Assert.StartsWith("No clear standing space", Finish());
            Assert.Equal(new[] { 2f, 2.5f, 1.5f, 3f }, world.Attempts);
        }

        [Fact]
        public void FailedDisembarkDoesNotRetryPlacement()
        {
            world.Place = _ => Placement.CannotDisembark;
            StartLoading();
            Assert.StartsWith("Could not disembark", Finish());
            Assert.Single(world.Attempts);
        }

        [Fact]
        public void PlacementExceptionRestoresVisibilityAndAllowsRetry()
        {
            world.Place = _ => throw new InvalidOperationException();
            StartLoading();
            Assert.Throws<InvalidOperationException>(() => Finish());
            Assert.Equal(original, world.Distances);
            Assert.Equal(Started, player.Execute(Command));
        }
    }
}

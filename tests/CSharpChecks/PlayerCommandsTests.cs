// Exercises player commands across simulated frames without loading Sailwind or Unity.
using System;
using SailCLI.Player;
using SailCLI.Util;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class PlayerCommandsTests
    {
        private const string Command = "player moveto island 1";
        private const string Started = "Locating the trade office on West Bay...";
        private const string Moved = "Moved to the trade office on West Bay.";
        private readonly FakeWorld world = new();
        private readonly Movement movement;
        private readonly IslandDistances original;

        public PlayerCommandsTests()
        {
            movement = new Movement(world: world);
            original = world.Distances;
        }

        private string Execute(string command) => ExecuteLine(command).Text;

        private ConsoleLine ExecuteLine(string command) =>
            PlayerCommand.Execute(
                command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries),
                movement
            );

        private void StartLoading()
        {
            Assert.Equal(Started, Execute(Command));
            Assert.Null(movement.Update());
            Assert.Equal(new IslandDistances(41000f, 41000f, 41000f), world.Distances);
        }

        private string Finish()
        {
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            string result = movement.Update()?.Text;
            Assert.Equal(original, world.Distances);
            Assert.Null(movement.Update());
            return result;
        }

        [Fact]
        public void DistinguishesPlayerErrorsFromProgress()
        {
            Assert.True(ExecuteLine("player moveto island 3").IsError);
            Assert.False(ExecuteLine(Command).IsError);
            Assert.True(ExecuteLine(Command).IsError);
            world.Now += 30;
            Assert.True(movement.Update()?.IsError);
        }

        [Theory]
        [InlineData("PLAYER   MoveTo ISLAND 1")]
        [InlineData("player moveto island \"1\"")]
        [InlineData(Command)]
        public void ResolvesIslandIndex(string command)
        {
            Assert.Equal(Started, Execute(command));
            Assert.Null(movement.Update());
            Assert.Equal(Moved, Finish());
            Assert.Equal(new[] { 2f }, world.Attempts);
        }

        [Theory]
        [InlineData("player moveto island")]
        [InlineData("player moveto island \"West Bay\"")]
        [InlineData("player moveto island Reef")]
        [InlineData("player moveto island -1")]
        [InlineData("player moveto island 1.5")]
        [InlineData("player moveto island 2147483648")]
        [InlineData("player moveto island \"\"")]
        [InlineData("player moveto island \"   \"")]
        [InlineData("player moveto island \"West Bay")]
        [InlineData("player moveto island West Bay")]
        [InlineData("player moveto island \"1\" extra")]
        [InlineData("player moveto boat foo")]
        public void RejectsMalformedCommands(string command)
        {
            Assert.StartsWith("Usage: player moveto island <index>", Execute(command));
            Assert.Null(movement.Update());
            Assert.Equal(original, world.Distances);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("2")]
        [InlineData("99")]
        public void RejectsUnknownIndexes(string target)
        {
            Assert.StartsWith("Unknown island", Execute("player moveto island " + target));
            Assert.Null(movement.Update());
        }

        [Fact]
        public void RequiresLoadedWorld()
        {
            world.IsLoaded = false;
            Assert.StartsWith("Load a world", Execute(Command));
            Assert.Null(movement.Update());
        }

        [Fact]
        public void UnavailableIslandReportsLoadFailure()
        {
            world.IslandAvailable = false;
            Assert.Equal("Cannot load island \"West Bay\".", Execute(Command));
            Assert.Null(movement.Update());
        }

        [Fact]
        public void MissingOfficeDoesNotStartLoading()
        {
            Assert.Equal("Island \"Reef\" has no trade office.", Execute("player moveto island 3"));
            Assert.Null(movement.Update());
            Assert.Empty(world.Attempts);
            Assert.Equal(original, world.Distances);
        }

        [Fact]
        public void NearbyMovePreservesLargerVisibilityDistances()
        {
            world.Distance = 0f;
            Execute(Command);
            Assert.Null(movement.Update());
            Assert.Equal(original, world.Distances);
            Assert.Equal(Moved, Finish());
        }

        [Fact]
        public void ReadinessMustBeContinuousAndConcurrentMovesAreRejected()
        {
            StartLoading();
            Assert.Null(movement.Update());
            Assert.Null(movement.Update());
            world.IsReady = false;
            Assert.Null(movement.Update());
            Assert.Equal("A move is already in progress.", Execute("player moveto island 3"));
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
            Assert.Null(movement.Update());
            world.Now += 1f;
            Assert.StartsWith("Timed out", movement.Update()?.Text);
            Assert.Empty(world.Attempts);
            Assert.Equal(original, world.Distances);
            Assert.Equal(Started, Execute(Command));
        }

        [Fact]
        public void CancellationRestoresVisibilityAndStopsPendingMove()
        {
            StartLoading();
            movement.Cancel();
            Assert.Equal(original, world.Distances);
            Assert.Null(movement.Update());
            Assert.Equal(Started, Execute(Command));
        }

        [Fact]
        public void InvalidPlayerStateInterruptsLoading()
        {
            StartLoading();
            world.CanMove = false;
            Assert.StartsWith("Cannot move", movement.Update()?.Text);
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
            Assert.Equal(Started, Execute(Command));
        }
    }
}

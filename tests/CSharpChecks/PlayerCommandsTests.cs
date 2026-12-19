// Exercises player commands across simulated frames without loading Sailwind or Unity.
using System;
using SailCLI.Player;
using SailCLI.Util;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class PlayerCommandsTests
    {
        private const string Command = "player moveto port 8";
        private const string Started = "Locating the trade office at West Bay...";
        private const string Moved = "Moved to the trade office at West Bay.";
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

        [Theory]
        [InlineData("player set needs hunger 75", 75, 20, 30, "Set hunger to 75%.")]
        [InlineData("player SET Needs SLEEP 0", 10, 0, 30, "Set sleep to 0%.")]
        [InlineData("player set needs thirst 50", 10, 20, 50, "Set thirst to 50%.")]
        [InlineData("player set needs all 100", 100, 100, 100, "Set all needs to 100%.")]
        public void SetsSelectedNeeds(
            string command,
            int hunger,
            int sleep,
            int thirst,
            string message
        )
        {
            var result = ExecuteLine(command);
            Assert.False(result.IsError);
            Assert.Equal(message, result.Text);
            Assert.Equal((hunger, sleep, thirst), world.Needs);
        }

        [Theory]
        [InlineData("player set needs")]
        [InlineData("player set needs food 10")]
        [InlineData("player set needs all")]
        [InlineData("player set needs all 50 extra")]
        [InlineData("player set needs all -1")]
        [InlineData("player set needs all 101")]
        [InlineData("player set needs all 1.5")]
        [InlineData("player set needs all 50%")]
        [InlineData("player set needs all 2147483648")]
        public void RejectsInvalidNeedsPercentagesAndTargets(string command)
        {
            var result = ExecuteLine(command);
            Assert.True(result.IsError);
            Assert.StartsWith("Usage: player set needs", result.Text);
            Assert.Equal((10, 20, 30), world.Needs);
        }

        [Fact]
        public void InvalidDecayCommandShowsDecayUsageWithoutChangingNeeds()
        {
            var result = ExecuteLine("player set needs decay 10");
            Assert.True(result.IsError);
            Assert.Equal("Usage: player set needs decay <on|off>.", result.Text);
            Assert.Equal((10, 20, 30), world.Needs);
            Assert.True(world.NeedsDecay);
        }

        [Theory]
        [InlineData("player set")]
        [InlineData("player get status")]
        [InlineData("player set status all 100")]
        [InlineData("player set status sleep 0")]
        [InlineData("player set status decay off")]
        public void RejectsUnknownCommandsWithoutChangingNeeds(string command)
        {
            Assert.True(ExecuteLine(command).IsError);
            Assert.Equal((10, 20, 30), world.Needs);
            Assert.True(world.NeedsDecay);
        }

        [Fact]
        public void RequiresLoadedWorldToSetNeeds()
        {
            world.IsLoaded = false;
            var result = ExecuteLine("player set needs all 100");
            Assert.True(result.IsError);
            Assert.StartsWith("Load a world", result.Text);
            Assert.Equal((10, 20, 30), world.Needs);
        }

        [Theory]
        [InlineData(0, "lions", 35, 20, 30, 40)]
        [InlineData(1, "dragons", 10, 45, 30, 40)]
        [InlineData(2, "crowns", 10, 20, 55, 40)]
        [InlineData(3, "gold", 10, 20, 30, 65)]
        public void AddsMoneyOnlyToSelectedCurrency(
            int id,
            string currency,
            int lions,
            int dragons,
            int crowns,
            int gold
        )
        {
            var result = ExecuteLine($"player GIVE Money {id} 25");
            Assert.False(result.IsError);
            Assert.Contains($"Added 25 {currency}", result.Text);
            Assert.Equal(new[] { lions, dragons, crowns, gold }, world.PlayerBalances);
        }

        [Theory]
        [InlineData("player give")]
        [InlineData("player give gold lions 1")]
        [InlineData("player give money lions 1")]
        [InlineData("player give money 4 1")]
        [InlineData("player give money -1 1")]
        [InlineData("player give money 0")]
        [InlineData("player give money 0 5 extra")]
        [InlineData("player give money 0 0")]
        [InlineData("player give money 0 -1")]
        [InlineData("player give money 0 1.5")]
        [InlineData("player give money 0 2147483648")]
        public void RejectsInvalidMoneyCommands(string command)
        {
            var result = ExecuteLine(command);
            Assert.True(result.IsError);
            Assert.StartsWith("Usage: player give money", result.Text);
            Assert.Equal(new[] { 10, 20, 30, 40 }, world.PlayerBalances);
        }

        [Fact]
        public void PreventsBalanceOverflow()
        {
            Assert.False(ExecuteLine("player give money 0 2147483637").IsError);
            Assert.True(ExecuteLine("player give money 0 1").IsError);
            Assert.Equal(int.MaxValue, world.PlayerBalances[0]);
        }

        [Fact]
        public void RequiresLoadedWorldAndAvailableBalance()
        {
            const string command = "player give money 2 10";
            world.IsLoaded = false;
            Assert.True(ExecuteLine(command).IsError);
            Assert.Equal(30, world.PlayerBalances[2]);
            world.IsLoaded = true;
            world.PlayerBalances = null;
            Assert.True(ExecuteLine(command).IsError);
            world.PlayerBalances = new int[2];
            Assert.True(ExecuteLine(command).IsError);
        }

        [Theory]
        [InlineData(0, "alankh", 35, 20, 30)]
        [InlineData(1, "emerald", 10, 45, 30)]
        [InlineData(2, "aestrin", 10, 20, 55)]
        public void AddsReputationOnlyInSelectedRegion(
            int id,
            string region,
            int alankh,
            int emerald,
            int aestrin
        )
        {
            var result = ExecuteLine($"player GIVE Rep {id} 25");
            Assert.False(result.IsError);
            Assert.Contains($"Added 25 reputation in {region}", result.Text);
            Assert.Equal(new[] { alankh, emerald, aestrin }, world.Reputation);
        }

        [Theory]
        [InlineData("player give rep")]
        [InlineData("player give rep 1")]
        [InlineData("player give rep emerald 20")]
        [InlineData("player give rep 3 20")]
        [InlineData("player give rep -1 20")]
        [InlineData("player give rep all 20")]
        [InlineData("player give rep 0 1 extra")]
        [InlineData("player give rep 0 0")]
        [InlineData("player give rep 0 -10")]
        [InlineData("player give rep 0 1.5")]
        [InlineData("player give rep 0 2147483648")]
        public void RejectsInvalidReputationCommands(string command)
        {
            var result = ExecuteLine(command);
            Assert.True(result.IsError);
            Assert.StartsWith("Usage: player give rep", result.Text);
            Assert.Equal(new[] { 10, 20, 30 }, world.Reputation);
        }

        [Fact]
        public void LimitsReputationBeforeAddingToAvoidOverflow()
        {
            world.Reputation[2] = 999990;
            Assert.Equal(
                "Added 9 reputation in aestrin. Total: 999999.",
                Execute("player give rep 2 2147483647")
            );
            Assert.Contains("already at the maximum", Execute("player give rep 2 1"));
            Assert.Equal(999999, world.Reputation[2]);
        }

        [Fact]
        public void RequiresLoadedWorldAndAvailableReputation()
        {
            const string command = "player give rep 1 100";
            world.IsLoaded = false;
            Assert.True(ExecuteLine(command).IsError);
            Assert.Equal(20, world.Reputation[1]);
            world.IsLoaded = true;
            world.Reputation = null;
            Assert.True(ExecuteLine(command).IsError);
        }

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
            Assert.True(ExecuteLine("player moveto port 3").IsError);
            Assert.False(ExecuteLine(Command).IsError);
            Assert.True(ExecuteLine(Command).IsError);
            world.Now += 30;
            Assert.True(movement.Update()?.IsError);
        }

        [Theory]
        [InlineData("PLAYER   MoveTo PORT 8")]
        [InlineData("player moveto port \"8\"")]
        [InlineData(Command)]
        public void ResolvesPortId(string command)
        {
            Assert.Equal(Started, Execute(command));
            Assert.Null(movement.Update());
            Assert.Equal(Moved, Finish());
            Assert.Equal(new[] { 2f }, world.Attempts);
        }

        [Theory]
        [InlineData("player moveto island 1")]
        [InlineData("player moveto port")]
        [InlineData("player moveto port \"West Bay\"")]
        [InlineData("player moveto port Reef")]
        [InlineData("player moveto port -1")]
        [InlineData("player moveto port 1.5")]
        [InlineData("player moveto port 2147483648")]
        [InlineData("player moveto port \"\"")]
        [InlineData("player moveto port \"   \"")]
        [InlineData("player moveto port \"West Bay")]
        [InlineData("player moveto port West Bay")]
        [InlineData("player moveto port \"8\" extra")]
        [InlineData("player moveto boat foo")]
        public void RejectsMalformedCommands(string command)
        {
            Assert.StartsWith("Usage: player moveto port <port id>", Execute(command));
            Assert.Null(movement.Update());
            Assert.Equal(original, world.Distances);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("1")]
        [InlineData("2")]
        [InlineData("99")]
        public void RejectsUnknownIndexes(string target)
        {
            Assert.StartsWith("Unknown port", Execute("player moveto port " + target));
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
            Assert.Equal("Cannot load port \"West Bay\".", Execute(Command));
            Assert.Null(movement.Update());
        }

        [Fact]
        public void MissingOfficeDoesNotStartLoading()
        {
            Assert.Equal(
                "Port \"Reef Harbor\" has no trade office.",
                Execute("player moveto port 3")
            );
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
            Assert.Equal("A move is already in progress.", Execute("player moveto port 3"));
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

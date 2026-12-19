// Exercises player controls, progression and item commands against a simulated world.
using SailCLI.Player;
using SailCLI.Util;
using SailCLI.World;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class PlayerInventoryTests
    {
        private readonly FakeWorld world = new();

        private ConsoleLine Execute(string command)
        {
            string[] args = command.Split(' ');
            return args[0] == "world"
                ? WorldCommand.SpawnItem.Execute(args, world)
                : PlayerCommand.Execute(args, new Movement(world));
        }

        [Fact]
        public void DisplaysDebtAsMissingReserveAndReadsCurrentNeeds()
        {
            Execute("player set needs sleep 55");
            var result = Execute("player GET NEEDS");
            Assert.False(result.IsError);
            Assert.Equal(
                "Sleep 55% (debt 0%), hunger 10% (debt 25%), thirst 30%, protein 85%, vitamins 65%.",
                result.Text
            );
        }

        [Fact]
        public void ControlsDecayAndSpeedIndependently()
        {
            Assert.False(Execute("player SET NEEDS DECAY OFF").IsError);
            Assert.False(world.NeedsDecay);
            Assert.False(Execute("player set walkspeed 1.25").IsError);
            Assert.Equal(1.25f, world.WalkSpeed);
            Assert.False(Execute("player set needs decay on").IsError);
            Assert.True(world.NeedsDecay);
            Assert.Equal(1.25f, world.WalkSpeed);
            Assert.False(Execute("player set walkspeed 1").IsError);
            Assert.Equal(1, world.WalkSpeed);
        }

        [Theory]
        [InlineData("lions", 0)]
        [InlineData("DRAGONS", 1)]
        [InlineData("crowns", 2)]
        [InlineData("gold", 3)]
        public void SetsOnlySelectedBalance(string currency, int index)
        {
            var expected = (int[])world.PlayerBalances.Clone();
            foreach (int amount in new[] { int.MaxValue, 15, 0 })
            {
                Assert.False(Execute($"player set money {currency} {amount}").IsError);
                expected[index] = amount;
                Assert.Equal(expected, world.PlayerBalances);
            }
        }

        [Theory]
        [InlineData("alankh", 0)]
        [InlineData("Emerald", 1)]
        [InlineData("aestrin", 2)]
        public void ReplacesRegionalPointsEvenWhenDecreasing(string region, int index)
        {
            var expected = (int[])world.Reputation.Clone();
            foreach (int level in new[] { 10, 4, 0 })
            {
                Assert.False(Execute($"player set level {region} {level}").IsError);
                expected[index] = world.RequiredReputation(level);
                Assert.Equal(expected, world.Reputation);
            }
        }

        [Fact]
        public void DistinguishesCookingFromSmoking()
        {
            Assert.False(Execute("player COOK FOOD").IsError);
            Assert.False(world.Smoked);
            Assert.False(Execute("player smoke food").IsError);
            Assert.True(world.Smoked);
        }

        [Fact]
        public void LoadedWeightAlreadyIncludesContents()
        {
            Assert.Equal(
                "Crate weight: 2 kg empty, 7.5 kg loaded.",
                Execute("player get weight").Text
            );
            Assert.Equal(
                "Held weight: 0.125 kg.",
                PlayerCommand.HeldItem.DescribeWeight(0.125f, null).Text
            );
        }

        [Fact]
        public void OnlySpawnsKnownItemIds()
        {
            Assert.True(Execute("world spawn item 999").IsError);
            Assert.Null(world.Spawned);
            Assert.False(Execute("world spawn ITEM 79").IsError);
            Assert.Equal(79, world.Spawned);
        }

        [Theory]
        [InlineData("player get needs")]
        [InlineData("player set needs decay off")]
        [InlineData("player set walkspeed 2")]
        [InlineData("player set money gold 0")]
        [InlineData("player set level emerald 10")]
        [InlineData("player get weight")]
        [InlineData("player cook food")]
        [InlineData("player smoke food")]
        [InlineData("world spawn item 79")]
        public void RejectsUnavailableWorldOrPlayer(string command)
        {
            world.IsLoaded = false;
            Assert.True(Execute(command).IsError);
            Assert.Null(world.Spawned);
            world.IsLoaded = true;
            world.PlayerAvailable = false;
            world.HoldingItem = false;
            world.PlayerBalances = null;
            world.Reputation = null;
            if (!command.StartsWith("world "))
                Assert.True(Execute(command).IsError);
            Assert.True(world.NeedsDecay);
            Assert.Equal(1, world.WalkSpeed);
            Assert.Null(world.Smoked);
        }

        [Theory]
        [InlineData("player get needs all")]
        [InlineData("player set needs decay")]
        [InlineData("player set needs decay true")]
        [InlineData("player set walkspeed 0")]
        [InlineData("player set walkspeed -1")]
        [InlineData("player set walkspeed NaN")]
        [InlineData("player set walkspeed Infinity")]
        [InlineData("player set walkspeed 1 extra")]
        [InlineData("player set money silver 123")]
        [InlineData("player set money gold -1")]
        [InlineData("player set money gold 12.5")]
        [InlineData("player set money lions 2147483648")]
        [InlineData("player set level emerald 11")]
        [InlineData("player set level alankh -1")]
        [InlineData("player set level unknown 1")]
        [InlineData("player set level emerald 2.5")]
        [InlineData("player cook")]
        [InlineData("player smoke item")]
        [InlineData("player cook food extra")]
        [InlineData("player get weight 1")]
        [InlineData("world spawn item")]
        [InlineData("world spawn boat 79")]
        [InlineData("world spawn item -1")]
        [InlineData("world spawn item 79 extra")]
        public void InvalidCommandsLeavePlayerAndItemsAlone(string command)
        {
            Assert.True(Execute(command).IsError);
            Assert.Null(world.Spawned);
            Assert.Null(world.Smoked);
            Assert.Equal(1, world.WalkSpeed);
            Assert.True(world.NeedsDecay);
            Assert.Equal(new[] { 10, 20, 30, 40 }, world.PlayerBalances);
            Assert.Equal(new[] { 10, 20, 30 }, world.Reputation);
        }
    }
}

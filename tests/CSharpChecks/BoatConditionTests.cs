// Checks condition commands, boat selection and session controls without changing a save.
using SailCLI.Boat;
using SailCLI.Util;
using SailCLI.World;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class BoatConditionTests
    {
        private readonly FakeWorld world = new();
        private readonly Movement movement;
        private FakeBoatCondition Boat => world.Condition;

        public BoatConditionTests() => movement = new Movement(world);

        private ConsoleLine Execute(string command)
        {
            var args = command.Split(' ');
            return args[0] == "world"
                ? WorldCommand.SetDamage.Execute(args, world)
                : BoatCommand.Execute(args, movement);
        }

        [Fact]
        public void ReadsAndSetsDamageWithCurrentLastAndNumberedBoats()
        {
            Assert.Equal("Test boat damage: 25%.", Execute("boat get damage").Text);
            Assert.Equal(42, world.SelectedBoat);
            world.Aboard = false;
            Assert.False(Execute("boat set damage 12.5").IsError);
            Assert.Equal(77, world.SelectedBoat);
            Assert.Equal(0.125f, Boat.Damage);
            Assert.Equal("Test boat damage: 12.5%.", Execute("boat GET DAMAGE 40").Text);
            Assert.Equal(40, world.SelectedBoat);
            Assert.False(Execute("boat set damage 42 100").IsError);
            Assert.Equal(42, world.SelectedBoat);
            Assert.Equal(1f, Boat.Damage);
            Assert.False(Execute("boat set damage 0").IsError);
            Assert.Equal(0f, Boat.Damage);
        }

        [Theory]
        [InlineData("20", 0.1f)]
        [InlineData("20%", 0.2f)]
        [InlineData("25.5", 0.1275f)]
        [InlineData("12.5%", 0.125f)]
        [InlineData("0", 0f)]
        [InlineData("100%", 1f)]
        [InlineData("200", 1f)]
        public void ConvertsWaterToCapacityFraction(string amount, float expected)
        {
            var result = Execute("boat set water 40 " + amount);
            Assert.False(result.IsError);
            Assert.Equal(40, world.SelectedBoat);
            Assert.Equal(expected, Boat.Water);
            Assert.Equal(expected == 1, result.Text.Contains("sink"));
            Assert.Equal(result.Text, Execute("boat get water 40").Text);
        }

        [Fact]
        public void SunkBoatCanBeInspectedButNotDrained()
        {
            Boat.Sunk = true;
            Boat.Water = 1;
            Assert.False(Execute("boat get water").IsError);
            Assert.True(Execute("boat set water 0").IsError);
            Assert.True(Execute("boat set water 25%").IsError);
            Assert.Equal(1f, Boat.Water);
        }

        [Fact]
        public void ReportsUnitsCapacityAndPercentage()
        {
            Assert.Equal(
                "Test boat water: 100 of 200 units (50%).",
                Execute("boat get water").Text
            );
            Boat.Capacity = 0;
            Assert.True(Execute("boat get water").IsError);
            Assert.True(Execute("boat set water 5").IsError);
            Assert.Equal(0.5f, Boat.Water);
        }

        [Fact]
        public void GrantsAndRevokesOwnershipWithoutNeedingDamageModel()
        {
            Boat.HasDamageModel = false;
            Assert.True(Execute("boat get damage").IsError);
            Assert.True(Execute("boat set water 1").IsError);
            Assert.False(Execute("boat SET OWNED 40 TRUE").IsError);
            Assert.True(Boat.Owned);
            Assert.Contains("reload", Execute("boat set owned false").Text);
            Assert.False(Boat.Owned);
            Boat.Purchasable = false;
            Assert.True(Execute("boat set owned true").IsError);
            Assert.False(Boat.Owned);
        }

        [Theory]
        [InlineData(0, 0, 10)]
        [InlineData(25, 5, 0)]
        [InlineData(25, -5, 10)]
        [InlineData(18, 3, 2)]
        [InlineData(36, 6, 0)]
        public void LimitsAccelerationWithoutBlockingReverse(
            float squared,
            float along,
            float expected
        )
        {
            Assert.Equal(
                expected,
                BoatCommand.SetDrive.Acceleration(
                    requested: 10,
                    speedSquared: squared,
                    alongDrive: along,
                    limit: 5,
                    step: 0.5f
                )
            );
        }

        [Fact]
        public void ControlsDriveAndGlobalDamageIndependentlyOfBoatSelection()
        {
            world.Aboard = false;
            world.LastBoat = null;
            Assert.True(Execute("boat get damage").IsError);
            Assert.False(Execute("boat set drive 2.5").IsError);
            Assert.Equal(2.5f, world.Drive);
            Assert.False(Execute("world set damage OFF").IsError);
            Assert.False(world.DamageEnabled);
            Assert.False(Execute("boat set damage 42 20").IsError);
            Assert.Equal(0.2f, Boat.Damage);
            Assert.False(Execute("world set damage on").IsError);
            Assert.True(world.DamageEnabled);
            Assert.False(Execute("boat set drive 0").IsError);
            Assert.Equal(0, world.Drive);
            world.OverrideAvailable = false;
            Assert.True(Execute("world set damage off").IsError);
            Assert.True(world.DamageEnabled);
        }

        [Theory]
        [InlineData("boat get")]
        [InlineData("boat set")]
        [InlineData("boat get owned")]
        [InlineData("boat get drive")]
        [InlineData("boat get water 42 1")]
        [InlineData("boat set damage")]
        [InlineData("boat set damage 101")]
        [InlineData("boat set damage -1")]
        [InlineData("boat set damage NaN")]
        [InlineData("boat set damage 999 1")]
        [InlineData("boat get damage gloriana")]
        [InlineData("boat set damage gloriana 1")]
        [InlineData("boat set owned gloriana true")]
        [InlineData("boat set damage 40 1 extra")]
        [InlineData("boat set water -1")]
        [InlineData("boat set water 201")]
        [InlineData("boat set water 101%")]
        [InlineData("boat set water 12%%")]
        [InlineData("boat set water Infinity")]
        [InlineData("boat set water bad 10")]
        [InlineData("boat set owned")]
        [InlineData("boat set owned cog")]
        [InlineData("boat set owned 42 1")]
        [InlineData("boat set drive -1")]
        [InlineData("boat set drive cog 2")]
        [InlineData("boat set drive NaN")]
        [InlineData("world set damage")]
        [InlineData("world set damage false")]
        [InlineData("world set damage off extra")]
        public void InvalidInputLeavesStateIntact(string command)
        {
            Assert.True(Execute(command).IsError);
            Assert.Equal(0.25f, Boat.Damage);
            Assert.Equal(0.5f, Boat.Water);
            Assert.False(Boat.Owned);
            Assert.Equal(0, world.Drive);
            Assert.True(world.DamageEnabled);
        }

        [Theory]
        [InlineData("boat set damage 100")]
        [InlineData("boat set water 0")]
        [InlineData("boat set owned true")]
        [InlineData("boat set drive 1")]
        [InlineData("world set damage off")]
        public void RequiresLoadedWorld(string command)
        {
            world.IsLoaded = false;
            Assert.True(Execute(command).IsError);
        }
    }
}

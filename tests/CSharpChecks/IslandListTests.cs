// Checks island table output without requiring loaded island scenery.
using System.Collections.Generic;
using SailCLI.Util;
using SailCLI.World;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class IslandListTests
    {
        [Theory]
        [InlineData(true, false, "x", "")]
        [InlineData(false, true, "", "x")]
        public void MarksShipyardsIndependentlyOfTradeOffices(
            bool westBay,
            bool reef,
            string first,
            string second
        )
        {
            var world = new FakeWorld { IsReady = false };
            var output = new List<ConsoleLine>();
            var shipyards = new Dictionary<int, bool> { [1] = westBay, [3] = reef };
            IslandList.Append(world: world, shipyards: shipyards, output: output);

            Assert.Equal(3, output.Count);
            Assert.True(output[0].IsHeader);
            Assert.Equal("Shipyard", output[0].FourthColumn);
            Assert.Equal(first, output[1].FourthColumn);
            Assert.Equal(second, output[2].FourthColumn);
            Assert.Equal("Trade office", output[0].ThirdColumn);
            Assert.Equal(
                ("1", "West Bay", "x"),
                (output[1].Text, output[1].Name, output[1].ThirdColumn)
            );
            Assert.Equal(
                ("3", "Reef", ""),
                (output[2].Text, output[2].Name, output[2].ThirdColumn)
            );
            Assert.Empty(world.Attempts);
        }

        [Fact]
        public void UnseenIslandsAreUnknownWithoutLoadingScenery()
        {
            var world = new FakeWorld();
            var output = new List<ConsoleLine>();
            IslandList.Append(world: world, shipyards: new Dictionary<int, bool>(), output: output);
            Assert.Equal("?", output[1].FourthColumn);
            Assert.Equal("?", output[2].FourthColumn);
            Assert.Null(world.DestinationIsland);
        }

        [Fact]
        public void EmptyRegistryPrintsOnlyTheExistingMessage()
        {
            var world = new FakeWorld();
            System.Array.Clear(world.Names);
            var output = new List<ConsoleLine>();
            IslandList.Append(world: world, shipyards: new Dictionary<int, bool>(), output: output);
            Assert.Equal("No islands found.", Assert.Single(output).Text);
        }
    }
}

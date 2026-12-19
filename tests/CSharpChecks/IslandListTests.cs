// Checks island and port IDs without loading scenery.
using System.Collections.Generic;
using SailCLI.Util;
using SailCLI.World;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class IslandListTests
    {
        [Fact]
        public void ListsAllPortIdsInOneColumnAndKeepsIslandsWithoutPorts()
        {
            var world = new FakeWorld { IsReady = false };
            var output = new List<ConsoleLine>();
            WorldCommand.Execute(new[] { "world", "list", "islands" }, output, world);

            Assert.Equal(3, output.Count);
            Assert.True(output[0].IsHeader);
            Assert.Equal(
                ("Index", "Name", "Port ID"),
                (output[0].Text, output[0].Name, output[0].ThirdColumn)
            );
            Assert.Equal(
                ("1", "West Bay", "3, 8"),
                (output[1].Text, output[1].Name, output[1].ThirdColumn)
            );
            Assert.Equal(
                ("3", "Reef", ""),
                (output[2].Text, output[2].Name, output[2].ThirdColumn)
            );
            Assert.All(output, row => Assert.Null(row.FourthColumn));
            Assert.Null(world.DestinationPort);
            Assert.Empty(world.Attempts);
        }

        [Fact]
        public void EmptyRegistryPrintsOnlyTheExistingMessage()
        {
            var world = new FakeWorld();
            System.Array.Clear(world.Names);
            var output = new List<ConsoleLine>();
            IslandList.Append(world, output);
            Assert.Equal("No islands found.", Assert.Single(output).Text);
        }
    }
}

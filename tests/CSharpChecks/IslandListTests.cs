// Checks island table output without requiring loaded island scenery.
using System.Collections.Generic;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class IslandListTests
    {
        [Fact]
        public void MarksOnlyIslandsWithOfficesEvenWhenTheClerkIsUnloaded()
        {
            var world = new FakeWorld { IsReady = false };
            var output = new List<ConsoleLine>();
            IslandList.Append(world: world, output: output);

            Assert.Equal(3, output.Count);
            Assert.True(output[0].IsHeader);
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
        public void EmptyRegistryPrintsOnlyTheExistingMessage()
        {
            var world = new FakeWorld();
            System.Array.Clear(world.Names);
            var output = new List<ConsoleLine>();
            IslandList.Append(world: world, output: output);
            Assert.Equal("No islands found.", Assert.Single(output).Text);
        }
    }
}

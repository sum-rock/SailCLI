// Drives commands through the console without touching a game installation.
using System;
using System.IO;
using System.Linq;
using SailCLI.Util;
using SailConsole;
using Xunit;

namespace SailCLI.Tests
{
    [Collection("Shell registry")]
    public class WorldConsoleTests : IDisposable
    {
        private readonly FakeWorld world = new FakeWorld();
        private readonly ConsoleSession session;

        private readonly ShellRegistration registration;

        public void Dispose() => registration.Dispose();

        public WorldConsoleTests()
        {
            registration = new SailCliShell(world, "Test", error => throw error).Register("test");
            session = ShellRegistry.Active;
        }

        private ConsoleLine Run(string command)
        {
            session.Read(command + "\n");
            return session.Output.Last();
        }

        [Fact]
        public void ClearDropsAllPagesAndResetsScroll()
        {
            session.SetVisibleLines(4);
            Assert.Single(session.Output);
            Run("help");
            session.Scroll(20);
            Assert.NotEmpty(session.ScrollPosition);
            session.Read(" CLEAR \n");
            Assert.Empty(session.Output);
            Assert.Empty(session.ScrollPosition);
            Assert.Equal("Local 01:30   Global 23:45", Run("world get time").Text);
            Assert.Equal("Aestrin", Run("world get region").Text);
            Assert.Equal(4, session.Output.Count);
        }

        [Fact]
        public void DayUnitsAndSimulationSpeedAreIndependent()
        {
            Run("world set timescale raw 0.05");
            Assert.Equal(0.05f, world.DayRate);
            Run("world set timescale ratio 36");
            Assert.Equal(0.01f, world.DayRate);
            Run("world set timescale percent 150");
            Assert.Equal(0.015f, world.DayRate);
            Run("world set gamespeed 0.5");
            Run("world set timescale auto");
            Assert.Null(world.DayRate);
            Assert.Equal(0.5f, world.GameSpeed);
        }

        [Theory]
        [InlineData("calm", 0)]
        [InlineData("Breeze", 10)]
        [InlineData("gale", 35)]
        [InlineData("storm", 50)]
        [InlineData("12.5", 12.5f)]
        public void WindAcceptsPresetsAndKnots(string input, float expected)
        {
            Run("world set wind speed " + input);
            Assert.Equal(expected, world.WindSpeed);
        }

        [Theory]
        [InlineData("set timescale raw NaN")]
        [InlineData("set timescale percent 0")]
        [InlineData("set gamespeed -1")]
        [InlineData("set wind speed -1")]
        [InlineData("get price wine")]
        [InlineData("get price red wine")]
        [InlineData("get price 999")]
        [InlineData("get prices West")]
        [InlineData("get prices West Bay")]
        [InlineData("get prices 999")]
        [InlineData("get prices -1")]
        [InlineData("get prices 8 9")]
        [InlineData("find item")]
        [InlineData("respawn shops extra")]
        [InlineData("export ../items")]
        [InlineData("export items extra")]
        [InlineData("export ports 8")]
        [InlineData("export sails extra")]
        [InlineData("export parts gloriana")]
        [InlineData("export parts BOAT dhow small (10)")]
        [InlineData("export parts 10 20")]
        [InlineData("export parts -1")]
        public void InvalidCommandsDoNotChangeWorld(string command)
        {
            Assert.True(Run("world " + command).IsError);
            Assert.Null(world.Exported);
            Assert.False(world.Restocked);
            Assert.Null(world.DayRate);
            Assert.Null(world.GameSpeed);
            Assert.Null(world.WindSpeed);
        }

        [Fact]
        public void ListingsAndSearchUseBothNamesAndKeepIds()
        {
            Run("world list items");
            Assert.Equal("3", session.Output[2].Text);
            Assert.Equal("40", Run("world find item bottle_RED").Text);
            Assert.Equal("3", Run("world find item white wine").Text);
        }

        [Fact]
        public void PriceTablesPreserveMarketIdsAndUnavailablePurchases()
        {
            Assert.Equal("31", Run("world list goods").Text);
            Assert.Equal("8", Run("world list ports").Text);
            var row = Run("world get price 31");
            Assert.Equal(
                ("8", "West Bay", "-", "98"),
                (row.Text, row.Name, row.ThirdColumn, row.FourthColumn)
            );
            row = Run("world get prices 8");
            Assert.Equal(
                ("31", "Red Wine", "103", "98"),
                (row.Text, row.Name, row.ThirdColumn, row.FourthColumn)
            );
        }

        [Theory]
        [InlineData(0.008f)]
        [InlineData(0.016f)]
        public void RestockDistanceTracksNavigationMiles(float dayRate)
        {
            double radius = 28 * 0.514444 / dayRate;
            Assert.True(Coordinates.Miles(radius - 1, dayRate) < 28);
            Assert.True(Coordinates.Miles(radius + 1, dayRate) > 28);
        }

        [Fact]
        public void RestockRequiresLoadedWorld()
        {
            world.IsLoaded = false;
            Assert.True(Run("world respawn shops").IsError);
            Assert.False(world.Restocked);
            world.IsLoaded = true;
            Run("world respawn shops");
            Assert.True(world.Restocked);
        }

        [Theory]
        [InlineData("boats")]
        [InlineData("islands")]
        [InlineData("items")]
        [InlineData("goods")]
        [InlineData("ports")]
        [InlineData("objects")]
        [InlineData("sails")]
        [InlineData("regions")]
        public void EveryListHasAnExport(string kind)
        {
            Assert.False(Run("world list " + kind).IsError);
            Assert.False(Run("world export " + kind).IsError);
            Assert.Equal(kind, world.Exported.Value.Kind);
            Assert.Null(world.Exported.Value.Boat);
        }

        [Theory]
        [InlineData("ports", false)]
        [InlineData("regions", false)]
        [InlineData("goods", true)]
        [InlineData("sails", true)]
        public void CatalogExportsKeepListIdsAndColumns(string kind, bool prefab)
        {
            var entries = new[] { (84, "Zulu", "Z_prefab"), (3, "Alpha", "A_prefab") };
            var rows = CsvFile.CatalogRows(kind, entries).ToArray();
            Assert.Equal(
                prefab ? new object[] { "id", "name", "prefab" } : new object[] { "id", "name" },
                rows[0]
            );
            Assert.Equal(
                prefab ? new object[] { 3, "Alpha", "A_prefab" } : new object[] { 3, "Alpha" },
                rows[1]
            );
            Assert.Equal(84, rows[2][0]);
            Assert.Single(CsvFile.CatalogRows(kind, Array.Empty<(int, string, string)>()));
        }

        [Fact]
        public void ExtraExportsKeepOptionalBoatId()
        {
            Assert.False(Run("world export food").IsError);
            Assert.Equal("food", world.Exported.Value.Kind);
            Assert.False(Run("world export parts").IsError);
            Assert.Equal("parts", world.Exported.Value.Kind);
            Assert.Null(world.Exported.Value.Boat);
            Run("world export parts 80");
            Assert.Equal(80, world.Exported.Value.Boat);
        }

        [Fact]
        public void CsvEscapesTextAndKeepsEarlierExports()
        {
            var directory = Directory.CreateTempSubdirectory();
            try
            {
                var rows = new[] { new object[] { 1, 1.25f, "a,\"b\"\nc", null } };
                string first = CsvFile.Write(directory.FullName, "food", rows);
                string second = CsvFile.Write(directory.FullName, "food", rows);
                Assert.NotEqual(first, second);
                Assert.Equal(
                    "1,1.25,\"a,\"\"b\"\"\nc\"," + Environment.NewLine,
                    File.ReadAllText(first)
                );
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }
    }
}

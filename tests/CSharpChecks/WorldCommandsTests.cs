// Checks world clock, weather and wind commands without loading Sailwind.
using SailCLI.Util;
using SailCLI.World;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class WorldCommandsTests
    {
        private readonly FakeWorld world = new();

        private ConsoleLine Wind(string command) =>
            WorldCommand.SetWindDirection.Execute(command.Split(' '), world);

        [Theory]
        [InlineData(0, 0, -5)]
        [InlineData(90, -5, 0)]
        [InlineData(180, 0, 5)]
        [InlineData(270, 5, 0)]
        [InlineData(359, 0.087262, -4.999238)]
        public void WindComesFromCompassBearing(int bearing, double east, double north)
        {
            var wind = WorldCommand.SetWindDirection.WorldWind(bearing, 3, 4, 0, 0);
            Assert.True(wind.HasValue);
            Assert.Equal(east, wind.Value.East, precision: 5);
            Assert.Equal(north, wind.Value.North, precision: 5);
        }

        [Fact]
        public void PreservesApparentSpeedOnMovingBoat()
        {
            var wind = WorldCommand.SetWindDirection.WorldWind(
                bearing: 90,
                windEast: 5,
                windNorth: 3,
                boatEast: 2,
                boatNorth: -1
            );
            Assert.True(wind.HasValue);
            Assert.Equal((-3f, -1f), wind.Value);
            Assert.Null(WorldCommand.SetWindDirection.WorldWind(90, 2, -1, 2, -1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(359)]
        public void AcceptsWindBearing(int bearing)
        {
            Assert.False(Wind($"world set wind Direction {bearing}").IsError);
            Assert.Equal(bearing, world.WindBearing);
        }

        [Theory]
        [InlineData("world set wind")]
        [InlineData("world set wind direction")]
        [InlineData("world set wind speed 10")]
        [InlineData("world set wind direction -1")]
        [InlineData("world set wind direction 360")]
        [InlineData("world set wind direction 45.5")]
        [InlineData("world set wind direction N")]
        [InlineData("world set wind direction 10 extra")]
        public void RejectsInvalidWindCommands(string command)
        {
            Assert.True(Wind(command).IsError);
            Assert.Null(world.WindBearing);
        }

        [Fact]
        public void RequiresLoadedWorldToSetWind()
        {
            world.IsLoaded = false;
            Assert.True(Wind("world set wind direction 90").IsError);
            Assert.Null(world.WindBearing);
        }

        private ConsoleLine Weather(string command) =>
            WorldCommand.SetWeather.Execute(command.Split(' '), world);

        [Theory]
        [InlineData("clear")]
        [InlineData("Cloudy")]
        [InlineData("RAIN")]
        [InlineData("storm")]
        public void SelectsWeatherAndRestoresAutomaticMode(string preset)
        {
            Assert.False(Weather("world set weather " + preset).IsError);
            Assert.Equal(preset, world.Weather.ToString(), ignoreCase: true);
            Assert.False(Weather("world set weather auto").IsError);
            Assert.Equal(WeatherMode.Auto, world.Weather);
        }

        [Theory]
        [InlineData("world set weather")]
        [InlineData("world set weather fog")]
        [InlineData("world set weather 1")]
        [InlineData("world set weather 99")]
        [InlineData("world set weather rain,storm")]
        [InlineData("world set weather clear extra")]
        public void RejectsInvalidWeatherWithoutChangingPreset(string command)
        {
            Weather("world set weather cloudy");
            var result = Weather(command);
            Assert.True(result.IsError);
            Assert.Equal("Usage: " + WorldCommand.SetWeather.Syntax, result.Text);
            Assert.Equal(WeatherMode.Cloudy, world.Weather);
        }

        [Fact]
        public void RequiresLoadedWorldAndAvailableWeather()
        {
            world.IsLoaded = false;
            Assert.True(Weather("world set weather rain").IsError);
            world.IsLoaded = true;
            world.WeatherAvailable = false;
            Assert.True(Weather("world set weather rain").IsError);
            Assert.Equal(WeatherMode.Auto, world.Weather);
        }

        private ConsoleLine Execute(string command) =>
            WorldCommand.SetTime.Execute(command.Split(' '), world);

        [Theory]
        [InlineData("world set time 0", 0)]
        [InlineData("world set TiMe 07", 7)]
        [InlineData("world set time 23", 23)]
        public void SetsGlobalHour(string command, int hour)
        {
            var result = Execute(command);
            Assert.False(result.IsError);
            Assert.Equal($"Set global time to {hour:00}:00.", result.Text);
            Assert.Equal(hour, world.GlobalHour);
        }

        [Theory]
        [InlineData("world set")]
        [InlineData("world set time")]
        [InlineData("world set day 5")]
        [InlineData("world set time -1")]
        [InlineData("world set time 24")]
        [InlineData("world set time 12.5")]
        [InlineData("world set time 12:00")]
        [InlineData("world set time 2147483648")]
        [InlineData("world set time 12 extra")]
        public void RejectsInvalidHours(string command)
        {
            var result = Execute(command);
            Assert.True(result.IsError);
            Assert.Equal("Usage: world set time <0-23>", result.Text);
            Assert.Null(world.GlobalHour);
        }

        [Fact]
        public void RequiresLoadedWorldAndAvailableClock()
        {
            world.IsLoaded = false;
            Assert.True(Execute("world set time 12").IsError);
            Assert.Null(world.GlobalHour);
            world.IsLoaded = true;
            world.ClockAvailable = false;
            Assert.True(Execute("world set time 12").IsError);
            Assert.Null(world.GlobalHour);
        }
    }
}

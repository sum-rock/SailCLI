// Checks world clock and weather commands without loading Sailwind.
using SailCLI.Util;
using SailCLI.World;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class WorldCommandsTests
    {
        private readonly FakeWorld world = new();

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

// Verifies long jumps recenter both axes while local moves leave the origin alone.
using SailCLI.Player;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class OriginShiftTests
    {
        [Theory]
        [InlineData(40400f, -12600f, -40, 13)]
        [InlineData(-1001f, 750f, 1, 0)]
        [InlineData(0f, 6500f, 0, -7)]
        [InlineData(-351000f, 296000f, 351, -296)]
        public void OneShiftBringsThePlayerInsideTheThreshold(
            float x,
            float z,
            int expectedX,
            int expectedZ
        )
        {
            const float distance = 1000f;
            Assert.True(OriginShift.TryPlan(x, z, distance, out int dx, out int dz));
            Assert.Equal((expectedX, expectedZ), (dx, dz));
            Assert.InRange(x + dx * distance, -distance, distance);
            Assert.InRange(z + dz * distance, -distance, distance);
        }

        [Theory]
        [InlineData(1000f, -1000f, 1000f)]
        [InlineData(-10f, 30f, 1000f)]
        [InlineData(5000f, 0f, 0f)]
        [InlineData(5000f, 0f, -1f)]
        [InlineData(float.NaN, 5000f, 1000f)]
        [InlineData(5000f, float.PositiveInfinity, 1000f)]
        [InlineData(5000f, 0f, float.NaN)]
        [InlineData(float.MaxValue, 0f, 1f)]
        public void SkipsLocalOrInvalidCoordinates(float x, float z, float distance)
        {
            Assert.False(OriginShift.TryPlan(x, z, distance, out int dx, out int dz));
            Assert.Equal((0, 0), (dx, dz));
        }
    }
}

// Exercises the numeric checks used before moving a rigidbody.
using SailCLI.Boat;
using Xunit;

namespace SailCLI.Tests
{
    public sealed class BoatSafetyTests
    {
        [Theory]
        [InlineData(true, false, true, false, true)]
        [InlineData(true, true, true, false, false)]
        [InlineData(true, false, false, true, false)]
        [InlineData(false, false, false, false, false)]
        [InlineData(false, false, false, true, true)]
        [InlineData(false, true, false, true, true)]
        public void OnlyDistantUnoccupiedHullsCanMoveWhileKinematic(
            bool kinematic,
            bool aboard,
            bool distant,
            bool itemsReady,
            bool expected
        )
        {
            Assert.Equal(
                expected,
                BoatSafety.CanTransferHull(kinematic, aboard, distant, itemsReady)
            );
        }

        [Theory]
        [InlineData(0f, 0f, true)]
        [InlineData(8f, 3f, true)]
        [InlineData(8.01f, 0f, false)]
        [InlineData(0f, 3.01f, false)]
        [InlineData(float.NaN, 0f, false)]
        [InlineData(0f, float.PositiveInfinity, false)]
        public void RejectsInvalidMotionAndRespectsConfiguredLimits(
            float speed,
            float spin,
            bool expected
        )
        {
            Assert.Equal(
                expected,
                BoatSafety.ValidMotion(speed, spin, maxSpeed: 8f, maxAngularSpeed: 3f)
            );
        }

        [Theory]
        [InlineData(1f, true)]
        [InlineData(0f, false)]
        [InlineData(2f, false)]
        [InlineData(float.NaN, false)]
        [InlineData(float.PositiveInfinity, false)]
        public void RejectsInvalidRotation(float squaredNorm, bool expected)
        {
            Assert.Equal(expected, BoatSafety.ValidRotation(squaredNorm));
        }
    }
}

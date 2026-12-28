// Tracks temporary overrides across frames and releases them on a scene change.
using UnityEngine;

namespace SailCLI.Util
{
    internal static class WorldRates
    {
        private static Sun clock;
        private static float originalRate;
        private static float? simulationSpeed;
        private static float windUntil;
        private static float metersPerSecond;
        private static Vector3 direction = Vector3.forward;
        public static float? Baseline =>
            !Sun.sun ? (float?)null
            : clock == Sun.sun ? originalRate
            : Sun.sun.initialTimescale;

        public static bool SetDayRate(float? rate)
        {
            if (!Sun.sun)
                return false;
            originalRate = Baseline.Value;
            clock = rate.HasValue ? Sun.sun : null;
            Sun.sun.initialTimescale = rate ?? originalRate;
            return true;
        }

        public static bool SetGameSpeed(float speed)
        {
            if (Time.timeScale == 0 || GameState.sleeping)
                return false;
            Time.timeScale = speed;
            simulationSpeed = speed;
            return true;
        }

        public static bool SetWindSpeed(float knots)
        {
            if (!Wind.instance || !Wind.instance.isActiveAndEnabled)
                return false;
            metersPerSecond = knots / 1.944f;
            windUntil = Time.realtimeSinceStartup + 90;
            UpdateWind();
            return true;
        }

        public static void UpdateWind()
        {
            if (Time.realtimeSinceStartup >= windUntil || !Wind.instance)
                return;
            var current = Wind.currentWind;
            current.y = 0;
            if (current.sqrMagnitude > 0.000001f)
                direction = current.normalized;
            Wind.currentWind = direction * metersPerSecond;
        }

        public static void Reset()
        {
            if (clock)
                clock.initialTimescale = originalRate;
            clock = null;
            if (simulationSpeed == Time.timeScale)
                Time.timeScale = 1;
            simulationSpeed = null;
            windUntil = 0;
            direction = Vector3.forward;
        }
    }
}

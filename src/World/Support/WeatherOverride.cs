// Gives every storm distance the same preset while Sailwind keeps tracking storms.
using UnityEngine;

namespace SailCLI.World
{
    internal static class WeatherOverride
    {
        private static Weather owner;
        private static Region original;
        private static Region forced;

        public static bool TrySet(WeatherMode mode)
        {
            if (mode == WeatherMode.Auto)
            {
                Reset();
                return true;
            }

            var weather = Weather.instance;
            var storms = WeatherStorms.instance;
            if (
                !weather
                || !weather.isActiveAndEnabled
                || !weather.currentRegion
                || !storms
                || !storms.isActiveAndEnabled
                || !VolufogManager.instance
            )
                return false;

            var region = weather.currentRegion == forced ? original : weather.currentRegion;
            if (!region)
                return false;
            WeatherSet preset;
            VolufogSet mist;
            switch (mode)
            {
                case WeatherMode.Clear:
                    preset = region.clearWeather;
                    mist = region.clearVolufog;
                    break;
                case WeatherMode.Cloudy:
                    preset = region.cloudyWeather;
                    mist = region.cloudyVolufog;
                    break;
                case WeatherMode.Rain:
                    preset = region.rainWeather;
                    mist = region.rainVolufog;
                    break;
                case WeatherMode.Storm:
                    preset = region.stormWeather;
                    mist = region.stormVolufog;
                    break;
                default:
                    return false;
            }
            if (!preset || !mist)
                return false;

            if (!forced || owner != weather || weather.currentRegion != forced)
            {
                Reset();
                // RegionBlender writes to the original presets, so leave them intact.
                var holder = new GameObject("SailCLI weather");
                holder.SetActive(false);
                holder.transform.SetParent(weather.transform, worldPositionStays: false);
                forced = holder.AddComponent<Region>();
                owner = weather;
                original = region;
            }
            forced.portRegion = region.portRegion;
            forced.windChaos = region.windChaos;
            forced.windDirChaos = region.windDirChaos;
            forced.stormCount = region.stormCount;
            forced.stormRange = region.stormRange;
            forced.clearWeather =
                forced.cloudyWeather =
                forced.rainWeather =
                forced.stormWeather =
                    preset;
            forced.clearVolufog =
                forced.cloudyVolufog =
                forced.rainVolufog =
                forced.stormVolufog =
                    mist;
            weather.currentRegion = forced;
            return true;
        }

        public static void Reset()
        {
            if (owner && owner.currentRegion == forced)
                owner.currentRegion = original;
            if (forced)
                Object.Destroy(forced.gameObject);
            owner = null;
            original = null;
            forced = null;
        }
    }
}

// Parses globe positions and converts horizontal offsets to navigation readings.
using System;

namespace SailCLI.Util
{
    internal readonly struct Coordinates
    {
        // Sailwind WorldBorder.Update starts recovery outside this rectangle.
        public const string Range = "Latitude must be 26 to 46 and longitude -12 to 32.";
        public const float UnitsPerDegree = 9000f;
        public readonly float Latitude;
        public readonly float Longitude;

        public Coordinates(float latitude, float longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        public override string ToString() =>
            FormattableString.Invariant($"{Latitude:0.00000} {Longitude:0.00000}");

        public bool InWorld =>
            Latitude >= 26 && Latitude <= 46 && Longitude >= -12 && Longitude <= 32;

        public Coordinates OffsetBy(float east, float north) =>
            new Coordinates(
                latitude: Latitude + north / UnitsPerDegree,
                longitude: Longitude + east / UnitsPerDegree
            );

        public static bool TryParse(string lat, string lon, out Coordinates result)
        {
            result = default;
            if (
                !Movement.TryNumber(lat, out float latitude)
                || !Movement.TryNumber(lon, out float longitude)
            )
                return false;
            var coords = new Coordinates(latitude, longitude);
            if (!coords.InWorld)
                return false;
            result = coords;
            return true;
        }

        public (float East, float North) OffsetFrom(Coordinates origin) =>
            (
                (Longitude - origin.Longitude) * UnitsPerDegree,
                (Latitude - origin.Latitude) * UnitsPerDegree
            );

        public static double Miles(double distance, float timeScale) =>
            distance * timeScale / 0.514444;

        public static ConsoleLine Reading(bool heading, float east, float north, float timeScale)
        {
            if (heading)
            {
                if (east == 0 && north == 0)
                    return ConsoleLine.Error("Already at the target. Heading is undefined.");
                double degrees = Math.Round(Math.Atan2(east, north) * 180 / Math.PI, 2);
                return FormattableString.Invariant($"Heading: {(degrees + 360) % 360:0.##}°.");
            }
            double distance = Math.Sqrt((double)east * east + (double)north * north);
            double arc = distance / UnitsPerDegree;
            if (timeScale <= 0)
                return FormattableString.Invariant(
                    $"Distance: {distance:0.##} m ({arc:0.#####}°)."
                );
            double miles = Miles(distance, timeScale);
            return FormattableString.Invariant($"Distance: {miles:0.###} miles ({arc:0.#####}°).");
        }
    }
}

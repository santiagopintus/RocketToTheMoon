using System;
using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // Everything needed to fly a flight again: the parts where they sat, the wind seed and time, and the claimed score.
    [Serializable]
    public class FlightRecord
    {
        public List<PlacedPart> parts = new List<PlacedPart>();
        public int seed;
        public float windTime;
        public float altitude;
    }

    // Flies a saved flight again with no scene to check its score. Plain C#, so the server can use it.
    public static class FlightValidator
    {
        public const int MaxParts = 12;

        // How far the re-flown score may be from the claimed one, as a share of it (0.02 = 2%).
        public const float Tolerance = 0.02f;

        // Flies the record again and returns its highest altitude, or -1 if the rocket is not allowed.
        public static float Refly(FlightRecord record, PartData[] catalog)
        {
            if (record.parts.Count == 0 || record.parts.Count > MaxParts)
                return -1f;
            List<FlightPart> parts = FlightPart.Build(record.parts, catalog);
            if (parts == null)
                return -1f;

            var sim = new RocketSim(parts, record.seed) { windStart = record.windTime };
            sim.RunToFlightOver();
            return sim.MaxAltitude;
        }

        // Returns true if flying the record again gives the score it claims.
        public static bool Check(FlightRecord record, PartData[] catalog)
        {
            float altitude = Refly(record, catalog);
            return altitude >= 0f
                && Mathf.Abs(altitude - record.altitude) <= record.altitude * Tolerance;
        }
    }
}

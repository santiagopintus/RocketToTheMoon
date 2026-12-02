using System;
using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // One rocket part as the flight sim sees it. Plain C#, so the server can use it.
    public class FlightPart
    {
        // Fixed drag added at the flat top of a rocket without a nose.
        public const float NoNoseDrag = 0.004f;

        public Vector2 position; // centre of the part from the rocket root, in metres (x sideways, y up)
        public float length; // height of the part in metres, for how hard it is to spin
        public float mass; // kg, without fuel
        public float dragArea; // m^2, slows the rocket down
        public float sideArea; // m^2, pushes the part sideways when the rocket flies at an angle
        public float fuel; // kg of fuel left (tanks only)
        public float thrust; // N (thrusters only)
        public float fuelPerSecond; // kg/s (thrusters only)

        // Turns placed parts into flight parts. Mass, drag, thrust and fuel come from the catalog by part id.
        // A rocket without a nose gets extra drag at its flat top. Returns null if a part id is not in the catalog.
        public static List<FlightPart> Build(List<PlacedPart> placed, PartData[] catalog)
        {
            var parts = new List<FlightPart>();
            bool hasNose = false;
            float top = 0f;

            foreach (PlacedPart p in placed)
            {
                PartData data = Array.Find(catalog, d => d.id == p.partId);
                if (data == null)
                    return null;
                if (data.Type == PartType.Nose)
                    hasNose = true;
                top = Mathf.Max(top, p.y + p.length / 2f);

                var part = new FlightPart
                {
                    position = new Vector2(p.x, p.y),
                    length = p.length,
                    mass = data.mass,
                    dragArea = data.dragArea,
                    sideArea = data.sideArea
                };
                if (data is ThrusterData thruster)
                {
                    part.thrust = thruster.thrust;
                    part.fuelPerSecond = thruster.fuelPerSecond;
                }
                if (data is FuelTankData tank)
                    part.fuel = tank.fuelCapacity;
                parts.Add(part);
            }

            if (!hasNose && parts.Count > 0)
                parts.Add(new FlightPart { position = new Vector2(0f, top), dragArea = NoNoseDrag });
            return parts;
        }
    }

    // A part as the client saves it for a flight: which part, and where it sat on the rocket (trusted from the client).
    [Serializable]
    public class PlacedPart
    {
        public string partId;
        public float x;
        public float y;
        public float length;
    }
}

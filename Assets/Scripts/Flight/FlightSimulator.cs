using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // Turns the built rocket into a RocketSim at launch, runs it, and moves and turns the rocket on screen.
    // The flight ends (credits and result popup) when RocketSim says it is over, then the rocket keeps falling to the ground.
    // If it hits the ground fast it explodes and hides.
    public class FlightSimulator : MonoBehaviour
    {
        [SerializeField]
        float visualScale = 1f;

        [SerializeField]
        float crashSpeed = 8f;

        Vector3 startPosition;
        Quaternion startRotation;
        RocketSim sim;
        bool crashed;
        Wind wind;
        float windTime;
        FlightRecord record;
        PartData[] catalog;
        readonly List<Renderer> hidden = new List<Renderer>();

        public float Gravity => RocketSim.Gravity;

        // True while the thrusters are firing. A finished sim stops updating, so its last value does not count.
        public bool Burning => sim != null && sim.Burning && !sim.Finished;

        // True from launch until the rocket goes back to the pad.
        public bool HasFlight => sim != null;

        // The wind seed, and how long that wind had blown at the last launch. Both are needed to fly it again.
        public int Seed { get; private set; }
        public float LaunchWindTime { get; private set; }

        // The wind right now, from -1 to 1 (positive blows to the right).
        public float CurrentWind => wind.At(windTime);

        // Remembers where the rocket sits on the pad, starts the wind and finds the parts catalog for checking flights.
        void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
            NewWind();
            catalog = FindFirstObjectByType<UI.ShopPanel>(FindObjectsInactive.Include).Parts;
        }

        // Picks a new random wind.
        void NewWind()
        {
            Seed = Random.Range(0, int.MaxValue);
            wind = new Wind(new System.Random(Seed));
            windTime = 0f;
        }

        // True if the rocket is falling fast enough to explode and, keeping this speed, reaches the ground within these seconds.
        public bool WillCrashIn(float seconds)
        {
            if (sim == null || sim.Landed || !sim.LeftGround || sim.Velocity.y >= 0f)
                return false;
            if (sim.Velocity.magnitude < crashSpeed)
                return false;
            return (sim.Altitude + sim.groundDepth) / -sim.Velocity.y <= seconds;
        }

        // Reads the rocket parts and starts the flight in the wind blowing now. Called by the Launch button.
        // It also works while the rocket is falling, so it doubles as a reset.
        public void Launch()
        {
            if (GameState.IsFlying)
                return;

            ResetToPad();
            LaunchWindTime = windTime;
            record = new FlightRecord
            {
                parts = ReadParts(),
                seed = Seed,
                windTime = LaunchWindTime
            };
            sim = new RocketSim(FlightPart.Build(record.parts, catalog), Seed)
            {
                windStart = LaunchWindTime
            };
            GameState.StartFlight();
        }

        // Runs the flight until it counts as over and ends it, so the result shows right away. Called by the Skip button.
        // The rocket then falls to the ground like after a watched flight.
        public void Skip()
        {
            if (sim == null || !GameState.IsFlying)
                return;

            sim.RunToFlightOver();
            EndFlightIfOver();
        }

        // Ends the flight once the sim says it is over. The score is the sim's exact highest altitude.
        void EndFlightIfOver()
        {
            if (!sim.FlightOver)
                return;
            record.altitude = sim.MaxAltitude;
            if (CheckFlight())
                StartCoroutine(CloudScores.Submit(record, WarnIfNotSubmitted));
            GameState.EndFlight(sim.MaxAltitude);
            GameState.Land();
        }

        // Flies the flight again with the validator. Returns false and warns in the Console if the score does not match.
        bool CheckFlight()
        {
            if (FlightValidator.Check(record, catalog))
                return true;
            float again = FlightValidator.Refly(record, catalog);
            Debug.LogWarning($"Flight check failed: scored {record.altitude} m, re-flown {again} m");
            return false;
        }

        // Warns in the Console if the score could not be sent to the leaderboard.
        void WarnIfNotSubmitted(string problem)
        {
            if (problem != null)
                Debug.LogWarning("Score not submitted: " + problem);
        }

        // Adds up mass, thrust, fuel use and fuel from every part under this object.
        public RocketStats ReadStats()
        {
            var stats = new RocketStats();
            foreach (RocketPart part in GetComponentsInChildren<RocketPart>())
                if (part.data != null)
                    stats.Add(part.data);
            return stats;
        }

        // Reads where every placed part sits on the rocket, from its mesh. These positions are what a flight record saves.
        List<PlacedPart> ReadParts()
        {
            var parts = new List<PlacedPart>();
            foreach (RocketPart part in GetComponentsInChildren<RocketPart>())
            {
                if (part.data == null)
                    continue;
                Bounds bounds = part.OwnBounds();
                Vector3 centre = transform.InverseTransformPoint(bounds.center);
                parts.Add(
                    new PlacedPart
                    {
                        partId = part.data.id,
                        x = centre.x,
                        y = centre.y,
                        length = bounds.size.y
                    }
                );
            }
            return parts;
        }

        // Moves the flight forward in fixed steps, so the same rocket and wind always give the same result.
        void FixedUpdate()
        {
            windTime += Time.fixedDeltaTime;
            if (sim == null)
                return;

            int steps = Mathf.Max(1, Mathf.RoundToInt(Time.fixedDeltaTime / RocketSim.Dt));
            for (int i = 0; i < steps; i++)
                sim.Step();

            ShowRocket();
            GameState.SetAltitude(Mathf.Max(0f, sim.Altitude));
            GameState.SetSpeed(sim.Velocity.magnitude);
            if (sim.Landed && !crashed)
                Crash();
            if (!GameState.IsFlying)
                return;

            GameState.SetFuel(sim.FuelLeft);
            EndFlightIfOver();
        }

        // If the rocket hit the ground fast, hides it and tells everyone where it exploded.
        void Crash()
        {
            crashed = true;
            if (sim.Velocity.magnitude < crashSpeed)
                return;

            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled)
                    continue;
                r.enabled = false;
                hidden.Add(r);
            }
            GameState.Crash(transform.TransformPoint(sim.CentreLocal));
        }

        // Shows the meshes the crash hid again.
        void ShowHidden()
        {
            foreach (Renderer r in hidden)
                if (r != null)
                    r.enabled = true;
            hidden.Clear();
        }

        // Puts the rocket where the sim says, turned by its angle. Real metres are scaled down so the scene stays small,
        // but the rocket turns around its real centre of mass.
        void ShowRocket()
        {
            Vector2 moved = (sim.Centre - sim.StartCentre) * visualScale;
            Vector2 root = sim.StartCentre + moved - RocketSim.Rotate(sim.CentreLocal, sim.Angle);
            transform.position = startPosition + startRotation * new Vector3(root.x, root.y, 0f);
            transform.rotation =
                startRotation * Quaternion.AngleAxis(sim.Angle * Mathf.Rad2Deg, Vector3.forward);
        }

        // Stops the flight and puts the rocket back on the pad with full fuel, ready for the next launch.
        // Called by the result popup's Continue button.
        public void ResetToPad()
        {
            // After a flight the pad gets a new wind.
            if (sim != null)
                NewWind();
            sim = null;
            crashed = false;
            ShowHidden();
            transform.position = startPosition;
            transform.rotation = startRotation;
            GameState.SetFuel(1f);
            GameState.SetSpeed(0f);
            GameState.SetAltitude(0f);
        }
    }
}

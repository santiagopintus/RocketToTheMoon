using System;
using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    /// <summary>Keeps the player name, credits, best altitude, best tier and the rocket on the pad between scenes.
    /// Only the name is saved in the browser. The rest lasts until the game closes: logged in players get it back from the cloud save.</summary>
    public static class PlayerSession
    {
        public const int MaxNameLength = 16;
        public const int StartingCredits = 350;
        public const float CreditsPerMetre = 6f;
        const string NameKey = "PlayerName";

        public static string PlayerName { get; private set; } = "";

        public static string LastUsedName => PlayerPrefs.GetString(NameKey, "");

        public static int Credits { get; private set; } = StartingCredits;

        // The highest altitude ever reached, in metres. New parts appear in the store as it grows.
        public static float BestAltitude { get; private set; }

        // The highest tier of any part bought. The assembling base grows with it.
        public static int BestTier { get; private set; } = 1;

        public static event Action CreditsChanged;

        public static event Action TierChanged;

        // Fires when the best altitude or the rocket on the pad changes, so the cloud save can follow.
        public static event Action Saved;

        static RocketDesign rocket = new RocketDesign();

        // Parts the player has looked at in the store.
        static readonly List<string> seen = new List<string>();

        // The best altitude when the game was loaded. Only parts that unlock above it count as new.
        static float loadedAltitude;

        // True until the price of the loaded rocket is taken from the credits.
        static bool rocketUnpaid;

        // Starts a new game when Play starts, because the editor keeps static values when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            CreditsChanged = null;
            TierChanged = null;
            Saved = null;
            NewGame();
        }

        // Starts from a saved game. The credits are what the flights paid. The rocket's price is taken off once it is built.
        public static void Load(float bestAltitude, RocketDesign savedRocket)
        {
            BestAltitude = bestAltitude;
            loadedAltitude = bestAltitude;
            rocket = savedRocket;
            rocketUnpaid = true;
            Credits = StartingCredits + Mathf.RoundToInt(bestAltitude * CreditsPerMetre);
            BestTier = 1;
            seen.Clear();
        }

        // Starts from zero: no altitude and an empty pad. The name is kept.
        public static void NewGame()
        {
            Load(0f, new RocketDesign());
        }

        // Takes the price of the loaded rocket from the credits, once, after it is built on the pad.
        public static void PayForLoadedRocket(int price)
        {
            if (!rocketUnpaid)
                return;
            rocketUnpaid = false;
            AddCredits(-price);
        }

        // Keeps the altitude if it beats the best one.
        public static void ReportAltitude(float altitude)
        {
            if (altitude <= BestAltitude)
                return;
            BestAltitude = altitude;
            Saved?.Invoke();
        }

        // Returns true once the best altitude is high enough for the part to show up in the store.
        public static bool IsAvailable(PartData part)
        {
            return BestAltitude >= part.unlockAltitude;
        }

        // Returns true if the part showed up in the store since the game was loaded and the player has not looked at it yet.
        public static bool IsNew(PartData part)
        {
            return part.unlockAltitude > loadedAltitude
                && IsAvailable(part)
                && !seen.Contains(part.id);
        }

        // Remembers that the player saw this part in the store.
        public static void MarkSeen(string partId)
        {
            if (!seen.Contains(partId))
                seen.Add(partId);
        }

        // Adds credits and tells everyone about it.
        public static void AddCredits(int amount)
        {
            Credits += amount;
            CreditsChanged?.Invoke();
        }

        // Pays a price. Returns false (and pays nothing) if the player cannot afford it.
        public static bool TrySpend(int price)
        {
            if (Credits < price)
                return false;
            AddCredits(-price);
            return true;
        }

        // Remembers the tier of a part the player bought, if it is the highest one so far, and tells everyone about it.
        public static void ReportTier(int tier)
        {
            if (tier <= BestTier)
                return;
            BestTier = tier;
            TierChanged?.Invoke();
        }

        // Keeps the rocket the player built last.
        public static void SaveRocket(RocketDesign design)
        {
            rocket = design;
            Saved?.Invoke();
        }

        // The rocket the player built last. Empty if there is none.
        public static RocketDesign LoadRocket()
        {
            return rocket;
        }

        // Saves the name. Returns false if the name is empty.
        public static bool TrySetName(string rawName)
        {
            var name = Sanitize(rawName);
            if (name.Length == 0)
                return false;

            PlayerName = name;
            PlayerPrefs.SetString(NameKey, name);
            PlayerPrefs.Save();
            return true;
        }

        // Removes extra spaces and cuts the name if it is too long.
        public static string Sanitize(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return "";

            var name = rawName.Trim();
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) : name;
        }
    }
}

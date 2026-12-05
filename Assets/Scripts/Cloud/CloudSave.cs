using System;
using System.Collections;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // Saves and loads the logged in player's best altitude and the rocket on the pad, in the "players" collection.
    // Run Upload and Download with StartCoroutine. Guests save nothing.
    public static class CloudSave
    {
        const string Collection = "players";

        // The logged in player's document.
        static string PlayerPath => Collection + "/" + FirebaseAuth.UserId;

        // Downloads the saved game and starts from it. A new account has none, so it starts from zero.
        public static IEnumerator Download(Action<string> done)
        {
            return FirestoreClient.Get(
                PlayerPath,
                (json, problem) =>
                {
                    if (problem == null)
                        Read(json);
                    done(problem);
                }
            );
        }

        // Gives the downloaded best altitude and rocket to the player session.
        static void Read(string json)
        {
            if (json.Length == 0)
            {
                PlayerSession.NewGame();
                return;
            }

            Fields fields = JsonUtility.FromJson<Document>(json).fields;
            PlayerSession.Load(
                (float)fields.bestAltitude.doubleValue,
                RocketDesign.FromJson(fields.rocket.stringValue)
            );
        }

        // Uploads the best altitude and the rocket. "done" gets null if it worked, or what went wrong.
        public static IEnumerator Upload(Action<string> done)
        {
            if (!FirebaseAuth.IsLoggedIn)
                return SkipForGuest(done);
            return FirestoreClient.Set(PlayerPath, ToJson(), done);
        }

        // Uploads nothing and reports no problem, for guests.
        static IEnumerator SkipForGuest(Action<string> done)
        {
            done(null);
            yield break;
        }

        // Builds the document Firestore expects. Every value is wrapped in an object that says its type.
        static string ToJson()
        {
            var fields = new Fields
            {
                name = new Text { stringValue = FirebaseAuth.SavedName },
                bestAltitude = new Number { doubleValue = PlayerSession.BestAltitude },
                rocket = new Text { stringValue = PlayerSession.LoadRocket().ToJson() }
            };
            return JsonUtility.ToJson(new Document { fields = fields });
        }

        [Serializable]
        class Document
        {
            public Fields fields;
        }

        [Serializable]
        class Fields
        {
            public Text name;
            public Number bestAltitude;
            public Text rocket;
        }

        [Serializable]
        class Text
        {
            public string stringValue;
        }

        [Serializable]
        class Number
        {
            public double doubleValue;
        }
    }
}

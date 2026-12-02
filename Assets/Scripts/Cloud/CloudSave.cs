using System;
using System.Collections;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // Saves the logged in player's best altitude and the rocket on the pad in the "players" collection.
    // Run Upload with StartCoroutine. Guests save nothing.
    public static class CloudSave
    {
        const string Collection = "players";

        // Uploads the best altitude and the rocket. "done" gets null if it worked, or what went wrong.
        public static IEnumerator Upload(Action<string> done)
        {
            if (!FirebaseAuth.IsLoggedIn)
                return SkipForGuest(done);
            return FirestoreClient.Set(Collection + "/" + FirebaseAuth.UserId, ToJson(), done);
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

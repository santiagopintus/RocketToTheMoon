using System;
using System.Collections;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // The leaderboard, in the "scores" collection. One score per player, named with the player's ID.
    // Each score keeps the whole flight (parts, seed, wind time), so anyone can fly it again to check it.
    // Run these with StartCoroutine. Guests submit nothing.
    public static class CloudScores
    {
        const string Collection = "scores";

        // The logged in player's score.
        static string ScorePath => Collection + "/" + FirebaseAuth.UserId;

        // Uploads the flight if it beats the player's leaderboard score. "done" gets null if it worked or was not better.
        public static IEnumerator Submit(FlightRecord record, Action<string> done)
        {
            if (!FirebaseAuth.IsLoggedIn || record.altitude <= 0f)
            {
                done(null);
                yield break;
            }

            string json = "";
            string problem = null;
            yield return FirestoreClient.Get(ScorePath, (reply, p) =>
            {
                json = reply;
                problem = p;
            });
            if (problem != null)
            {
                done(problem);
                yield break;
            }

            if (json.Length > 0 && Read(json).altitude.doubleValue >= record.altitude)
            {
                done(null);
                yield break;
            }

            yield return FirestoreClient.Set(ScorePath, ToJson(record), done);
        }

        // Reads the fields of a downloaded score.
        static Fields Read(string json)
        {
            return JsonUtility.FromJson<Document>(json).fields;
        }

        // Builds the document Firestore expects. Every value is wrapped in an object that says its type.
        static string ToJson(FlightRecord record)
        {
            var fields = new Fields
            {
                userId = new Text { stringValue = FirebaseAuth.UserId },
                name = new Text { stringValue = FirebaseAuth.SavedName },
                altitude = new Number { doubleValue = record.altitude },
                flight = new Text { stringValue = JsonUtility.ToJson(record) },
                date = new Time { timestampValue = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") }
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
            public Text userId;
            public Text name;
            public Number altitude;
            public Text flight;
            public Time date;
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

        [Serializable]
        class Time
        {
            public string timestampValue;
        }
    }
}

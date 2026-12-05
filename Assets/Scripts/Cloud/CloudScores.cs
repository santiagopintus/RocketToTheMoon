using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // One leaderboard score: who flew it and the flight itself.
    public class ScoreEntry
    {
        public string userId;
        public string name;
        public float altitude;
        public FlightRecord flight;
    }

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
            yield return FirestoreClient.Get(
                ScorePath,
                (reply, p) =>
                {
                    json = reply;
                    problem = p;
                }
            );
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

        // Downloads the best scores, highest first. Anyone can read them, guests too.
        public static IEnumerator Top(int count, Action<List<ScoreEntry>, string> done)
        {
            return FirestoreClient.Top(
                Collection,
                "altitude",
                count,
                (json, problem) =>
                {
                    var scores = new List<ScoreEntry>();
                    if (problem == null)
                    {
                        // With no scores, the reply has one row without a document.
                        foreach (Row row in JsonUtility.FromJson<Reply>(json).rows)
                            if (row.document?.fields?.flight != null)
                                scores.Add(ToEntry(row.document.fields));
                    }
                    done(scores, problem);
                }
            );
        }

        // Downloads the logged in player's score. "done" gets null if there is none. Not for guests.
        public static IEnumerator Mine(Action<ScoreEntry, string> done)
        {
            return FirestoreClient.Get(
                ScorePath,
                (json, problem) => done(json.Length > 0 ? ToEntry(Read(json)) : null, problem)
            );
        }

        // Turns the fields of a downloaded score into a ScoreEntry.
        static ScoreEntry ToEntry(Fields fields)
        {
            return new ScoreEntry
            {
                userId = fields.userId.stringValue,
                name = fields.name.stringValue,
                altitude = (float)fields.altitude.doubleValue,
                flight = JsonUtility.FromJson<FlightRecord>(fields.flight.stringValue)
            };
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
                date = new Time
                {
                    timestampValue = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
                }
            };
            return JsonUtility.ToJson(new Document { fields = fields });
        }

        // The shape of Firestore's reply to a query.
        [Serializable]
        class Reply
        {
            public Row[] rows;
        }

        [Serializable]
        class Row
        {
            public Document document;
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

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // Keeps blueprints in the Firestore database, so a logged in player has them on any computer.
    // Refresh downloads them all once. Reading uses that copy, and saving and deleting keep it up to date.
    public class CloudBlueprintStorage : BlueprintStorage
    {
        const string Collection = "blueprints";

        // The downloaded blueprints, oldest first.
        List<Fields> blueprints = new List<Fields>();

        // Downloads the player's blueprints.
        public override IEnumerator Refresh(Action<string> done)
        {
            return FirestoreClient.Query(
                Collection,
                (json, problem) =>
                {
                    if (problem == null)
                        Read(json);
                    done(problem);
                }
            );
        }

        // The names of the downloaded blueprints.
        public override List<string> Names()
        {
            return blueprints.ConvertAll(b => b.name.stringValue);
        }

        // Uploads the design. A blueprint with the same name is overwritten.
        public override IEnumerator Save(string name, RocketDesign design, Action<string> done)
        {
            Fields old = Find(name);
            var fields = new Fields
            {
                id = old != null ? old.id : Guid.NewGuid().ToString("N"),
                userId = new Text { stringValue = FirebaseAuth.UserId },
                name = new Text { stringValue = name },
                design = new Text { stringValue = design.ToJson() },
                savedAt = new Time
                {
                    timestampValue = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
                }
            };

            string json = JsonUtility.ToJson(new Upload { fields = fields });
            return FirestoreClient.Set(
                Collection + "/" + fields.id,
                json,
                problem =>
                {
                    if (problem == null)
                    {
                        blueprints.Remove(old);
                        blueprints.Add(fields);
                    }
                    done(problem);
                }
            );
        }

        // Reads the design of the blueprint with this name.
        public override RocketDesign Load(string name)
        {
            return RocketDesign.FromJson(Find(name)?.design.stringValue);
        }

        // Removes the blueprint from the database.
        public override IEnumerator Delete(string name, Action<string> done)
        {
            Fields old = Find(name);
            return FirestoreClient.Delete(
                Collection + "/" + old.id,
                problem =>
                {
                    if (problem == null)
                        blueprints.Remove(old);
                    done(problem);
                }
            );
        }

        // When the blueprint was saved, in the player's local time.
        public override DateTime SavedAt(string name)
        {
            return DateTime.TryParse(Find(name)?.savedAt.timestampValue, out DateTime time)
                ? time
                : DateTime.Now;
        }

        // Turns the database reply into the list of blueprints.
        void Read(string json)
        {
            blueprints.Clear();
            foreach (Row row in JsonUtility.FromJson<Reply>(json).rows)
            {
                // With no blueprints, the reply has one row without a document.
                Fields fields = row.document?.fields;
                if (fields != null && !string.IsNullOrEmpty(fields.name?.stringValue))
                {
                    // The document's ID is the last part of its full name.
                    string path = row.document.name;
                    fields.id = path.Substring(path.LastIndexOf('/') + 1);
                    blueprints.Add(fields);
                }
            }

            // These timestamps sort correctly as text.
            blueprints.Sort(
                (a, b) => string.CompareOrdinal(a.savedAt.timestampValue, b.savedAt.timestampValue)
            );
        }

        // Finds a downloaded blueprint by name, or null.
        Fields Find(string name)
        {
            return blueprints.Find(b => b.name.stringValue == name);
        }

        // The shape of Firestore's reply. Every value is wrapped in an object that says its type.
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
            public string name;
            public Fields fields;
        }

        // What is sent to save a blueprint.
        [Serializable]
        class Upload
        {
            public Fields fields;
        }

        [Serializable]
        class Fields
        {
            // Not stored inside the document: it is the document's own ID.
            [NonSerialized]
            public string id;
            public Text userId;
            public Text name;
            public Text design;
            public Time savedAt;
        }

        [Serializable]
        class Text
        {
            public string stringValue;
        }

        [Serializable]
        class Time
        {
            public string timestampValue;
        }
    }
}

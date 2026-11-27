using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RocketToTheMoon.Core
{
    // Keeps blueprints in the Firestore database, so a logged in player has them on any computer.
    // Refresh downloads them all once. The other methods then read that copy.
    public class CloudBlueprintStorage : BlueprintStorage
    {
        const string Collection = "blueprints";

        // The downloaded blueprints, oldest first.
        List<Fields> blueprints = new List<Fields>();

        // Saving and deleting are not available yet.
        public override bool CanChange => false;

        // Downloads the player's blueprints.
        public override IEnumerator Refresh(Action<string> done)
        {
            return FirestoreClient.Query(Collection, (json, problem) =>
            {
                if (problem == null)
                    Read(json);
                done(problem);
            });
        }

        // The names of the downloaded blueprints.
        public override List<string> Names()
        {
            return blueprints.ConvertAll(b => b.name.stringValue);
        }

        // Not available yet.
        public override void Save(string name, RocketDesign design) { }

        // Reads the design of the blueprint with this name.
        public override RocketDesign Load(string name)
        {
            return RocketDesign.FromJson(Find(name)?.design.stringValue);
        }

        // Not available yet.
        public override void Delete(string name) { }

        // When the blueprint was saved, in the player's local time.
        public override DateTime SavedAt(string name)
        {
            return DateTime.TryParse(Find(name)?.savedAt.timestampValue, out DateTime time) ? time : DateTime.Now;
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
                    blueprints.Add(fields);
            }

            // These timestamps sort correctly as text.
            blueprints.Sort((a, b) => string.CompareOrdinal(a.savedAt.timestampValue, b.savedAt.timestampValue));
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
            public Fields fields;
        }

        [Serializable]
        class Fields
        {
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

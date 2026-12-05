using System;
using System.Collections;
using System.Text;
using UnityEngine.Networking;

namespace RocketToTheMoon.Core
{
    // Reads and writes documents in the Firestore database, using its REST API. The player must be logged in.
    // Run these with StartCoroutine. "problem" is null if it worked, or a message to show the player.
    public static class FirestoreClient
    {
        static string DocumentsUrl =>
            "https://firestore.googleapis.com/v1/projects/"
            + FirebaseConfig.ProjectId
            + "/databases/(default)/documents";

        // Reads one document, like "players/abc". "done" gets its JSON (empty if there is none) and the problem.
        public static IEnumerator Get(string path, Action<string, string> done)
        {
            return Send("GET", "/" + path, null, done);
        }

        // Reads the logged in player's documents of a collection. The JSON looks like {"rows":[{"document":...}]}.
        public static IEnumerator Query(string collection, Action<string, string> done)
        {
            string body =
                "{\"structuredQuery\":{\"from\":[{\"collectionId\":\""
                + collection
                + "\"}],"
                + "\"where\":{\"fieldFilter\":{\"field\":{\"fieldPath\":\"userId\"},\"op\":\"EQUAL\","
                + "\"value\":{\"stringValue\":\""
                + FirebaseAuth.UserId
                + "\"}}}}}";

            // Firestore answers with a list, and JsonUtility can only read an object, so the list gets a name.
            return Send(
                "POST",
                ":runQuery",
                body,
                (json, problem) => done(problem == null ? "{\"rows\":" + json + "}" : "", problem)
            );
        }

        // Reads the documents of a collection with the highest values of a field first. Works for guests too.
        public static IEnumerator Top(
            string collection,
            string field,
            int count,
            Action<string, string> done
        )
        {
            string body =
                "{\"structuredQuery\":{\"from\":[{\"collectionId\":\""
                + collection
                + "\"}],"
                + "\"orderBy\":[{\"field\":{\"fieldPath\":\""
                + field
                + "\"},\"direction\":\"DESCENDING\"}],"
                + "\"limit\":"
                + count
                + "}}";

            return Send(
                "POST",
                ":runQuery",
                body,
                (json, problem) => done(problem == null ? "{\"rows\":" + json + "}" : "", problem)
            );
        }

        // Creates a document, or replaces it if it is already there.
        public static IEnumerator Set(string path, string json, Action<string> done)
        {
            return Send("PATCH", "/" + path, json, (reply, problem) => done(problem));
        }

        // Removes a document.
        public static IEnumerator Delete(string path, Action<string> done)
        {
            return Send("DELETE", "/" + path, null, (reply, problem) => done(problem));
        }

        // Sends one request with the player's token, so the database rules know who is asking. Guests send no token.
        static IEnumerator Send(
            string method,
            string path,
            string body,
            Action<string, string> done
        )
        {
            string loginProblem = null;
            if (FirebaseAuth.IsLoggedIn)
                yield return FirebaseAuth.KeepFresh(problem => loginProblem = problem);
            if (loginProblem != null)
            {
                done("", loginProblem);
                yield break;
            }

            using var request = new UnityWebRequest(DocumentsUrl + path, method);
            request.downloadHandler = new DownloadHandlerBuffer();
            if (FirebaseAuth.IsLoggedIn)
                request.SetRequestHeader("Authorization", "Bearer " + FirebaseAuth.IdToken);
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
                done(request.downloadHandler.text, null);
            else if (method == "GET" && request.responseCode == 404)
                done("", null);
            else
                done("", ErrorMessage(request));
        }

        // Turns a failed request into a message for the player.
        static string ErrorMessage(UnityWebRequest request)
        {
            if (request.result == UnityWebRequest.Result.ConnectionError)
                return "No internet connection";

            UnityEngine.Debug.LogWarning(
                "Firestore request failed: " + request.downloadHandler.text
            );
            return "Could not reach your cloud save";
        }
    }
}

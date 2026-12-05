using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace RocketToTheMoon.Core
{
    // Creates accounts and logs players in with a name and password, using Firebase's REST API.
    // Run these with StartCoroutine. "done" gets null if it worked, or a message to show the player.
    public static class FirebaseAuth
    {
        public const int MinPasswordLength = 6;
        const string AccountsUrl = "https://identitytoolkit.googleapis.com/v1/accounts:";
        const string TokenUrl = "https://securetoken.googleapis.com/v1/token?key=";
        const string EmailEnd = "@players.example.com";
        const string RefreshKey = "FirebaseRefreshToken";
        const string NameKey = "FirebaseName";

        // The logged in player's ID, or empty for a guest.
        public static string UserId { get; private set; } = "";

        // Sent with database requests to prove who the player is. Lasts one hour.
        public static string IdToken { get; private set; } = "";

        static float expiresAt;

        public static bool IsLoggedIn => UserId.Length > 0;

        // True if a login from an earlier visit can be restored with Renew.
        public static bool HasSavedLogin => PlayerPrefs.HasKey(RefreshKey);

        // The name of the player who logged in last.
        public static string SavedName => PlayerPrefs.GetString(NameKey, "");

        // Creates a new account and logs in.
        public static IEnumerator SignUp(string name, string password, Action<string> done)
        {
            return SendPassword("signUp", name, password, done);
        }

        // Logs in to an existing account.
        public static IEnumerator LogIn(string name, string password, Action<string> done)
        {
            return SendPassword("signInWithPassword", name, password, done);
        }

        // Gets a new token using the saved login, without asking for the password again.
        public static IEnumerator Renew(Action<string> done)
        {
            var form = new Dictionary<string, string>
            {
                { "grant_type", "refresh_token" },
                { "refresh_token", PlayerPrefs.GetString(RefreshKey, "") }
            };

            using UnityWebRequest request = UnityWebRequest.Post(
                TokenUrl + FirebaseConfig.ApiKey,
                form
            );
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                done(ErrorMessage(request));
                yield break;
            }

            var reply = JsonUtility.FromJson<RenewReply>(request.downloadHandler.text);
            Remember(reply.user_id, reply.id_token, reply.refresh_token, reply.expires_in);
            done(null);
        }

        // Renews the token only if it is about to run out. Call before using IdToken.
        public static IEnumerator KeepFresh(Action<string> done)
        {
            if (Time.realtimeSinceStartup < expiresAt)
                done(null);
            else
                yield return Renew(done);
        }

        // Forgets the login.
        public static void LogOut()
        {
            UserId = "";
            IdToken = "";
            expiresAt = 0f;
            PlayerPrefs.DeleteKey(RefreshKey);
            PlayerPrefs.DeleteKey(NameKey);
            PlayerPrefs.Save();
        }

        // Sends the name and password to sign up or log in.
        static IEnumerator SendPassword(
            string action,
            string name,
            string password,
            Action<string> done
        )
        {
            string problem = CheckInput(name, password);
            if (problem != null)
            {
                done(problem);
                yield break;
            }

            // Firebase needs an email, so one is made up from the name.
            var body = new PasswordBody { email = name + EmailEnd, password = password };
            string url = AccountsUrl + action + "?key=" + FirebaseConfig.ApiKey;

            using UnityWebRequest request = UnityWebRequest.Post(
                url,
                JsonUtility.ToJson(body),
                "application/json"
            );
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                done(ErrorMessage(request));
                yield break;
            }

            var reply = JsonUtility.FromJson<PasswordReply>(request.downloadHandler.text);
            PlayerPrefs.SetString(NameKey, name);
            Remember(reply.localId, reply.idToken, reply.refreshToken, reply.expiresIn);
            done(null);
        }

        // Returns what is wrong with the name or password, or null if they are fine.
        static string CheckInput(string name, string password)
        {
            if (!Regex.IsMatch(name, "^[A-Za-z0-9]{1," + PlayerSession.MaxNameLength + "}$"))
                return "Use only letters and numbers in the name";
            if (password.Length < MinPasswordLength)
                return "The password needs " + MinPasswordLength + " characters or more";
            return null;
        }

        // Keeps the tokens, and saves the refresh token for the next visit.
        static void Remember(string userId, string idToken, string refreshToken, string seconds)
        {
            UserId = userId;
            IdToken = idToken;
            expiresAt = Time.realtimeSinceStartup + float.Parse(seconds) - 60f;
            PlayerPrefs.SetString(RefreshKey, refreshToken);
            PlayerPrefs.Save();
        }

        // Turns Firebase's error code into a message for the player.
        static string ErrorMessage(UnityWebRequest request)
        {
            string reply = request.downloadHandler.text;
            if (reply.Contains("EMAIL_EXISTS"))
                return "That name is already taken";
            if (reply.Contains("INVALID_LOGIN_CREDENTIALS"))
                return "Wrong name or password";
            if (reply.Contains("TOO_MANY_ATTEMPTS"))
                return "Too many tries. Wait a moment";
            if (request.result == UnityWebRequest.Result.ConnectionError)
                return "No internet connection";

            Debug.LogWarning("Firebase login failed: " + reply);
            return "Login failed. Try again later";
        }

        [Serializable]
        class PasswordBody
        {
            public string email;
            public string password;
            public bool returnSecureToken = true;
        }

        [Serializable]
        class PasswordReply
        {
            public string localId;
            public string idToken;
            public string refreshToken;
            public string expiresIn;
        }

        [Serializable]
        class RenewReply
        {
            public string user_id;
            public string id_token;
            public string refresh_token;
            public string expires_in;
        }
    }
}

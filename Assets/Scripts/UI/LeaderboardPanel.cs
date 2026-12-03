using System.Collections;
using System.Collections.Generic;
using RocketToTheMoon.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketToTheMoon.UI
{
    // The leaderboard window: the top 10 scores and the player's own best.
    // It loads the top 20, flies each one again and hides any that fail the check.
    public class LeaderboardPanel : MonoBehaviour
    {
        // How many scores are downloaded, and how many are shown.
        const int LoadCount = 20;
        const int ShowCount = 10;

        [SerializeField]
        Button openButton;

        [SerializeField]
        GameObject panel;

        [SerializeField]
        Button closeButton;

        [SerializeField]
        TMP_Text messageLabel;

        [SerializeField]
        TMP_Text ownLabel;

        // One row per place. Each has the children "Rank", "Name" and "Altitude".
        [SerializeField]
        Transform[] rows;

        [SerializeField]
        ShopPanel shop;

        [SerializeField]
        FlightSimulator simulator;

        // Hides the window and connects the buttons.
        void Awake()
        {
            panel.SetActive(false);
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
        }

        // Hides the button (and closes the window) while a rocket is flying or waiting for Continue.
        void Update()
        {
            bool onPad = !simulator.HasFlight;
            openButton.gameObject.SetActive(onPad);
            if (!onPad && panel.activeSelf)
                Close();
        }

        // Shows the window with empty rows, then loads the scores.
        void Open()
        {
            panel.SetActive(true);
            ShowRows(new List<ScoreEntry>());
            ownLabel.text = "";
            StopAllCoroutines();
            StartCoroutine(Load());
        }

        // Hides the window.
        void Close()
        {
            StopAllCoroutines();
            panel.SetActive(false);
        }

        // Downloads the top scores and the player's own, checks them one per frame and shows the honest ones.
        IEnumerator Load()
        {
            messageLabel.text = "Loading...";
            List<ScoreEntry> top = null;
            string problem = null;
            yield return CloudScores.Top(LoadCount, (scores, p) =>
            {
                top = scores;
                problem = p;
            });
            if (problem != null)
            {
                messageLabel.text = problem;
                yield break;
            }

            yield return LoadOwn();

            messageLabel.text = "Checking scores...";
            var honest = new List<ScoreEntry>();
            foreach (ScoreEntry score in top)
            {
                if (honest.Count == ShowCount)
                    break;
                if (IsHonest(score))
                    honest.Add(score);
                else
                    Debug.LogWarning("Leaderboard: hid the score of " + score.name);
                yield return null;
            }

            ShowRows(honest);
            messageLabel.text = honest.Count == 0 ? "No scores yet. Be the first!" : "";
        }

        // Shows the player's best score under the list. Guests get asked to log in.
        IEnumerator LoadOwn()
        {
            if (!FirebaseAuth.IsLoggedIn)
            {
                ownLabel.text = "Log in to put your scores here";
                yield break;
            }

            ScoreEntry mine = null;
            yield return CloudScores.Mine((score, p) => mine = score);
            ownLabel.text = mine == null ? "You have no score yet" : "Your best: " + mine.altitude.ToString("0") + " m";
        }

        // True if the flight gives the score it claims when flown again.
        bool IsHonest(ScoreEntry score)
        {
            if (score.flight == null || Mathf.Abs(score.flight.altitude - score.altitude) > 0.01f)
                return false;
            return FlightValidator.Check(score.flight, shop.Parts);
        }

        // Fills every row with a score, or a dash if there are not enough. The player's own row is light teal.
        void ShowRows(List<ScoreEntry> scores)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < scores.Count;
                TMP_Text nameLabel = rows[i].Find("Name").GetComponent<TMP_Text>();
                TMP_Text altitudeLabel = rows[i].Find("Altitude").GetComponent<TMP_Text>();
                nameLabel.text = used ? scores[i].name : "-";
                altitudeLabel.text = used ? scores[i].altitude.ToString("0") + " m" : "";

                bool mine = used && scores[i].userId == FirebaseAuth.UserId;
                nameLabel.color = mine ? Palette.LightTeal : Palette.Moonlight;
            }
        }
    }
}

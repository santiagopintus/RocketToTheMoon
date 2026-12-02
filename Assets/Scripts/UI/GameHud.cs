using RocketToTheMoon.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketToTheMoon.UI
{
    /// <summary>Shows the player name, credits, best altitude and a menu button in the game scene.
    /// Also uploads the saved game to the cloud and warns the player if that fails.</summary>
    public class GameHud : MonoBehaviour
    {
        [SerializeField]
        TMP_Text playerNameLabel;

        [SerializeField]
        TMP_Text creditsLabel;

        [SerializeField]
        TMP_Text bestLabel;

        [SerializeField]
        Button menuButton;

        [SerializeField]
        TMP_Text saveWarningLabel;

        bool uploading;
        bool uploadAgain;

        // Shows the player name and connects the menu button.
        void Awake()
        {
            // If we start from this scene in the editor, use the saved name.
            var name = PlayerSession.PlayerName;
            if (name.Length == 0)
                name =
                    PlayerSession.LastUsedName.Length > 0 ? PlayerSession.LastUsedName : "Engineer";

            playerNameLabel.text = name;
            menuButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.MainMenu));
        }

        // Starts listening for credit changes and shows the current credits.
        void OnEnable()
        {
            PlayerSession.CreditsChanged += ShowCredits;
            PlayerSession.Saved += UploadSave;
            ShowCredits();
        }

        void OnDisable()
        {
            PlayerSession.CreditsChanged -= ShowCredits;
            PlayerSession.Saved -= UploadSave;
            uploading = false;
        }

        // Uploads once when the game starts, so the cloud matches the browser (and New Game resets it).
        void Start()
        {
            saveWarningLabel.text = "";
            UploadSave();
        }

        // Uploads the saved game. If an upload is already running, uploads again when it ends, so the newest data wins.
        void UploadSave()
        {
            if (uploading)
            {
                uploadAgain = true;
                return;
            }

            uploading = true;
            uploadAgain = false;
            StartCoroutine(CloudSave.Upload(FinishUpload));
        }

        // Shows a warning if the upload failed, or clears it, then uploads again if something changed meanwhile.
        void FinishUpload(string problem)
        {
            uploading = false;
            if (problem == "No internet connection")
                saveWarningLabel.text = "Not saved. Check your connection";
            else if (problem != null)
                saveWarningLabel.text = "Not saved to the cloud";
            else
                saveWarningLabel.text = "";

            if (uploadAgain)
                UploadSave();
        }

        // Writes the player's credits and best altitude.
        // After a flight the best altitude is saved before the credits change, so a new record shows here too.
        void ShowCredits()
        {
            if (creditsLabel != null)
                creditsLabel.text = PlayerSession.Credits + " credits";
            if (bestLabel != null)
                bestLabel.text = "Best " + PlayerSession.BestAltitude.ToString("0") + " m";
        }
    }
}

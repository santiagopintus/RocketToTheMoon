using RocketToTheMoon.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketToTheMoon.UI
{
    /// <summary>Controls the main menu. Play loads the game, asking to log in first if needed. New Game erases the save first.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField]
        Button playButton;

        [SerializeField]
        Button quitButton;

        [SerializeField]
        Button newGameButton;

        [SerializeField]
        Button logOutButton;

        [SerializeField]
        LoginPanel loginPanel;

        string newGameText;
        bool askingNewGame;

        // Connects the buttons.
        void Awake()
        {
            playButton.onClick.AddListener(Play);
            quitButton.onClick.AddListener(Quit);
            newGameText = newGameButton.GetComponentInChildren<TMP_Text>().text;
            newGameButton.onClick.AddListener(NewGame);
#if UNITY_WEBGL && !UNITY_EDITOR
            // A browser tab cannot be closed by the game.
            quitButton.gameObject.SetActive(false);
#endif
            logOutButton.onClick.AddListener(LogOut);
            ShowLogOut();
        }

        // The first click asks the player to click again. The second click erases the save and plays.
        void NewGame()
        {
            if (!askingNewGame)
            {
                SetAskingNewGame(true);
                return;
            }

            PlayerSession.NewGame();
            Play();
        }

        // Shows "click again" on the New Game button, or puts its normal text back.
        void SetAskingNewGame(bool asking)
        {
            askingNewGame = asking;
            newGameButton.GetComponentInChildren<TMP_Text>().text = asking
                ? "SURE? CLICK AGAIN"
                : newGameText;
        }

        // Goes straight to the game if there is a saved login. If not, opens the login panel.
        void Play()
        {
            SetAskingNewGame(false);

            if (!FirebaseAuth.HasSavedLogin)
            {
                loginPanel.Open();
                return;
            }

            SetButtonsOn(false);
            StartCoroutine(FirebaseAuth.Renew(FinishRenew));
        }

        // Starts the game if the saved login still works, or asks to log in again.
        void FinishRenew(string problem)
        {
            SetButtonsOn(true);

            if (problem != null)
                loginPanel.Open(problem);
            else if (PlayerSession.TrySetName(FirebaseAuth.SavedName))
                SceneManager.LoadScene(SceneNames.Game);
        }

        // Turns the menu buttons on or off while waiting for Firebase.
        void SetButtonsOn(bool on)
        {
            playButton.interactable = on;
            newGameButton.interactable = on;
            logOutButton.interactable = on;
        }

        // Forgets the saved login.
        void LogOut()
        {
            FirebaseAuth.LogOut();
            ShowLogOut();
        }

        // Shows the Log Out button, with the player's name, only if there is a saved login.
        void ShowLogOut()
        {
            logOutButton.gameObject.SetActive(FirebaseAuth.HasSavedLogin);
            logOutButton.GetComponentInChildren<TMP_Text>().text =
                "LOG OUT " + FirebaseAuth.SavedName.ToUpper();
        }

        // Closes the game (or stops play mode in the editor).
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

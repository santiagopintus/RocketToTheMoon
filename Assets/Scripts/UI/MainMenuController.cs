using System.Collections;
using RocketToTheMoon.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketToTheMoon.UI
{
    /// <summary>Controls the main menu. Play loads the saved game, asking to log in first if needed. New Game starts from zero.</summary>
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
            playButton.onClick.AddListener(() => Play(false));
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

        // The first click asks the player to click again. The second click plays a new game.
        void NewGame()
        {
            if (!askingNewGame)
            {
                SetAskingNewGame(true);
                return;
            }

            Play(true);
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
        void Play(bool newGame)
        {
            SetAskingNewGame(false);

            if (!FirebaseAuth.HasSavedLogin)
            {
                loginPanel.Open("", newGame);
                return;
            }

            SetButtonsOn(false);
            StartCoroutine(RenewAndLoad(newGame));
        }

        // Restores the saved login and loads the cloud save (or starts a new game), then starts the game.
        // If something fails, asks to log in again.
        IEnumerator RenewAndLoad(bool newGame)
        {
            string problem = null;
            yield return FirebaseAuth.Renew(p => problem = p);
            if (problem == null && newGame)
                PlayerSession.NewGame();
            else if (problem == null)
                yield return CloudSave.Download(p => problem = p);

            SetButtonsOn(true);
            if (problem != null)
                loginPanel.Open(problem, newGame);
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

        // Forgets the saved login and the player's progress, so a guest starts from zero.
        void LogOut()
        {
            FirebaseAuth.LogOut();
            PlayerSession.NewGame();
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

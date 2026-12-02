using System;
using System.Collections;
using RocketToTheMoon.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketToTheMoon.UI
{
    /// <summary>The login window of the main menu: log in, create an account or play as guest.</summary>
    public class LoginPanel : MonoBehaviour
    {
        [SerializeField]
        GameObject panel;

        [SerializeField]
        TMP_InputField nameInput;

        [SerializeField]
        TMP_InputField passwordInput;

        [SerializeField]
        TMP_Text messageLabel;

        [SerializeField]
        Button logInButton;

        [SerializeField]
        Button createButton;

        [SerializeField]
        Button guestButton;

        [SerializeField]
        Button backButton;

        [SerializeField]
        Button playButton;

        // True while waiting for Firebase to answer.
        bool busy;

        // True if the player asked for a new game, so the cloud save is reset instead of loaded.
        bool newGame;

        // Hides the panel and connects the buttons.
        void Awake()
        {
            panel.SetActive(false);
            nameInput.characterLimit = PlayerSession.MaxNameLength;

            logInButton.onClick.AddListener(LogIn);
            createButton.onClick.AddListener(CreateAccount);
            guestButton.onClick.AddListener(PlayAsGuest);
            backButton.onClick.AddListener(Close);
            nameInput.onValueChanged.AddListener(_ => RefreshButtons());
            passwordInput.onValueChanged.AddListener(_ => RefreshButtons());
            nameInput.onSubmit.AddListener(_ => passwordInput.ActivateInputField());
            passwordInput.onSubmit.AddListener(_ => LogIn());
        }

        // Closes the panel when Escape is pressed.
        void Update()
        {
            if (
                panel.activeSelf
                && !busy
                && Keyboard.current != null
                && Keyboard.current.escapeKey.wasPressedThisFrame
            )
                Close();
        }

        // Shows the panel with the last used name and an optional message. Remembers if a new game was asked for.
        public void Open(string message = "", bool startNewGame = false)
        {
            newGame = startNewGame;
            panel.SetActive(true);
            nameInput.text = PlayerSession.LastUsedName;
            passwordInput.text = "";
            messageLabel.text = message;
            RefreshButtons();
            nameInput.Select();
            nameInput.ActivateInputField();
        }

        // Hides the panel and goes back to the Play button.
        void Close()
        {
            panel.SetActive(false);
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        // Turns the buttons on only when what they need is typed in.
        void RefreshButtons()
        {
            bool hasName = PlayerSession.Sanitize(nameInput.text).Length > 0;
            bool hasBoth = hasName && passwordInput.text.Length > 0;

            logInButton.interactable = hasBoth && !busy;
            createButton.interactable = hasBoth && !busy;
            guestButton.interactable = hasName && !busy;
            backButton.interactable = !busy;
        }

        // Logs in to an existing account.
        void LogIn()
        {
            Send(FirebaseAuth.LogIn);
        }

        // Creates a new account.
        void CreateAccount()
        {
            Send(FirebaseAuth.SignUp);
        }

        // Sends the name and password, then starts the game or shows what went wrong.
        void Send(Func<string, string, Action<string>, IEnumerator> request)
        {
            string name = PlayerSession.Sanitize(nameInput.text);
            if (busy || name.Length == 0 || passwordInput.text.Length == 0)
                return;

            busy = true;
            messageLabel.text = "Connecting...";
            RefreshButtons();
            StartCoroutine(SendAndLoad(request, name, passwordInput.text));
        }

        // Logs in, then loads the cloud save (or starts a new game) before finishing.
        IEnumerator SendAndLoad(Func<string, string, Action<string>, IEnumerator> request, string name, string password)
        {
            string problem = null;
            yield return request(name, password, p => problem = p);
            if (problem == null && newGame)
                PlayerSession.NewGame();
            else if (problem == null)
                yield return CloudSave.Download(p => problem = p);
            Finish(name, problem);
        }

        // Handles Firebase's answer.
        void Finish(string name, string problem)
        {
            busy = false;
            RefreshButtons();

            if (problem == null)
                StartGame(name);
            else
                messageLabel.text = problem;
        }

        // Starts the game without an account. A new game, or the progress of a player who was logged in, is not kept.
        void PlayAsGuest()
        {
            if (newGame || FirebaseAuth.IsLoggedIn)
                PlayerSession.NewGame();
            FirebaseAuth.LogOut();
            StartGame(nameInput.text);
        }

        // Saves the name and loads the game scene.
        void StartGame(string name)
        {
            if (PlayerSession.TrySetName(name))
                SceneManager.LoadScene(SceneNames.Game);
        }
    }
}

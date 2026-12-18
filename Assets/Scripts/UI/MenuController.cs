using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UIGame
{
    /// <summary>
    /// Main menu (also the pause menu), settings, username prompt and the end-of-level screens.
    /// Overlays fade and scale in.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        public GameManager game;
        public AudioManager audioManager;

        [Header("Overlays")]
        public GameObject menuOverlay;
        public GameObject settingsOverlay;
        public GameObject usernameOverlay;
        public GameObject levelCompleteOverlay;
        public GameObject gameOverOverlay;
        public GameObject endOverlay;

        [Header("Main menu")]
        public Button continueButton;
        public Text continueLabel;
        public Button newGameButton;
        public Button settingsButton;
        public Button quitButton;
        public Text usernameText;

        [Header("Settings")]
        public Button soundButton;
        public Text soundLabel;
        public Button hintsButton;
        public Text hintsLabel;
        public Button resetButton;
        public Button closeSettingsButton;

        [Header("Username")]
        public InputField usernameInput;
        public Button saveUsernameButton;

        [Header("End of level")]
        public Text levelCompleteMessage;
        public Button nextLevelButton;
        public Button retryButton;
        public Button gameOverMenuButton;
        public Text endMessage;
        public Button endMenuButton;

        private readonly Dictionary<GameObject, float> _fades = new Dictionary<GameObject, float>();

        private void Awake()
        {
            continueButton.onClick.AddListener(OnContinue);
            newGameButton.onClick.AddListener(OnNewGame);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(OnQuit);
            closeSettingsButton.onClick.AddListener(CloseSettings);
            soundButton.onClick.AddListener(ToggleSound);
            hintsButton.onClick.AddListener(ToggleHints);
            resetButton.onClick.AddListener(OnResetSavedData);
            saveUsernameButton.onClick.AddListener(OnSaveUsername);
            usernameInput.onSubmit.AddListener(_ => OnSaveUsername());
            nextLevelButton.onClick.AddListener(() => { Hide(levelCompleteOverlay); game.NextLevel(); });
            retryButton.onClick.AddListener(() => { Hide(gameOverOverlay); game.RestartLevel(); });
            gameOverMenuButton.onClick.AddListener(() => { Hide(gameOverOverlay); OpenMainMenu(); });
            endMenuButton.onClick.AddListener(() => { Hide(endOverlay); OpenMainMenu(); });

            foreach (var b in GetComponentsInChildren<Button>(true))
                b.onClick.AddListener(() => audioManager.Play(Sfx.Click, 0.6f));

            game.LevelCompleted += OnLevelCompleted;
            game.TimeUp += () => Show(gameOverOverlay);
        }

        private void Start()
        {
            foreach (var o in new[] { settingsOverlay, usernameOverlay, levelCompleteOverlay, gameOverOverlay, endOverlay })
                o.SetActive(false);
            OpenMainMenu();
            RefreshSettingsLabels();

            string name = SaveSystem.Username;
            if (name == null || name == "Player")
            {
                Show(usernameOverlay);
                usernameInput.text = string.Empty;
                usernameInput.ActivateInputField();
            }
            else
            {
                ShowUsername(name);
            }
        }

        private void Update()
        {
            foreach (var pair in new List<KeyValuePair<GameObject, float>>(_fades))
            {
                var go = pair.Key;
                float t = Mathf.Min(1f, pair.Value + Time.unscaledDeltaTime / 0.22f);
                _fades[go] = t;
                float e = 1f - Mathf.Pow(1f - t, 3f);
                go.GetComponent<CanvasGroup>().alpha = e;
                if (go.transform.childCount > 0)
                    go.transform.GetChild(0).localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
                if (t >= 1f) _fades.Remove(go);
            }

            bool pausePressed = (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) ||
                                (Gamepad.current?.startButton.wasPressedThisFrame ?? false);
            if (!pausePressed) return;

            if (settingsOverlay.activeSelf) CloseSettings();
            else if (menuOverlay.activeSelf && game.InSession) OnContinue();
            else if (game.IsPlaying) OpenPauseMenu();
        }

        // ------------------------------------------------------------------ menu

        private void OpenMainMenu()
        {
            game.Pause();
            continueLabel.text = "Continue";
            continueButton.interactable = SaveSystem.HasSave;
            Show(menuOverlay);
            audioManager.SetMenuMode(true);
        }

        private void OpenPauseMenu()
        {
            game.Pause();
            continueLabel.text = "Resume";
            continueButton.interactable = true;
            Show(menuOverlay);
            audioManager.SetMenuMode(true);
        }

        private void CloseMenu()
        {
            Hide(menuOverlay);
            audioManager.SetMenuMode(false);
        }

        private void OnContinue()
        {
            if (game.InSession)
            {
                game.Resume();
                CloseMenu();
            }
            else if (game.ContinueFromSave())
            {
                CloseMenu();
            }
        }

        private void OnNewGame()
        {
            game.NewGame();
            CloseMenu();
        }

        private static void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnLevelCompleted(bool isLast, float seconds)
        {
            string time = $"{Mathf.FloorToInt(seconds / 60f)}:{Mathf.FloorToInt(seconds % 60f):00}";
            if (isLast)
            {
                endMessage.text = $"Both sides of the glass are yours.\nLast level cleared in {time}.";
                Show(endOverlay);
            }
            else
            {
                levelCompleteMessage.text = $"Cleared in {time}.";
                Show(levelCompleteOverlay);
            }
        }

        // ------------------------------------------------------------------ settings

        /// <summary>The settings card takes the menu card's place (two drawn cards on top of each other look messy).</summary>
        private void OpenSettings()
        {
            Hide(menuOverlay);
            Show(settingsOverlay);
        }

        private void CloseSettings()
        {
            Hide(settingsOverlay);
            Show(menuOverlay);
        }

        private void ToggleSound()
        {
            SaveSystem.SoundOn = !SaveSystem.SoundOn;
            audioManager.SetMuted(!SaveSystem.SoundOn);
            RefreshSettingsLabels();
        }

        private void ToggleHints()
        {
            SaveSystem.HintsOn = !SaveSystem.HintsOn;
            game.SetHints(SaveSystem.HintsOn);
            RefreshSettingsLabels();
        }

        private void RefreshSettingsLabels()
        {
            soundLabel.text = SaveSystem.SoundOn ? "Sound: On" : "Sound: Off";
            hintsLabel.text = SaveSystem.HintsOn ? "Reflection hints: On" : "Reflection hints: Off";
        }

        private static void OnResetSavedData()
        {
            SaveSystem.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ------------------------------------------------------------------ username

        private void OnSaveUsername()
        {
            string name = usernameInput.text.Trim();
            if (name.Length == 0) name = "Player";
            SaveSystem.SetUsername(name);
            ShowUsername(name);
            Hide(usernameOverlay);
        }

        private void ShowUsername(string name)
        {
            usernameText.text = $"Player: {(string.IsNullOrEmpty(name) ? "Guest" : name)}";
        }

        // ------------------------------------------------------------------ overlay helpers

        private void Show(GameObject overlay)
        {
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            var group = overlay.GetComponent<CanvasGroup>();
            if (group == null) group = overlay.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            _fades[overlay] = 0f;
        }

        private void Hide(GameObject overlay)
        {
            _fades.Remove(overlay);
            overlay.SetActive(false);
        }
    }
}

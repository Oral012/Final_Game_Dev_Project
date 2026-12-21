using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum Difficulty { Apprentice, Warrior, Grandmaster }
public enum TypingMode { English, Khmer }   // Added: which words the player types

/// Self-contained start screen: player name, difficulty, PLAY button.
/// No other project scripts are required.

/// Other scripts can read:
///   StartMenu.GameStarted, StartMenu.SelectedDifficulty, StartMenu.PlayerName
///   StartMenu.OnPlay (event, fired once when PLAY is pressed)
///   StartMenu.SubmitScore(score)  -> saves a best score per difficulty
///
/// While the menu is showing, Time.timeScale is 0 (freezeUntilPlay), so enemies,
/// spawners and animations are frozen until the player presses PLAY.
public class StartMenu : MonoBehaviour
{
    public static bool GameStarted { get; private set; }
    public static Difficulty SelectedDifficulty { get; private set; } = Difficulty.Warrior;
    public static string PlayerName { get; private set; } = "PLAYER";
    public static event Action<Difficulty, string> OnPlay;

    // Added: typing practice picked on the start menu (saved for next time). enemy.cs reads it to pick words.
    public static TypingMode Typing { get; private set; } = TypingMode.English;
    const string TypingKey = "kls_typing_mode";
    /// Set by GameUI "Restart": the next scene load skips the menu and starts right away.
    public static bool AutoStartNextLoad;

    public static int GetBest(Difficulty d) => PlayerPrefs.GetInt("kls_best_" + d, 0);
    public static string GetBestName(Difficulty d) => PlayerPrefs.GetString("kls_best_" + d + "_name", "-");

    /// Call at game over. Returns true if it is a new best for the current difficulty.
    public static bool SubmitScore(int score)
    {
        if (score <= GetBest(SelectedDifficulty)) return false;
        PlayerPrefs.SetInt("kls_best_" + SelectedDifficulty, score);
        PlayerPrefs.SetString("kls_best_" + SelectedDifficulty + "_name", PlayerName);
        PlayerPrefs.Save();
        return true;
    }
    
    [Header("Panels")]
    public GameObject menuPanel;             
    public GameObject[] showOnPlay;           
    public bool freezeUntilPlay = true;

    [Header("Widgets")]
    public Button playButton;
    public Button apprenticeButton, warriorButton, grandmasterButton;
    public Button englishTypingButton, khmerTypingButton;   // Added
    public TMP_Text khmerKeyboardHint;                      // Added: "switch your keyboard to Khmer" note
    public TMP_InputField nameInput;
    public TMP_Text modeDescriptionText;
    public TMP_Text bestScoreText;
    public TMP_Text nameErrorText;   // Added: red message shown when PLAY is pressed without a name
    public TMP_Text namePreviewText;
    public Color selectedColor = new Color(1f, 0.8f, 0.2f);
    public Color normalColor = Color.white;

    const string NameKey = "kls_player_name";

    void Awake()
    {
        GameStarted = false;
        if (freezeUntilPlay) Time.timeScale = 0f;
    }

    void Start()
    {
        if (menuPanel) menuPanel.SetActive(true);
        foreach (var go in showOnPlay) if (go) go.SetActive(false);

        if (nameInput)
        {
            nameInput.characterLimit = 12;
            nameInput.text = PlayerPrefs.GetString(NameKey, "");
            nameInput.onSubmit.AddListener(_ => Play());         
            nameInput.onValueChanged.AddListener(_ => ShowNameError(false));   // Added: hide the error once they type
            nameInput.onValueChanged.AddListener(UpdateNamePreview);
            UpdateNamePreview(nameInput.text);
        }
        ShowNameError(false);   // Added

        if (playButton)        playButton.onClick.AddListener(Play);
        if (apprenticeButton)  apprenticeButton.onClick.AddListener(() => Select(Difficulty.Apprentice));
        if (warriorButton)     warriorButton.onClick.AddListener(() => Select(Difficulty.Warrior));
        if (grandmasterButton) grandmasterButton.onClick.AddListener(() => Select(Difficulty.Grandmaster));

        Select(SelectedDifficulty);

        // Added: typing practice buttons, and load the choice from last time.
        if (englishTypingButton) englishTypingButton.onClick.AddListener(() => SetTypingMode(TypingMode.English));
        if (khmerTypingButton)   khmerTypingButton.onClick.AddListener(() => SetTypingMode(TypingMode.Khmer));
        SetTypingMode(PlayerPrefs.GetInt(TypingKey, 0) == 1 ? TypingMode.Khmer : TypingMode.English);

        if (AutoStartNextLoad) { AutoStartNextLoad = false; Play(); }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (!GameStarted && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Play();
    }

    void OnDestroy() => Time.timeScale = 1f;    
    void Select(Difficulty d)
    {
        SelectedDifficulty = d;
        Tint(apprenticeButton,  d == Difficulty.Apprentice);
        Tint(warriorButton,     d == Difficulty.Warrior);
        Tint(grandmasterButton, d == Difficulty.Grandmaster);

        if (modeDescriptionText)
            modeDescriptionText.text =
                d == Difficulty.Apprentice ? "Slow enemies  |  short words  |  light damage" :
                d == Difficulty.Warrior    ? "Standard speed  |  mixed words  |  standard damage" :
                                             "Fast enemies  |  long phrases  |  heavy damage";

        if (bestScoreText)
            bestScoreText.text = GetBest(d).ToString("000000");
    }

    // Added: picks English (Latin letters) or Khmer words to type, and remembers it.
    void SetTypingMode(TypingMode mode)
    {
        Typing = mode;
        PlayerPrefs.SetInt(TypingKey, mode == TypingMode.Khmer ? 1 : 0);
        Tint(englishTypingButton, mode == TypingMode.English);
        Tint(khmerTypingButton,   mode == TypingMode.Khmer);
        if (khmerKeyboardHint) khmerKeyboardHint.gameObject.SetActive(mode == TypingMode.Khmer);
    }

    void Tint(Button b, bool on)
    {
        if (b && b.image) b.image.color = on ? selectedColor : normalColor;
        var label = b ? b.GetComponentInChildren<TMP_Text>() : null;
        if (label) label.color = on ? new Color(0.08f, 0.06f, 0.16f) : new Color(0.95f, 0.9f, 0.78f);
    }

    void Play()
    {
        if (GameStarted) return;

        string n = nameInput ? nameInput.text.Trim().ToUpperInvariant() : "";

        // Added: the player must enter a name before they can play.
        if (nameInput && string.IsNullOrEmpty(n))
        {
            ShowNameError(true);
            return;
        }

        PlayerName = string.IsNullOrEmpty(n) ? "PLAYER" : n;
        if (nameInput) PlayerPrefs.SetString(NameKey, nameInput.text);

        GameStarted = true;
        Time.timeScale = 1f;
        if (menuPanel) menuPanel.SetActive(false);
        foreach (var go in showOnPlay) if (go) go.SetActive(true);

        OnPlay?.Invoke(SelectedDifficulty, PlayerName);
    }

    // Added: shows or hides the "please enter your name" message.
    void ShowNameError(bool show)
    {
        if (nameErrorText) nameErrorText.gameObject.SetActive(show);
    }

    void UpdateNamePreview(string value)
    {
        if (namePreviewText)
        {
            string preview = string.IsNullOrWhiteSpace(value) ? "PLAYER" : value.Trim().ToUpperInvariant();
            namePreviewText.text = "PREVIEW: " + preview;
        }
    }
}
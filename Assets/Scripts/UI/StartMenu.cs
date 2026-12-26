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
    const int NameMaxLength = 20;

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
    public Button khmerLanguageButton, englishLanguageButton;   // Added: interface language (Lang.cs), not the typing words
    public Button soundButton;   // Added (clean layout): sound on / off, saved for next time
    public Image soundIcon;
    public TMP_InputField nameInput;
    public TMP_Text modeDescriptionText;
    public TMP_Text bestScoreText;
    public TMP_Text nameErrorText;   // Added: red message shown when PLAY is pressed without a name
    public TMP_Text namePreviewText;
    // Added: How to play board (UIBuilder.BuildHowTo). Shown before a game until "Don't show again" is ticked.
    public GameObject howToPanel;
    public Button howToButton, howToReadyButton, howToDontShowButton;
    public GameObject howToDontShowMark;
    public Color selectedColor = new Color(1f, 0.8f, 0.2f);
    public Color normalColor = Color.white;

    const string NameKey = "kls_player_name";
    const string SoundKey = "kls_sound";   // Added: 1 = sound on, 0 = off
    const string HowToKey = "kls_howto_hidden";   // Added: 1 = don't show How to play before a game
    bool startAfterHowTo, dontShowHowTo;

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
            nameInput.characterLimit = NameMaxLength;
            string savedName = PlayerPrefs.GetString(NameKey, "");
            nameInput.text = savedName.Length > NameMaxLength ? savedName.Substring(0, NameMaxLength) : savedName;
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

        // Added: interface language buttons (the choice is saved by Lang).
        if (khmerLanguageButton)   khmerLanguageButton.onClick.AddListener(() => SetLanguage(Language.Khmer));
        if (englishLanguageButton) englishLanguageButton.onClick.AddListener(() => SetLanguage(Language.English));
        SetLanguage(Lang.Current);

        // Added (clean layout): sound button. AudioListener.volume mutes every sound in the game.
        if (soundButton) soundButton.onClick.AddListener(() => SetSound(AudioListener.volume <= 0f));
        SetSound(PlayerPrefs.GetInt(SoundKey, 1) == 1);

        // Added: How to play
        if (howToButton) howToButton.onClick.AddListener(() => ShowHowTo(false));
        if (howToReadyButton) howToReadyButton.onClick.AddListener(CloseHowTo);
        if (howToDontShowButton) howToDontShowButton.onClick.AddListener(() => SetDontShowHowTo(!dontShowHowTo));
        SetDontShowHowTo(PlayerPrefs.GetInt(HowToKey, 0) == 1);
        if (howToPanel) howToPanel.SetActive(false);

        if (AutoStartNextLoad) { AutoStartNextLoad = false; Play(skipHowTo: true); }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (!GameStarted && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
        {
            if (howToPanel && howToPanel.activeSelf) CloseHowTo();   // Added: ENTER = I'M READY
            else Play();
        }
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

    // Added: switches every menu, HUD and game over text between Khmer and English.
    void SetLanguage(Language language)
    {
        Lang.Set(language);
        Tint(khmerLanguageButton,   language == Language.Khmer);
        Tint(englishLanguageButton, language == Language.English);
    }

    // Added: turns all game sound on or off and remembers it.
    void SetSound(bool on)
    {
        AudioListener.volume = on ? 1f : 0f;
        PlayerPrefs.SetInt(SoundKey, on ? 1 : 0);
        if (soundIcon) soundIcon.sprite = UIKit.Icon(on ? "speaker" : "mute");
    }

    void Tint(Button b, bool on)
    {
        if (!b) return;

        // Added (clean layout): menu cards (they have a "Check" badge) get a light gold fill, a gold edge,
        // a gold name and the check mark when picked, instead of turning solid gold.
        var check = b.transform.Find("Check");
        if (check)
        {
            check.gameObject.SetActive(on);
            if (b.image) b.image.color = on ? UIKit.WithAlpha(GameUI.Gold, 0.14f) : new Color(1f, 1f, 1f, 0.04f);
            var edge = b.transform.Find("Outline");
            if (edge && edge.TryGetComponent<Image>(out var edgeImage)) edgeImage.color = on ? GameUI.Gold : UIKit.WithAlpha(GameUI.Cream, 0.2f);
            foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name == "Text") t.color = on ? GameUI.Gold : GameUI.Cream;
                else if (t.name == "Desc") t.color = GameUI.Lilac;
            }
            return;
        }

        if (b.image) b.image.color = on ? selectedColor : normalColor;
        // Changed: the first text is the name, any others are the small line under it.
        var texts = b.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
            texts[i].color = on ? new Color(0.11f, 0.08f, 0.04f) : i == 0 ? GameUI.Cream : GameUI.Lilac;
    }

    void Play() => Play(false);

    void Play(bool skipHowTo)
    {
        if (GameStarted || (howToPanel && howToPanel.activeSelf)) return;

        string n = nameInput ? nameInput.text.Trim().ToUpperInvariant() : "";

        // Added: the player must enter a name before they can play.
        if (nameInput && string.IsNullOrEmpty(n))
        {
            ShowNameError(true);
            return;
        }

        PlayerName = string.IsNullOrEmpty(n) ? "PLAYER" : n;
        if (nameInput) PlayerPrefs.SetString(NameKey, nameInput.text);

        // Added: show How to play first, unless the player ticked "Don't show again"
        if (!skipHowTo && !dontShowHowTo && howToPanel) { ShowHowTo(true); return; }
        Begin();
    }

    void Begin()
    {
        GameStarted = true;
        Time.timeScale = 1f;
        if (menuPanel) menuPanel.SetActive(false);
        foreach (var go in showOnPlay) if (go) go.SetActive(true);

        OnPlay?.Invoke(SelectedDifficulty, PlayerName);
    }

    // Added: How to play. startGame = opened by PLAY, so I'M READY starts the game; from "?" it just closes.
    void ShowHowTo(bool startGame)
    {
        if (!howToPanel || GameStarted) return;
        startAfterHowTo = startGame;
        howToPanel.SetActive(true);
    }

    void CloseHowTo()
    {
        if (!howToPanel || !howToPanel.activeSelf) return;
        howToPanel.SetActive(false);
        if (startAfterHowTo) Begin();
    }

    void SetDontShowHowTo(bool hide)
    {
        dontShowHowTo = hide;
        PlayerPrefs.SetInt(HowToKey, hide ? 1 : 0);
        if (howToDontShowMark) howToDontShowMark.SetActive(hide);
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
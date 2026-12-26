using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UIKit;

/// Builds all UI by code when the scene starts and wires it to StartMenu and GameUI:
/// start menu, gameplay HUD, word plates, typing box, pause panel, game-over panel.
/// Put this on any empty GameObject (UIManager). Layout is in 1280 x 720 reference pixels.
/// Needs TMP Essentials: Window > TextMeshPro > Import TMP Essential Resources.
///
/// Changed (redesign, 2026-12-25): carved sandstone frames on jungle-green panels, small HUD cards,
/// and every label is its own text so it can switch to Khmer (see Lang.cs and ui_text.txt).
/// Changed (clean layout, 2026-12-25): start menu and HUD follow the "Kun Lbokator game UI" design boards.
public class UIBuilder : MonoBehaviour
{
    [Tooltip("Main font asset. Empty = Kantumruy Pro from Resources/KunFonts.")]
    public TMP_FontAsset font;
    [Tooltip("Small labels. Empty = main font.")]
    public TMP_FontAsset labelFont;
    public string title = "KUN LBOKATOR";
    public string subtitle = "SPIRIT OF ANGKOR";
    public bool freezeUntilPlay = true;
    [Tooltip("Extra objects to show only after PLAY. The HUD is added automatically.")]
    public GameObject[] showOnPlay;
    [Tooltip("Empty = the object tagged Player.")]
    public Transform player;

    static readonly Color Gold = GameUI.Gold, Cream = GameUI.Cream, Muted = GameUI.Lilac, Sand = GameUI.Border,
        Laterite = GameUI.Hex("#6E2A18"), Jade = GameUI.Hex("#6DBE6A"), Danger = GameUI.Hex("#D9583B"),
        Track = GameUI.Hex("#FFFFFF", 0.1f), Card = GameUI.Hex("#FFFFFF", 0.05f), Line = GameUI.Hex("#F5E9CF", 0.22f);

    TMP_FontAsset f, lf, tf;   // body, labels, big titles

    void Awake() => Build();

    void Build()
    {
        // Kantumruy Pro for all text.
        f = font ? font : LoadFont("KantumruyPro-Regular", "KantumruyPro-Bold");
        if (!f) f = ResolveFont();
        lf = labelFont ? labelFont : f;
        tf = f;   // one font everywhere, titles included
        EnsureEventSystem();

        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        // Expand: the whole 1280x720 layout always fits; wider or taller screens just show more background.
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var root = canvasGO.transform;

        var ui = canvasGO.AddComponent<GameUI>();
        ui.font = f;
        ui.player = player;
        BuildHUD(root, ui);
        BuildPause(root, ui);
        BuildGameOver(root, ui);
        var menu = BuildMenu(root, canvasGO);
        var howTo = BuildHowTo(root);   // Added: How to play, on top of the menu

        // StartMenu goes on the Canvas so it stays active when the menu panel is hidden.
        var sm = canvasGO.AddComponent<StartMenu>();
        sm.freezeUntilPlay = freezeUntilPlay;
        var list = new System.Collections.Generic.List<GameObject>(showOnPlay ?? new GameObject[0]) { ui.hud };
        sm.showOnPlay = list.ToArray();
        sm.menuPanel = menu.panel;
        sm.playButton = menu.play;
        sm.apprenticeButton = menu.modes[0];
        sm.warriorButton = menu.modes[1];
        sm.grandmasterButton = menu.modes[2];
        sm.nameInput = menu.input;
        sm.bestScoreText = menu.best;
        sm.nameErrorText = menu.nameError;
        sm.englishTypingButton = menu.englishTyping;
        sm.khmerTypingButton = menu.khmerTyping;
        sm.khmerKeyboardHint = menu.keyboardHint;
        sm.khmerLanguageButton = menu.khmerLanguage;     // Added: interface language
        sm.englishLanguageButton = menu.englishLanguage; // Added
        sm.soundButton = menu.sound;                     // Added: sound on / off
        sm.soundIcon = menu.soundIcon;
        sm.howToButton = menu.howTo;                     // Added: How to play
        sm.howToPanel = howTo.panel;
        sm.howToReadyButton = howTo.ready;
        sm.howToDontShowButton = howTo.dontShow;
        sm.howToDontShowMark = howTo.dontShowMark;
        sm.selectedColor = Gold;
        sm.normalColor = ButtonFill;
    }

    // ---------------- start menu ----------------
    // Changed (clean layout, 2026-12-25): title and a numbered form on a dark left side, small chips top right
    // (best score, language, sound), Kun on the right and a fact box in the bottom right.
    struct Menu
    {
        public GameObject panel; public Button play; public Button[] modes; public TMP_InputField input; public TMP_Text best, nameError;
        public Button englishTyping, khmerTyping, khmerLanguage, englishLanguage, sound, howTo; public Image soundIcon; public TMP_Text keyboardHint;
    }

    Menu BuildMenu(Transform root, GameObject canvasGO)
    {
        var m = new Menu { modes = new Button[3] };
        var panel = Img("MenuPanel", root, Center, Vector2.zero, Vector2.zero, Color.clear);
        Stretch(panel.rectTransform);
        panel.raycastTarget = true;   // blocks clicks on the game behind
        m.panel = panel.gameObject;
        var p = panel.transform;

        // dark left side that fades out to the right, and a soft shade along the bottom
        var left = Img("LeftShade", p, TL, Vector2.zero, new Vector2(690, 0), GameUI.Hex("#080D08", 0.8f)).rectTransform;
        left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(0, 1); left.pivot = new Vector2(0, 0.5f);
        var fade = Gradient("LeftFade", p, new Vector2(690, 0), new Vector2(200, 0), GameUI.Hex("#080D08", 0.8f), Color.clear, true);
        fade.anchorMin = new Vector2(0, 0); fade.anchorMax = new Vector2(0, 1); fade.pivot = new Vector2(0, 0.5f);
        var bottom = Gradient("BottomFade", p, Vector2.zero, new Vector2(0, 120), GameUI.Hex("#080D08", 0.7f), Color.clear, false);
        bottom.anchorMin = new Vector2(0, 0); bottom.anchorMax = new Vector2(1, 0); bottom.pivot = new Vector2(0.5f, 0);

        MenuKun(p);

        // title: Khmer name, KUN / LBOKATOR, krama strip + SPIRIT OF ANGKOR
        var khmerTitle = Lang.Picture("title");
        if (khmerTitle)
        {
            var raw = Node("KhmerTitle", p, TL, new Vector2(64, -32), new Vector2(khmerTitle.width * 24f / khmerTitle.height, 24)).gameObject.AddComponent<RawImage>();
            raw.texture = khmerTitle;
            raw.color = Sand;
            raw.raycastTarget = false;
        }
        var lines = title.Split(' ');
        for (int i = 0; i < lines.Length && i < 2; i++)
            TitleLeft(p, new Vector2(64, -60 - i * 62), new Vector2(600, 70), lines[i], 64, Gold, Laterite);
        var sub = Txt(lf, "Subtitle", p, TL, new Vector2(64, -193),   // Changed (2026-12-25): no krama strip before it
            new Vector2(480, 22), subtitle, 16, Cream, TextAlignmentOptions.Left, true);
        sub.characterSpacing = 12;
        sub.wordSpacing = 40;

        // the form: 1 name, 2 path, 3 typing words
        var box = Framed("MenuBox", p, TL, new Vector2(64, -232), new Vector2(560, 372), Sand);
        Step(box, 20, "1", "PLAYER NAME");
        m.nameError = Txt(lf, "NameError", box, TL, new Vector2(238, -22), new Vector2(300, 16),
            "PLEASE ENTER YOUR NAME TO PLAY", 11, Danger, TextAlignmentOptions.Right, true);
        m.input = MakeInput(box, new Vector2(22, -46), new Vector2(516, 46));

        Step(box, 110, "2", "CHOOSE YOUR PATH");
        string[] names = { "APPRENTICE", "WARRIOR", "GRANDMASTER" };
        string[] descs = { "Slow · short words", "Normal · mixed words", "Fast · long phrases" };
        for (int i = 0; i < 3; i++)
            m.modes[i] = PathCard(box, names[i] + "Button", new Vector2(22 + i * 175, -136), new Vector2(166, 86), names[i], descs[i], i + 1);

        Step(box, 240, "3", "TYPING PRACTICE");
        m.englishTyping = TypingCard(box, "EnglishTypingButton", new Vector2(22, -266), "Aa", "ENGLISH", "Latin letters A-Z");
        m.khmerTyping = TypingCard(box, "KhmerTypingButton", new Vector2(285, -266), "ក", "KHMER", "Khmer keyboard");
        m.keyboardHint = Txt(lf, "KeyboardHint", box, TL, new Vector2(22, -338), new Vector2(516, 16),
            "Switch your keyboard to Khmer (Shift + Alt) before you play.", 11, Gold, TextAlignmentOptions.Left, true);

        m.play = Btn(f, "PlayButton", p, TL, new Vector2(64, -620), new Vector2(560, 60), "PLAY", true, 24, "ENTER");
        m.play.GetComponentInChildren<TextMeshProUGUI>().characterSpacing = 12;

        // top right: highest score, language (ខ្មែរ is always shown in Khmer), sound
        var bestChip = Chip(p, "BestChip", new Vector2(-248, -28), new Vector2(180, 52));
        Txt(lf, "HighScoreLabel", bestChip, TL, new Vector2(16, -9), new Vector2(150, 14), "HIGHEST SCORE", 10, Muted, TextAlignmentOptions.Left, true).characterSpacing = 4;
        m.best = Txt(f, "BestScore", bestChip, TL, new Vector2(16, -22), new Vector2(150, 24), "000000", 20, Gold, TextAlignmentOptions.Left, true);
        var langChip = Chip(p, "LanguageChip", new Vector2(-96, -28), new Vector2(140, 52));
        m.khmerLanguage = Btn(f, "KhmerLanguageButton", langChip, ML, new Vector2(4, 0), new Vector2(64, 44), "ខ្មែរ", false, 15);
        m.englishLanguage = Btn(f, "EnglishLanguageButton", langChip, ML, new Vector2(72, 0), new Vector2(64, 44), "EN", false, 15);
        m.sound = Btn(f, "SoundButton", p, TR, new Vector2(-32, -28), new Vector2(52, 52), "", false);
        m.soundIcon = Img("Icon", m.sound.transform, Center, Vector2.zero, new Vector2(28, 28), Cream);
        m.soundIcon.sprite = Icon("speaker");
        // Added: "?" opens How to play at any time
        m.howTo = Btn(f, "HowToButton", p, TR, new Vector2(-440, -28), new Vector2(52, 52), "?", false, 24);

        MenuFact(p);
        return m;
    }

    // ---------------- gameplay HUD ----------------
    // Changed (clean layout, 2026-12-25): no boxes. HP, score and wave sit on a soft dark band at the top,
    // the Krama Fury bar and typing stats on a band at the bottom. Combo is a chip under the score
    // and the player name is a small tag over Kun.
    void BuildHUD(Transform root, GameUI ui)
    {
        var hud = Node("HUD", root, Center, Vector2.zero, Vector2.zero);
        Stretch(hud);
        ui.hud = hud.gameObject;

        var top = Gradient("TopShade", hud, Vector2.zero, new Vector2(0, 130), Color.clear, GameUI.Hex("#080D08", 0.72f), false);
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
        var bottom = Gradient("BottomShade", hud, Vector2.zero, new Vector2(0, 110), GameUI.Hex("#080D08", 0.72f), Color.clear, false);
        bottom.anchorMin = new Vector2(0, 0); bottom.anchorMax = new Vector2(1, 0); bottom.pivot = new Vector2(0.5f, 0);

        // layers that follow characters on screen (anchored at the canvas centre)
        ui.plateLayer = Node("WordPlates", hud, Center, Vector2.zero, Vector2.zero); Stretch(ui.plateLayer);
        ui.popupLayer = Node("Popups", hud, Center, Vector2.zero, Vector2.zero); Stretch(ui.popupLayer);
        foreach (var layer in new[] { ui.plateLayer, ui.popupLayer }) { layer.anchorMin = layer.anchorMax = Center; layer.sizeDelta = Vector2.zero; }

        // name tag over Kun's head: green dot + name (GameUI sizes and moves it)
        var tag = Round(Img("NameTag", hud, Center, Vector2.zero, new Vector2(120, 24), GameUI.Hex("#080D08", 0.85f)), 10);
        tag.rectTransform.pivot = new Vector2(0.5f, 0f);
        Inset(Ring(Img("Outline", tag.transform, Center, Vector2.zero, Vector2.zero, WithAlpha(Gold, 0.5f)), 10).rectTransform, 0);
        var dot = Img("Dot", tag.transform, ML, new Vector2(10, 0), new Vector2(8, 8), Jade);
        dot.sprite = Icon("dot");
        ui.playerNameText = Txt(f, "PlayerName", tag.transform, ML, new Vector2(22, 0), new Vector2(200, 20), "PLAYER", 13, Cream, TextAlignmentOptions.Left, true);
        ui.playerNameText.characterSpacing = 4;
        ui.nameTag = tag.rectTransform;

        ui.typingBox = Framed("TypingBox", hud, Center, Vector2.zero, new Vector2(220, 52), Gold);
        ui.typingBox.pivot = new Vector2(0.5f, 1f);
        ui.typingText = Txt(f, "TypingText", ui.typingBox, Center, Vector2.zero, Vector2.zero, "", 28, Cream, TextAlignmentOptions.Center, true);
        Stretch(ui.typingText.rectTransform);
        ui.typingText.characterSpacing = 4;
        ui.typingText.enableAutoSizing = true;
        ui.typingText.fontSizeMin = 12;
        ui.typingText.fontSizeMax = 28;
        ui.typingText.margin = new Vector4(10, 0, 10, 0);

        // HP (top left)
        var heart = Img("Heart", hud, TL, new Vector2(28, -26), new Vector2(26, 24), Danger);
        heart.sprite = Icon("heart");
        Txt(lf, "HPLabel", hud, TL, new Vector2(66, -22), new Vector2(120, 16), "HP", 12, Muted, TextAlignmentOptions.Left, true).characterSpacing = 4;
        ui.hpText = Txt(lf, "HPValue", hud, TL, new Vector2(216, -22), new Vector2(120, 16), "100 / 100", 12, Cream, TextAlignmentOptions.Right, true);
        ui.hpFill = Bar(hud, new Vector2(66, -42), new Vector2(270, 12), Jade);

        // score (top centre), multiplier chip beside it, combo chip under it
        Txt(lf, "ScoreLabel", hud, TC, new Vector2(0, -14), new Vector2(200, 14), "SCORE", 12, Muted, TextAlignmentOptions.Center, true).characterSpacing = 6;
        ui.scoreText = Txt(f, "Score", hud, TC, new Vector2(-22, -28), new Vector2(200, 44), "000000", 36, Gold, TextAlignmentOptions.Center, true);
        var chip = Round(Img("MultiplierChip", hud, TC, new Vector2(84, -38), new Vector2(44, 26), Gold), 8);
        ui.multiplierText = Txt(f, "Multiplier", chip.transform, Center, Vector2.zero, new Vector2(44, 26), "×1", 14, DarkText, TextAlignmentOptions.Center, true);
        var combo = Round(Img("ComboChip", hud, TC, new Vector2(0, -80), new Vector2(150, 32), GameUI.Hex("#080D08", 0.85f)), 12);
        Inset(Ring(Img("Outline", combo.transform, Center, Vector2.zero, Vector2.zero, Sand), 12).rectTransform, 0);
        // Changed (2026-12-25): number + label are centred together in the chip by GameUI.CenterPair
        ui.comboText = Txt(f, "ComboText", combo.transform, ML, new Vector2(14, 0), new Vector2(56, 26), "0", 20, Gold, TextAlignmentOptions.Left, true);
        ui.comboLabel = Txt(lf, "ComboLabel", combo.transform, ML, new Vector2(78, 0), new Vector2(64, 18), "COMBO", 11, Cream, TextAlignmentOptions.Left, true);
        ui.comboLabel.characterSpacing = 6;
        ui.comboChip = combo.gameObject;

        // wave + enemies left (top right) and pause
        // Changed (2026-12-25): "WAVE 2" sits close together (GameUI moves the label next to the number),
        // and the enemies left count is a gold number in its own chip so it is easy to spot.
        ui.waveLabel = Txt(f, "WaveLabel", hud, TR, new Vector2(-112, -26), new Vector2(110, 26), "WAVE", 20, Cream, TextAlignmentOptions.Right, true);
        ui.waveLabel.characterSpacing = 6;
        ui.waveText = Txt(f, "Wave", hud, TR, new Vector2(-96, -24), new Vector2(40, 28), "1", 24, Cream, TextAlignmentOptions.Right, true);
        var foes = Round(Img("EnemiesLeftChip", hud, TR, new Vector2(-84, -58), new Vector2(150, 30), GameUI.Hex("#080D08", 0.85f)), 12);
        Inset(Ring(Img("Outline", foes.transform, Center, Vector2.zero, Vector2.zero, Sand), 12).rectTransform, 0);
        ui.enemiesLeftText = Txt(f, "EnemiesLeft", foes.transform, ML, new Vector2(12, 0), new Vector2(40, 26), "0", 20, Gold, TextAlignmentOptions.Left, true);
        ui.enemiesLeftLabel = Txt(lf, "EnemiesLeftLabel", foes.transform, ML, new Vector2(56, 0), new Vector2(90, 18), "ENEMIES LEFT", 11, Cream, TextAlignmentOptions.Left, true);
        ui.pauseButton = Btn(f, "PauseButton", hud, TR, new Vector2(-24, -24), new Vector2(48, 48), "II", false, 18);

        // Krama Fury bar (bottom centre, clear of the typing box under Kun)
        // Changed (2026-12-25): a bit shorter and thinner; the % sits right after the label (GameUI.SetFury)
        var fury = Node("FuryGauge", hud, BC, new Vector2(120, 22), new Vector2(420, 32));
        ui.furyLabel = Txt(lf, "FuryLabel", fury, TL, Vector2.zero, new Vector2(120, 16), "KRAMA FURY", 12, Gold, TextAlignmentOptions.Left, true);
        ui.furyLabel.characterSpacing = 4;
        ui.furyText = Txt(f, "FuryPercent", fury, TL, new Vector2(124, 0), new Vector2(50, 16), "0%", 12, Cream, TextAlignmentOptions.Left, true);
        ui.furyPrompt = Txt(lf, "FuryPrompt", fury, TR, Vector2.zero, new Vector2(240, 16), "Press ENTER at 100%", 11, Muted, TextAlignmentOptions.Right, true);
        ui.furyFill = Bar(fury, Vector2.zero, new Vector2(420, 11), Color.white, BL);
        ui.furyFill.sprite = KramaBar;
        ui.furyFill.type = Image.Type.Filled;
        ui.furyFrame = Ring(Img("FuryOutline", ui.furyFill.transform.parent, Center, Vector2.zero, Vector2.zero, Sand), 6);
        Inset(ui.furyFrame.rectTransform, 0);

        // typing stats (bottom right)
        Txt(lf, "WPMLabel", hud, BR, new Vector2(-186, 26), new Vector2(70, 16), "WPM", 11, Muted, TextAlignmentOptions.Right, true);
        ui.wpmText = Txt(f, "WPM", hud, BR, new Vector2(-146, 24), new Vector2(36, 20), "0", 15, Cream, TextAlignmentOptions.Right, true);
        Txt(lf, "AccLabel", hud, BR, new Vector2(-80, 26), new Vector2(60, 16), "ACC", 11, Muted, TextAlignmentOptions.Right, true);
        ui.accText = Txt(f, "Acc", hud, BR, new Vector2(-24, 24), new Vector2(52, 20), "100%", 15, Cream, TextAlignmentOptions.Right, true);
    }

    // ---------------- pause ----------------
    void BuildPause(Transform root, GameUI ui)
    {
        var dim = Img("PausePanel", root, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#0A100A", 0.72f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        var box = Framed("PauseBox", dim.transform, Center, Vector2.zero, new Vector2(420, 420), Sand);
        Title(box, new Vector2(0, -24), new Vector2(400, 76), "PAUSED", 60, Gold, Laterite);
        KbachDivider(box, new Vector2(0, -112), 240);   // Changed (2026-12-25): Khmer lotus divider instead of the krama strip
        ui.pauseWaveText = Stat(box, -140, "WAVE", "1");
        ui.pauseScoreText = Stat(box, 0, "SCORE", "000000");
        ui.pauseComboText = Stat(box, 140, "COMBO", "0");
        ui.resumeButton = Btn(f, "ResumeButton", box, TC, new Vector2(0, -206), new Vector2(340, 56), "RESUME", true, 20, "ESC");
        ui.restartButton = Btn(f, "RestartButton", box, TC, new Vector2(0, -274), new Vector2(340, 56), "RESTART", false, 20, "R");
        ui.pauseMenuButton = Btn(f, "MainMenuButton", box, TC, new Vector2(0, -342), new Vector2(340, 56), "MAIN MENU", false, 20, "M");
        ui.pausePanel = dim.gameObject;
        ui.pausePanel.SetActive(false);
    }

    // ---------------- game over ----------------
    void BuildGameOver(Transform root, GameUI ui)
    {
        var dim = Img("GameOverPanel", root, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#1E0A06", 0.8f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        var p = dim.transform;
        var fallen = Txt(lf, "TopLabel", p, TC, new Vector2(0, -90), new Vector2(800, 22), "THE TEMPLE HAS FALLEN", 16, Cream, TextAlignmentOptions.Center, true);
        fallen.characterSpacing = 12;
        fallen.wordSpacing = 60;
        Title(p, new Vector2(0, -112), new Vector2(900, 104), "DEFEATED", 84, Danger, GameUI.Hex("#3A0B10"));
        KbachDivider(p, new Vector2(0, -218), 300);   // Added (2026-12-25). Changed (2026-12-26): 4 px higher
        Txt(f, "Reason", p, TC, new Vector2(0, -230), new Vector2(900, 26), "The Yaksha horde broke through the temple gate.", 18, Cream);

        // Changed (2026-12-26): 14 px lower, so the panel's lotus crest no longer touches the line above it
        var box = Framed("ResultsPanel", p, TC, new Vector2(0, -290), new Vector2(900, 210), Sand);
        Txt(lf, "FinalScoreLabel", box, TL, new Vector2(30, -26), new Vector2(260, 16), "FINAL SCORE", 13, Muted, TextAlignmentOptions.Left, true);
        ui.goScore = Txt(f, "FinalScore", box, TL, new Vector2(30, -44), new Vector2(280, 64), "000000", 56, Gold, TextAlignmentOptions.Left, true);
        var badge = Round(Img("NewBestBadge", box, TL, new Vector2(30, -118), new Vector2(130, 28), Gold), 8);
        Txt(lf, "Text", badge.transform, Center, Vector2.zero, new Vector2(122, 22), "NEW BEST!", 13, DarkText, TextAlignmentOptions.Center, true);
        ui.goNewBest = badge.gameObject;
        var bestRow = Node("BestRow", box, TL, new Vector2(30, -118), new Vector2(280, 28));
        Txt(lf, "BestLabel", bestRow, ML, Vector2.zero, new Vector2(90, 18), "BEST", 13, Muted, TextAlignmentOptions.Left, true);
        ui.goBest = Txt(f, "Best", bestRow, ML, new Vector2(90, 0), new Vector2(160, 22), "000000", 17, Cream, TextAlignmentOptions.Left, true);
        ui.goBestRow = bestRow.gameObject;
        // Changed (2026-12-25): the path lines up with the best score above it (x = 120); long names shrink to fit
        ui.goPlayer = Txt(f, "PlayerName", box, TL, new Vector2(30, -158), new Vector2(84, 24), "", 18, Cream, TextAlignmentOptions.Left, true);
        ui.goPlayer.enableAutoSizing = true;
        ui.goPlayer.fontSizeMin = 10;
        ui.goPlayer.fontSizeMax = 18;
        ui.goDifficulty = Txt(f, "Difficulty", box, TL, new Vector2(120, -158), new Vector2(190, 24), "", 16, Gold, TextAlignmentOptions.Left, true);

        string[] labels = { "WPM", "ACCURACY", "MAX COMBO", "WAVES CLEARED", "ENEMIES DEFEATED", "TVEAR 12 USED" };
        ui.goStats = new TMP_Text[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var card = Round(Img("Stat_" + labels[i].Replace(" ", ""), box, TL, new Vector2(330 + (i % 3) * 184, -24 - (i / 3) * 84), new Vector2(172, 74), Card), 12);
            Inset(Ring(Img("Outline", card.transform, Center, Vector2.zero, Vector2.zero, Line), 12).rectTransform, 0);
            Txt(lf, "Label", card.transform, TL, new Vector2(14, -10), new Vector2(148, 16), labels[i], 11, Muted, TextAlignmentOptions.Left, true);
            ui.goStats[i] = Txt(f, "Value", card.transform, TL, new Vector2(14, -28), new Vector2(148, 36), "0", 28, Cream, TextAlignmentOptions.Left, true);
        }
        ui.fightAgainButton = Btn(f, "FightAgainButton", p, TC, new Vector2(-160, -522), new Vector2(300, 60), "FIGHT AGAIN", true, 20, "ENTER");
        ui.gameOverMenuButton = Btn(f, "MainMenuButton", p, TC, new Vector2(160, -522), new Vector2(300, 60), "MAIN MENU", false, 20, "ESC");
        Fact(p, -610);   // Changed (2026-12-26): moved down with the panel and buttons
        ui.gameOverPanel = dim.gameObject;
        ui.gameOverPanel.SetActive(false);
    }

    // ---------------- how to play ----------------
    // Added (2026-12-25): the How to play board from the design canvas. Shown before a game until the player
    // ticks "Don't show again", and from the "?" button on the menu. StartMenu opens and closes it.
    struct HowTo { public GameObject panel, dontShowMark; public Button ready, dontShow; }

    HowTo BuildHowTo(Transform root)
    {
        var h = new HowTo();
        var dim = Img("HowToPanel", root, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#0A100A", 0.72f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        h.panel = dim.gameObject;
        var box = Framed("HowToBox", dim.transform, Center, Vector2.zero, new Vector2(1060, 528), Sand);
        Title(box, new Vector2(0, -24), new Vector2(900, 64), "HOW TO PLAY", 42, Gold, Laterite);
        KbachDivider(box, new Vector2(0, -104), 240);   // Changed (2026-12-25): Khmer lotus divider instead of the krama strip

        // Changed (v3, Thida): three parts, one short line each, big text.
        string[] heads = { "Type to strike", "Keep your combo", "Unleash Krama Fury" };
        string[] bodies =
        {
            "Type the word above an enemy to hit it.",
            "No mistakes = up to x4 points. Don't let enemies reach Kun.",
            "Bar full? Press ENTER to clear the screen.",
        };
        for (int i = 0; i < 3; i++)
        {
            var card = Round(Img("Card" + (i + 1), box, TL, new Vector2(30 + i * 340, -130), new Vector2(320, 262), new Color(1f, 1f, 1f, 0.05f)), 12).transform;
            Inset(Ring(Img("Outline", card, Center, Vector2.zero, Vector2.zero, WithAlpha(Cream, 0.18f)), 12).rectTransform, 0);
            var dot = Img("Number", card, TC, new Vector2(0, -18), new Vector2(38, 38), Gold);
            dot.sprite = Icon("dot");
            Txt(f, "Text", dot.transform, Center, Vector2.zero, new Vector2(38, 38), (i + 1).ToString(), 19, DarkText, TextAlignmentOptions.Center, true);
            HowToDemo(card, i);
            Txt(f, "Heading", card, TC, new Vector2(0, -150), new Vector2(300, 34), heads[i], 20, Cream, TextAlignmentOptions.Center, true);
            var body = Txt(f, "Body", card, TC, new Vector2(0, -192), new Vector2(286, 84), bodies[i], 16, Muted, TextAlignmentOptions.Top);
            body.textWrappingMode = TextWrappingModes.Normal;
        }

        Txt(f, "Tips", box, TC, new Vector2(0, -404), new Vector2(940, 30), "ESC = Pause Game", 14, Gold, TextAlignmentOptions.Center);

        // "Don't show again" check box, and the I'M READY button (ENTER works too)
        h.dontShow = Btn(f, "DontShowButton", box, TC, new Vector2(-170, -452), new Vector2(250, 52), "Don't show again", false, 15);
        var label = h.dontShow.GetComponentInChildren<TextMeshProUGUI>();
        Place(label.rectTransform, ML, new Vector2(48, 0), new Vector2(194, 44));
        label.alignment = TextAlignmentOptions.Left;
        var tick = Ring(Img("Box", h.dontShow.transform, ML, new Vector2(14, 0), new Vector2(24, 24), Sand), 5);
        var mark = Img("Mark", tick.transform, Center, Vector2.zero, new Vector2(18, 18), Gold);
        mark.sprite = Icon("check");
        h.dontShowMark = mark.gameObject;
        h.dontShowMark.SetActive(false);
        h.ready = Btn(f, "ReadyButton", box, TC, new Vector2(150, -448), new Vector2(320, 60), "I'M READY", true, 20, "ENTER");

        h.panel.SetActive(false);
        return h;
    }

    /// Added: the small picture under the number of each How to play card.
    void HowToDemo(Transform card, int i)
    {
        if (i == 0)   // a word plate with the first letters typed
        {
            var plate = Round(Img("Plate", card, TC, new Vector2(0, -72), new Vector2(140, 52), GameUI.Hex("#121A13")), 10);
            Inset(Ring(Img("Outline", plate.transform, Center, Vector2.zero, Vector2.zero, Sand), 10).rectTransform, 0);
            Txt(f, "Word", plate.transform, Center, Vector2.zero, new Vector2(140, 52), "<color=#E8B95A>NA</color>GA", 26, Cream, TextAlignmentOptions.Center, true).characterSpacing = 2;
        }
        else if (i == 1)   // the combo count
        {
            Txt(f, "ComboValue", card, TC, new Vector2(0, -73), new Vector2(140, 50), "x4", 44, Gold, TextAlignmentOptions.Center, true);
        }
        else   // a full fury bar
        {
            // Changed (2026-12-25): drawn like the gameplay Krama Fury bar (rounded track, krama fill, sand outline)
            var fill = Bar(card, new Vector2(0, -92), new Vector2(200, 14), Color.white, TC);
            fill.sprite = KramaBar;
            fill.type = Image.Type.Filled;
            fill.fillAmount = 1f;
            Inset(Ring(Img("Outline", fill.transform.parent, Center, Vector2.zero, Vector2.zero, Sand), 6).rectTransform, 0);
        }
    }

    // ---------------- helpers ----------------
    /// Added: a numbered step on the start menu form: gold circle with the number, then a small grey label.
    void Step(Transform box, float y, string number, string text)
    {
        var dot = Img("Step" + number, box, TL, new Vector2(22, -y), new Vector2(20, 20), Gold);
        dot.sprite = Icon("dot");
        Txt(f, "Number", dot.transform, Center, Vector2.zero, new Vector2(20, 20), number, 11, DarkText, TextAlignmentOptions.Center, true);
        Txt(lf, text.Replace(" ", "") + "Label", box, TL, new Vector2(50, -y - 2), new Vector2(300, 16), text, 12, Muted, TextAlignmentOptions.Left, true).characterSpacing = 4;
    }

    /// Added: a difficulty card: 1-3 gold diamonds, the name and a short line. StartMenu.Tint shows which is picked.
    Button PathCard(Transform parent, string name, Vector2 pos, Vector2 size, string title, string note, int level)
    {
        var b = MenuCard(parent, name, pos, size, title, 17);
        Place(b.GetComponentInChildren<TextMeshProUGUI>().rectTransform, TC, new Vector2(0, -30), new Vector2(size.x - 12, 22));
        for (int i = 0; i < 3; i++)
        {
            var pip = Img("Pip", b.transform, TC, new Vector2((i - 1) * 13, -16), new Vector2(8, 8), i < level ? Gold : WithAlpha(Cream, 0.2f));
            pip.rectTransform.pivot = Center;
            pip.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
        }
        Txt(f, "Desc", b.transform, TC, new Vector2(0, -56), new Vector2(size.x - 12, 16), note, 12, Muted, TextAlignmentOptions.Center, true);
        return b;
    }

    /// Added: a typing words card: a small glyph box, the name and a short line under it.
    Button TypingCard(Transform parent, string name, Vector2 pos, string glyph, string title, string note)
    {
        var b = MenuCard(parent, name, pos, new Vector2(253, 64), title, 16);
        var t = b.GetComponentInChildren<TextMeshProUGUI>();
        Place(t.rectTransform, ML, new Vector2(64, 9), new Vector2(175, 20));
        t.alignment = TextAlignmentOptions.Left;
        Txt(f, "Desc", b.transform, ML, new Vector2(64, -10), new Vector2(175, 16), note, 12, Muted, TextAlignmentOptions.Left, true);
        var gbox = Round(Img("GlyphBox", b.transform, ML, new Vector2(12, 0), new Vector2(40, 40), GameUI.Hex("#000000", 0.35f)), 10);
        Inset(Ring(Img("Outline", gbox.transform, Center, Vector2.zero, Vector2.zero, WithAlpha(Sand, 0.5f)), 10).rectTransform, 0);
        Txt(f, "Glyph", gbox.transform, Center, Vector2.zero, new Vector2(40, 40), glyph, 20, Gold, TextAlignmentOptions.Center, true);
        return b;
    }

    /// Added: the shared part of the menu cards: a button with a "Check" badge in the top right corner.
    Button MenuCard(Transform parent, string name, Vector2 pos, Vector2 size, string title, float fontSize)
    {
        var b = Btn(f, name, parent, TL, pos, size, title, false, fontSize);
        var check = Img("Check", b.transform, TR, new Vector2(8, 8), new Vector2(22, 22), Gold);
        check.sprite = Icon("dot");
        Img("Mark", check.transform, Center, Vector2.zero, new Vector2(12, 12), DarkText).sprite = Icon("check");
        return b;
    }

    /// Added: a small dark rounded box with a sandstone line, for the top right of the menu.
    RectTransform Chip(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var chip = Round(Img(name, parent, TR, pos, size, GameUI.Hex("#121A13", 0.9f)), 12);
        Inset(Ring(Img("Outline", chip.transform, Center, Vector2.zero, Vector2.zero, Sand), 12).rectTransform, 0);
        return chip.rectTransform;
    }

    /// Added: a small picture of Kun on the right of the menu, taken from the player's own sprite
    /// and trimmed to the figure. Nothing is shown if there is no player sprite.
    void MenuKun(Transform parent)
    {
        var who = player ? player : GameObject.FindWithTag("Player")?.transform;
        var sr = who ? who.GetComponentInChildren<SpriteRenderer>() : null;
        var sprite = sr ? sr.sprite : null;
        if (!sprite || !sprite.texture) return;

        Rect r = sprite.packed ? sprite.textureRect : sprite.rect;
        if (!sprite.packed && sprite.vertices.Length > 0)
        {
            // the sprite mesh hugs the figure, so its corners give the figure's box inside the frame
            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            foreach (var v in sprite.vertices) { var px = sprite.pivot + v * sprite.pixelsPerUnit; lo = Vector2.Min(lo, px); hi = Vector2.Max(hi, px); }
            lo = Vector2.Max(lo, Vector2.zero); hi = Vector2.Min(hi, sprite.rect.size);
            if (hi.x - lo.x > 4 && hi.y - lo.y > 4) r = new Rect(sprite.rect.position + lo, hi - lo);
        }
        float h = 170f, w = Mathf.Min(420f, h * r.width / r.height);
        h = w * r.height / r.width;
        var raw = Node("Kun", parent, BL, new Vector2(990 - w / 2, 112), new Vector2(w, h)).gameObject.AddComponent<RawImage>();
        raw.texture = sprite.texture;
        var t = new Vector2(sprite.texture.width, sprite.texture.height);
        raw.uvRect = sr.flipX ? new Rect((r.x + r.width) / t.x, r.y / t.y, -r.width / t.x, r.height / t.y)
                              : new Rect(r.x / t.x, r.y / t.y, r.width / t.x, r.height / t.y);
        raw.raycastTarget = false;
    }

    /// Added: the "Did you know?" box in the bottom right of the start menu.
    void MenuFact(Transform parent)
    {
        var box = Round(Img("FactBox", parent, BR, new Vector2(-32, 26), new Vector2(508, 72), GameUI.Hex("#121A13", 0.88f)), 12);
        Inset(Ring(Img("Outline", box.transform, Center, Vector2.zero, Vector2.zero, WithAlpha(Sand, 0.5f)), 12).rectTransform, 0);
        Txt(f, "DidYouKnow", box.transform, TL, new Vector2(16, -10), new Vector2(470, 16), "Did you know?", 13, Gold, TextAlignmentOptions.Left, true);
        var fact = Txt(f, "Fact", box.transform, TL, new Vector2(16, -28), new Vector2(476, 38), LoreFacts.English[LoreFacts.RandomIndex()], 12, Cream, TextAlignmentOptions.TopLeft);
        fact.textWrappingMode = TextWrappingModes.Normal;
    }

    /// Added: moves a RectTransform to a new anchor, position and size.
    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// Added: a left-aligned big title with a drop shadow (for the start menu).
    void TitleLeft(Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, Color color, Color shadow)
    {
        Txt(tf, "TitleShadow", parent, TL, pos + new Vector2(0, -5), size, text, fontSize, shadow, TextAlignmentOptions.Left, true).characterSpacing = 4;
        Txt(tf, "Title", parent, TL, pos, size, text, fontSize, color, TextAlignmentOptions.Left, true).characterSpacing = 4;
    }

    /// Added (2026-12-25): a thin sand line that fades in from both sides with a gold lotus bud in the middle.
    /// pos is the centre of the divider, relative to the top centre of parent.
    void KbachDivider(Transform parent, Vector2 pos, float width)
    {
        float half = width / 2f - 16f;
        var left = Gradient("DividerLeft", parent, Vector2.zero, new Vector2(half, 2), Color.clear, Sand, true);
        Place(left, TC, pos + new Vector2(-16f - half / 2f, 0), new Vector2(half, 2));
        left.pivot = Center;
        var right = Gradient("DividerRight", parent, Vector2.zero, new Vector2(half, 2), Sand, Color.clear, true);
        Place(right, TC, pos + new Vector2(16f + half / 2f, 0), new Vector2(half, 2));
        right.pivot = Center;
        var bud = Img("Lotus", parent, TC, pos, new Vector2(22, 22), Gold);
        bud.sprite = Icon("lotus");
        bud.rectTransform.pivot = Center;
    }

    /// A rounded bar (track + fill). Returns the fill, which fills from the left.
    Image Bar(Transform parent, Vector2 pos, Vector2 size, Color color, Vector2? anchor = null)
    {
        var track = Round(Img("Bar", parent, anchor ?? TL, pos, size, Track), 6);
        var fill = UIKit.Fill("Fill", track.transform, color);
        Inset(fill.rectTransform, 2);
        return fill;
    }

    /// A label with a value under it, for the pause panel. x = offset from the centre.
    TMP_Text Stat(Transform box, float x, string label, string value)
    {
        Txt(lf, label + "Label", box, TC, new Vector2(x, -134), new Vector2(130, 14), label, 12, Muted, TextAlignmentOptions.Center, true);
        return Txt(f, label + "Value", box, TC, new Vector2(x, -150), new Vector2(130, 28), value, 22, Cream, TextAlignmentOptions.Center, true);
    }

    /// A random Lbokator / Angkor fact (LoreFacts.cs) under a small "Did you know?".
    void Fact(Transform parent, float y)
    {
        Txt(f, "DidYouKnow", parent, TC, new Vector2(0, y), new Vector2(600, 18), "Did you know?", 14, Gold, TextAlignmentOptions.Center, true);
        var fact = Txt(f, "Fact", parent, TC, new Vector2(0, y - 20), new Vector2(1000, 44), LoreFacts.English[LoreFacts.RandomIndex()], 14, Cream);
        fact.textWrappingMode = TextWrappingModes.Normal;
    }

    /// Big title with a soft drop shadow (a second text behind it).
    void Title(Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, Color color, Color shadow)
    {
        Txt(tf, "TitleShadow", parent, TC, pos + new Vector2(0, -5), size, text, fontSize, shadow, TextAlignmentOptions.Center, true).characterSpacing = 4;
        Txt(tf, "Title", parent, TC, pos, size, text, fontSize, color, TextAlignmentOptions.Center, true).characterSpacing = 4;
    }

    /// Pixel fonts shipped in Assets/Resources/KunFonts. Returns null if the .ttf is missing.
    static TMP_FontAsset LoadFont(string regular, string bold)
    {
        var a = Make(regular);
        var b = Make(bold);
        if (a && b && a.fontWeightTable != null && a.fontWeightTable.Length > 7) a.fontWeightTable[7].regularTypeface = b;
        return a;
    }

    static TMP_FontAsset Make(string file)
    {
        var ttf = Resources.Load<Font>("KunFonts/" + file);
        if (!ttf) return null;
        var fa = TMP_FontAsset.CreateFontAsset(ttf);
        if (fa && TMP_Settings.defaultFontAsset) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        return fa;
    }

    static void FullWidth(RectTransform rt)
    {
        rt.anchorMin = new Vector2(0, rt.anchorMin.y);
        rt.anchorMax = new Vector2(1, rt.anchorMax.y);
        rt.sizeDelta = new Vector2(0, rt.sizeDelta.y);
    }

    /// Blank text almost always means TMP has no font. Use the one you assigned, else TMP's default,
    /// else build one from Unity's built-in font so text always shows.
    TMP_FontAsset ResolveFont()
    {
        if (font) return font;
        if (TMP_Settings.defaultFontAsset) return TMP_Settings.defaultFontAsset;
        Debug.LogWarning("UIBuilder: TMP default font not found. Import TMP Essentials " +
                         "(Window > TextMeshPro > Import TMP Essential Resources). Using a built-in fallback font.");
        var builtIn = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return builtIn ? TMP_FontAsset.CreateFontAsset(builtIn) : null;
    }

    void EnsureEventSystem()
    {
        var es = FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return;
        }
        var old = es.GetComponent<StandaloneInputModule>();
        if (old) Destroy(old);
        if (!es.GetComponent<InputSystemUIInputModule>()) es.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    TMP_InputField MakeInput(Transform parent, Vector2 pos, Vector2 size)
    {
        var bg = Round(Img("NameInput", parent, TL, pos, size, Card), 10);   // Changed (redesign): rounded box
        bg.raycastTarget = true;
        Inset(Ring(Img("Outline", bg.transform, Center, Vector2.zero, Vector2.zero, Line), 10).rectTransform, 0);

        var viewport = Node("Viewport", bg.transform, Center, Vector2.zero, Vector2.zero);
        Inset(viewport, 6);
        viewport.offsetMin = new Vector2(16, 6);
        viewport.gameObject.AddComponent<RectMask2D>();

        var text = Txt(f, "Text", viewport, Center, Vector2.zero, Vector2.zero, "", 20, Cream, TextAlignmentOptions.Left, true);
        Stretch(text.rectTransform);
        text.characterSpacing = 6;
        var hint = Txt(f, "Placeholder", viewport, Center, Vector2.zero, Vector2.zero, "TYPE YOUR NAME", 20, GameUI.Hex("#8E9A80"), TextAlignmentOptions.Left);
        Stretch(hint.rectTransform);
        hint.characterSpacing = 6;

        // Changed: TMP_InputField sets itself up (typing cursor, text updates) when it is enabled.
        // Before, it was enabled before it knew its text box, so typing into it did not work.
        // Now the object is switched off while we connect everything, then switched back on.
        bg.gameObject.SetActive(false);
        var field = bg.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = viewport;
        field.textComponent = text;
        field.placeholder = hint;
        field.targetGraphic = bg;
        field.characterLimit = 20;
        field.characterValidation = TMP_InputField.CharacterValidation.None;
        bg.gameObject.SetActive(true);
        return field;
    }
}

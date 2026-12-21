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
public class UIBuilder : MonoBehaviour
{
    [Tooltip("Main font (Pixelify Sans font asset). Empty = TMP default.")]
    public TMP_FontAsset font;
    [Tooltip("Small caps labels (Silkscreen font asset). Empty = main font.")]
    public TMP_FontAsset labelFont;
    public string title = "KUN LBOKATOR";
    public string subtitle = "SPIRIT OF ANGKOR";
    public bool freezeUntilPlay = true;
    [Tooltip("Extra objects to show only after PLAY. The HUD is added automatically.")]
    public GameObject[] showOnPlay;
    [Tooltip("Empty = the object tagged Player.")]
    public Transform player;

    static readonly Color Night = GameUI.Hex("#140F2A"), Gold = GameUI.Gold, GoldDark = GameUI.Hex("#9A6A12"),
        Cream = GameUI.Cream, Lilac = GameUI.Lilac, Krama = GameUI.Hex("#C8402F"), Jade = GameUI.Hex("#3FB58F"),
        Danger = GameUI.Hex("#E5533D"), Slot = GameUI.Hex("#3A2F5C"), Dark = GameUI.Hex("#1E1740"), Border = GameUI.Border;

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
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGO.transform;

        var ui = canvasGO.AddComponent<GameUI>();
        ui.font = f;
        ui.player = player;
        BuildHUD(root, ui);
        BuildPause(root, ui);
        BuildGameOver(root, ui);
        var menu = BuildMenu(root, canvasGO);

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
        sm.nameErrorText = menu.nameError;   // Added
        sm.namePreviewText = menu.namePreview;
        sm.englishTypingButton = menu.englishTyping;   // Added
        sm.khmerTypingButton = menu.khmerTyping;       // Added
        sm.khmerKeyboardHint = menu.keyboardHint;      // Added
        sm.selectedColor = Gold;
        sm.normalColor = Dark;
    }

    // ---------------- start menu ----------------
    struct Menu { public GameObject panel; public Button play; public Button[] modes; public TMP_InputField input; public TMP_Text best; public TMP_Text nameError; public TMP_Text namePreview;
        public Button englishTyping, khmerTyping; public TMP_Text keyboardHint; }   // Changed: added nameError and the typing practice fields

    Menu BuildMenu(Transform root, GameObject canvasGO)
    {
        var m = new Menu { modes = new Button[3] };
        var panel = Img("MenuPanel", root, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#0C0920", 0.74f));
        Stretch(panel.rectTransform);
        panel.raycastTarget = true;   // blocks clicks on the game behind
        m.panel = panel.gameObject;
        var p = panel.transform;

        Title(p, new Vector2(0, -50), new Vector2(1100, 110), title, 96, Gold, GameUI.Hex("#6B2418"));
        var sub = Txt(lf, "Subtitle", p, TC, new Vector2(0, -164), new Vector2(800, 34), subtitle, 24, Cream);
        sub.characterSpacing = 12;
        sub.wordSpacing = 80;   // keep clear gaps between words
        KramaStrip("TitleStrip", p, TC, new Vector2(0, -206), new Vector2(320, 8));

        var box = Framed("MenuBox", p, TC, new Vector2(0, -232), new Vector2(780, 340), Gold);
        Txt(lf, "NameLabel", box, TL, new Vector2(28, -22), new Vector2(400, 18), "PLAYER NAME", 14, Lilac, TextAlignmentOptions.Left);
        m.input = MakeInput(box, new Vector2(28, -44), new Vector2(724, 48));
        m.namePreview = Txt(lf, "NamePreview", box, TL, new Vector2(28, -98), new Vector2(724, 18),
            "PREVIEW: PLAYER", 12, Gold, TextAlignmentOptions.Left);
        // Added: error message on the same row as "PLAYER NAME", right side. StartMenu shows it when the name is empty.
        m.nameError = Txt(lf, "NameError", box, TR, new Vector2(-28, -22), new Vector2(400, 18),
            "PLEASE ENTER YOUR NAME TO PLAY", 14, Danger, TextAlignmentOptions.Right, true);

        Txt(lf, "PathLabel", box, TL, new Vector2(28, -120), new Vector2(400, 18), "CHOOSE YOUR PATH", 14, Lilac, TextAlignmentOptions.Left);
        string[] names = { "APPRENTICE", "WARRIOR", "GRANDMASTER" };
        string[] descs = { "Slow · short words", "Normal · mixed words", "Fast · long phrases" };
        for (int i = 0; i < 3; i++)
        {
            var b = Btn(f, names[i] + "Button", box, TL, new Vector2(28 + i * 246, -144), new Vector2(232, 104),
                $"<b>{names[i]}</b>\n<size=14>{descs[i]}</size>", false, 22);
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.characterSpacing = 0;
            t.lineSpacing = 10;
            m.modes[i] = b;
        }

        Txt(lf, "HighScoreLabel", box, TL, new Vector2(28, -258), new Vector2(300, 16), "HIGHEST SCORE", 12, Lilac, TextAlignmentOptions.Left);
        m.best = Txt(f, "BestScore", box, TL, new Vector2(28, -276), new Vector2(300, 38), "000000", 30, Gold, TextAlignmentOptions.Left, true);
        m.play = Btn(f, "PlayButton", box, TR, new Vector2(-28, -254), new Vector2(200, 60), "PLAY", true, 30);

        // Added: typing practice choice (English Latin letters or Khmer words), to the right of the menu box.
        var typing = Framed("TypingPracticeBox", p, TC, new Vector2(515, -232), new Vector2(210, 260), Gold);
        Txt(lf, "TypingLabel", typing, TC, new Vector2(0, -20), new Vector2(180, 18), "TYPING PRACTICE", 14, Lilac);
        m.englishTyping = TypingButton(typing, "EnglishTypingButton", -50, "ENGLISH", "Latin letters A-Z");
        m.khmerTyping = TypingButton(typing, "KhmerTypingButton", -128, "KHMER", "Khmer keyboard");
        m.keyboardHint = Txt(lf, "KeyboardHint", typing, TC, new Vector2(0, -206), new Vector2(186, 40),
            "Switch your keyboard to Khmer (Shift + Alt) before you play.", 12, Gold);
        m.keyboardHint.textWrappingMode = TextWrappingModes.Normal;

        Txt(lf, "PressEnter", p, TC, new Vector2(0, -592), new Vector2(800, 20), "PRESS ENTER TO BEGIN", 14, Cream).characterSpacing = 8;
        Txt(f, "Hint", p, TC, new Vector2(0, -620), new Vector2(1100, 22),
            "Type the word above each enemy to strike · At 100% Fury press ENTER for TVEAR 12", 15, Lilac);
        Fact(p, new Vector2(0, -652));   // Added: a Lbokator / Angkor fact
        return m;
    }

    // ---------------- gameplay HUD ----------------
    void BuildHUD(Transform root, GameUI ui)
    {
        var hud = Node("HUD", root, Center, Vector2.zero, Vector2.zero);
        Stretch(hud);
        ui.hud = hud.gameObject;

        // layers that follow characters on screen (anchored at the canvas centre)
        ui.plateLayer = Node("WordPlates", hud, Center, Vector2.zero, Vector2.zero); Stretch(ui.plateLayer);
        ui.popupLayer = Node("Popups", hud, Center, Vector2.zero, Vector2.zero); Stretch(ui.popupLayer);
        foreach (var layer in new[] { ui.plateLayer, ui.popupLayer }) { layer.anchorMin = layer.anchorMax = Center; layer.sizeDelta = Vector2.zero; }

        ui.comboText = Txt(f, "ComboText", hud, Center, Vector2.zero, new Vector2(200, 30), "0 COMBO", 24, Gold, TextAlignmentOptions.Center, true);
        ui.playerNameText = Txt(f, "PlayerName", hud, Center, Vector2.zero, new Vector2(300, 36), "PLAYER", 26, Gold, TextAlignmentOptions.Center, true);
        ui.comboText.rectTransform.pivot = new Vector2(0.5f, 0f);

        ui.typingBox = Framed("TypingBox", hud, Center, Vector2.zero, new Vector2(200, 54), Gold);
        ui.typingBox.pivot = new Vector2(0.5f, 1f);
        Img("Arrow", ui.typingBox, TC, new Vector2(0, 8), new Vector2(12, 8), Gold);
        ui.typingText = Txt(f, "TypingText", ui.typingBox, Center, Vector2.zero, Vector2.zero, "", 30, Cream, TextAlignmentOptions.Center, true);
        Stretch(ui.typingText.rectTransform);
        ui.typingText.characterSpacing = 4;
        ui.typingText.enableAutoSizing = true;
        ui.typingText.fontSizeMin = 12;
        ui.typingText.fontSizeMax = 30;
        ui.typingText.margin = new Vector4(10, 0, 10, 0);

        // top bar
        var top = Img("TopBar", hud, TC, Vector2.zero, new Vector2(0, 92), GameUI.PanelFill).rectTransform;
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1);
        var line = Img("GoldLine", top, BC, new Vector2(0, -3), new Vector2(0, 3), Gold).rectTransform;
        line.anchorMin = new Vector2(0, 0); line.anchorMax = new Vector2(1, 0);
        Txt(lf, "HPLabel", top, TL, new Vector2(48, -22), new Vector2(320, 16), "HP", 12, Cream, TextAlignmentOptions.Left);
        ui.hpText = Txt(lf, "HPValue", top, TL, new Vector2(48, -22), new Vector2(320, 16), "100 / 100", 12, Cream, TextAlignmentOptions.Right);
        var hpBar = Img("HPBar", top, TL, new Vector2(48, -46), new Vector2(320, 20), Slot);
        ui.hpFill = UIKit.Fill("HPFill", hpBar.transform, Jade);

        Txt(lf, "ScoreLabel", top, TC, new Vector2(0, -14), new Vector2(200, 16), "SCORE", 12, Lilac).characterSpacing = 20;
        ui.scoreText = Txt(f, "Score", top, TC, new Vector2(0, -32), new Vector2(240, 44), "000000", 38, Cream, TextAlignmentOptions.Center, true);
        var chip = Img("MultiplierChip", top, TC, new Vector2(150, -38), new Vector2(54, 30), Gold);
        ui.multiplierText = Txt(f, "Multiplier", chip.transform, Center, Vector2.zero, new Vector2(54, 30), "×1", 20, Night, TextAlignmentOptions.Center, true);

        ui.waveText = Txt(f, "Wave", top, TR, new Vector2(-124, -18), new Vector2(360, 32), "WAVE 1", 28, Cream, TextAlignmentOptions.Right, true);
        ui.enemiesLeftText = Txt(lf, "EnemiesLeft", top, TR, new Vector2(-124, -54), new Vector2(360, 16), "", 12, Lilac, TextAlignmentOptions.Right);
        ui.pauseButton = Btn(f, "PauseButton", top, TR, new Vector2(-48, -24), new Vector2(44, 44), "II", false, 20);

        // fury gauge (bottom centre)
        var fury = Framed("FuryGauge", hud, BC, new Vector2(0, 18), new Vector2(660, 50), Border, out ui.furyFrame);
        Txt(lf, "FuryLabel", fury, ML, new Vector2(16, 0), new Vector2(120, 20), "KRAMA FURY", 13, Cream, TextAlignmentOptions.Left);
        var furyBar = Img("FuryBar", fury, ML, new Vector2(136, 0), new Vector2(290, 22), Slot);
        ui.furyFill = UIKit.Fill("FuryFill", furyBar.transform, Color.white);
        ui.furyFill.sprite = KramaBar;
        ui.furyText = Txt(f, "FuryPercent", fury, ML, new Vector2(436, 0), new Vector2(56, 24), "0%", 20, Cream, TextAlignmentOptions.Left, true);
        ui.furyPrompt = Txt(lf, "FuryPrompt", fury, ML, new Vector2(494, 0), new Vector2(160, 24), "ENTER · TVEAR 12", 12, Lilac, TextAlignmentOptions.Left);

        // typing stats (bottom right)
        var stats = Framed("StatsBox", hud, BR, new Vector2(-24, 22), new Vector2(190, 36), Border);
        ui.statsText = Txt(lf, "Stats", stats, Center, Vector2.zero, Vector2.zero, "", 13, Cream);
        Stretch(ui.statsText.rectTransform);
    }

    // ---------------- pause ----------------
    void BuildPause(Transform root, GameUI ui)
    {
        var dim = Img("PausePanel", root, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#0C0920", 0.78f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        var box = Framed("PauseBox", dim.transform, Center, Vector2.zero, new Vector2(480, 390), Gold);
        Title(box, new Vector2(0, -28), new Vector2(440, 84), "PAUSED", 72, Gold, GameUI.Hex("#6B2418"));
        KramaStrip("Strip", box, TC, new Vector2(0, -114), new Vector2(224, 8));
        ui.pauseInfoText = Txt(lf, "Info", box, TC, new Vector2(0, -130), new Vector2(440, 20), "", 13, Lilac);
        ui.resumeButton = Btn(f, "ResumeButton", box, TC, new Vector2(0, -170), new Vector2(360, 56), "RESUME  <size=60%><alpha=#B3>ESC</size>", true);
        ui.restartButton = Btn(f, "RestartButton", box, TC, new Vector2(0, -242), new Vector2(360, 56), "RESTART  <size=60%><alpha=#B3>R</size>", false);
        ui.pauseMenuButton = Btn(f, "MainMenuButton", box, TC, new Vector2(0, -314), new Vector2(360, 56), "MAIN MENU  <size=60%><alpha=#B3>M</size>", false);
        ui.pausePanel = dim.gameObject;
        ui.pausePanel.SetActive(false);
    }

    // ---------------- game over ----------------
    void BuildGameOver(Transform root, GameUI ui)
    {
        var dim = Img("GameOverPanel", root, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#1C060E", 0.85f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;
        var p = dim.transform;
        KramaStrip("KramaStrip", p, BC, Vector2.zero, new Vector2(0, 8));
        var fallen = Txt(lf, "TopLabel", p, TC, new Vector2(0, -110), new Vector2(800, 22), "THE TEMPLE HAS FALLEN", 16, Cream);
        fallen.characterSpacing = 12;
        fallen.wordSpacing = 80;
        Title(p, new Vector2(0, -136), new Vector2(900, 104), "DEFEATED", 96, Danger, GameUI.Hex("#3A0B10"));
        ui.goReason = Txt(f, "Reason", p, TC, new Vector2(0, -246), new Vector2(900, 26), "", 20, Cream);

        var box = Framed("ResultsPanel", p, TC, new Vector2(0, -292), new Vector2(900, 190), Gold);
        Txt(lf, "FinalScoreLabel", box, TL, new Vector2(28, -24), new Vector2(260, 16), "FINAL SCORE", 13, Lilac, TextAlignmentOptions.Left);
        ui.goScore = Txt(f, "FinalScore", box, TL, new Vector2(28, -44), new Vector2(280, 66), "000000", 60, Gold, TextAlignmentOptions.Left, true);
        var badge = Img("NewBestBadge", box, TL, new Vector2(28, -116), new Vector2(120, 26), Gold);
        Txt(lf, "Text", badge.transform, Center, Vector2.zero, new Vector2(120, 26), "NEW BEST!", 13, Night, TextAlignmentOptions.Center, true);
        ui.goNewBest = badge.gameObject;
        ui.goBest = Txt(lf, "Best", box, TL, new Vector2(28, -118), new Vector2(260, 20), "", 13, Lilac, TextAlignmentOptions.Left);
        ui.goPlayer = Txt(f, "PlayerInfo", box, TL, new Vector2(28, -150), new Vector2(280, 22), "", 18, Cream, TextAlignmentOptions.Left);

        string[] labels = { "WPM", "ACCURACY", "MAX COMBO", "WAVES CLEARED", "ENEMIES DEFEATED", "TVEAR 12 USED" };
        ui.goStats = new TMP_Text[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var card = Img("Stat_" + labels[i].Replace(" ", ""), box, TL, new Vector2(330 + (i % 3) * 184, -24 - (i / 3) * 74), new Vector2(174, 64), Dark);
            Txt(lf, "Label", card.transform, TL, new Vector2(12, -10), new Vector2(160, 14), labels[i], 11, Lilac, TextAlignmentOptions.Left);
            ui.goStats[i] = Txt(f, "Value", card.transform, TL, new Vector2(12, -26), new Vector2(160, 32), "0", 30, Cream, TextAlignmentOptions.Left, true);
        }
        ui.fightAgainButton = Btn(f, "FightAgainButton", p, TC, new Vector2(-155, -510), new Vector2(290, 60), "FIGHT AGAIN  <size=60%><alpha=#B3>ENTER</size>", true, 22);
        ui.gameOverMenuButton = Btn(f, "MainMenuButton", p, TC, new Vector2(155, -510), new Vector2(290, 60), "MAIN MENU  <size=60%><alpha=#B3>ESC</size>", false, 22);
        // Small, dim key hint and tighter letters so the labels sit inside the buttons with room to spare.
        foreach (var b in new[] { ui.fightAgainButton, ui.gameOverMenuButton })
            b.GetComponentInChildren<TextMeshProUGUI>().characterSpacing = 3;
        Fact(p, new Vector2(0, -598));   // Added: a Lbokator / Angkor fact
        ui.gameOverPanel = dim.gameObject;
        ui.gameOverPanel.SetActive(false);
    }

    // ---------------- helpers ----------------
    // Added: a typing practice button with a big name and a small line under it (same style as the difficulty buttons).
    Button TypingButton(Transform parent, string name, float y, string title, string note)
    {
        var b = Btn(f, name, parent, TC, new Vector2(0, y), new Vector2(170, 66), $"<b>{title}</b>\n<size=12>{note}</size>", false, 20);
        var t = b.GetComponentInChildren<TextMeshProUGUI>();
        t.characterSpacing = 0;
        t.lineSpacing = 6;
        return b;
    }

    // Added: a random Lbokator / Angkor fact (LoreFacts.cs), up to two lines.
    void Fact(Transform parent, Vector2 pos)
    {
        var fact = Txt(f, "Fact", parent, TC, pos, new Vector2(1000, 44), "Did you know? " + LoreFacts.English[LoreFacts.RandomIndex()], 15, Gold);
        fact.textWrappingMode = TextWrappingModes.Normal;
    }
    /// Big title with a hard 6 px pixel drop shadow (a second text behind it).
    void Title(Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, Color color, Color shadow)
    {
        Txt(tf, "TitleShadow", parent, TC, pos + new Vector2(6, -6), size, text, fontSize, shadow, TextAlignmentOptions.Center, true).characterSpacing = 6;
        Txt(tf, "Title", parent, TC, pos, size, text, fontSize, color, TextAlignmentOptions.Center, true).characterSpacing = 6;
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
        var bg = Img("NameInput", parent, TL, pos, size, Dark);
        bg.raycastTarget = true;
        bg.gameObject.AddComponent<Outline>().effectColor = Border;

        var viewport = Node("Viewport", bg.transform, Center, Vector2.zero, Vector2.zero);
        Inset(viewport, 6);
        viewport.offsetMin = new Vector2(16, 6);
        viewport.gameObject.AddComponent<RectMask2D>();

        var text = Txt(f, "Text", viewport, Center, Vector2.zero, Vector2.zero, "", 22, Cream, TextAlignmentOptions.Left);
        Stretch(text.rectTransform);
        text.characterSpacing = 6;
        var hint = Txt(f, "Placeholder", viewport, Center, Vector2.zero, Vector2.zero, "TYPE YOUR NAME", 22, GameUI.Hex("#8F84B0"), TextAlignmentOptions.Left);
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
        field.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        bg.gameObject.SetActive(true);
        return field;
    }
}

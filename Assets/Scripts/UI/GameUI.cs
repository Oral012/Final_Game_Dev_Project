using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Everything the player sees during a run: HUD, word plates over enemies, typing box,
/// pause panel and game-over panel. UIBuilder creates it; gameplay scripts only call it:
///
///   GameUI.Instance.SetHP(82, 100);
///   GameUI.Instance.SetScore(24850, 3);          // score, multiplier
///   GameUI.Instance.SetCombo(17);
///   GameUI.Instance.SetWave(4, 6);               // wave, enemies left
///   GameUI.Instance.SetFury(0.85f);              // 0..1, 1 = Tvear 12 ready
///   GameUI.Instance.SetTyping("TEMPLE", 3);      // target word, letters typed ("" = none)
///   GameUI.Instance.SetStats(54, 96);            // WPM, accuracy %
///   GameUI.Instance.ShowWord(enemy.transform, "TEMPLE", 3, true);   // plate over an enemy
///   GameUI.Instance.HideWord(enemy.transform);
///   GameUI.Instance.Popup(enemy.transform.position, "+10");
///   GameUI.Instance.ShowGameOver(result);        // see GameResult below
///
/// Pause (ESC) and game-over buttons are handled here. While paused or after game over,
/// GameUI.IsPaused / GameUI.IsGameOver are true and Time.timeScale is 0.
public class GameUI : MonoBehaviour
{
    public struct GameResult
    {
        public int score, wpm, accuracy, maxCombo, wavesCleared, enemiesDefeated, tvearUsed, waveReached;
    }

    public static GameUI Instance { get; private set; }
    public static bool IsPaused { get; private set; }
    public static bool IsGameOver { get; private set; }

    public static readonly Color Gold = Hex("#F4B942"), Cream = Hex("#F3E6C8"), Lilac = Hex("#B9AED6"),
        Border = Hex("#5A4C8C"), PanelFill = Hex("#0C0920", 0.95f);

    // Filled in by UIBuilder.
    [HideInInspector] public TMP_FontAsset font;
    [HideInInspector] public Transform player;
    [HideInInspector] public GameObject hud, pausePanel, gameOverPanel;
    [HideInInspector] public Image hpFill, furyFill, furyFrame;
    [HideInInspector]
    public TMP_Text hpText, scoreText, multiplierText, waveText, enemiesLeftText, comboText,
    typingText, furyText, furyPrompt, statsText, pauseInfoText, playerNameText;
    [HideInInspector] public RectTransform typingBox, plateLayer, popupLayer;
    [HideInInspector] public TMP_Text goReason, goScore, goBest, goPlayer;
    [HideInInspector] public GameObject goNewBest;
    [HideInInspector] public TMP_Text[] goStats;   // WPM, ACCURACY, MAX COMBO, WAVES CLEARED, ENEMIES DEFEATED, TVEAR 12 USED
    [HideInInspector] public Button pauseButton, resumeButton, restartButton, pauseMenuButton, fightAgainButton, gameOverMenuButton;

    class Plate { public RectTransform rt; public Image frame; public TMP_Text text; public Renderer target; public KhmerWord khmer; }   // Changed: added khmer

    // Added: a Khmer word shown as a picture (TextMeshPro draws Khmer wrong), with a gold progress bar under it
    // that fills as the player types, because a picture can't colour the typed letters one by one.
    class KhmerWord { public RectTransform root; public RawImage picture; public Image progress; }
    KhmerWord typingKhmer;   // Added: the Khmer word in the typing box at Kun's feet
    readonly Dictionary<Transform, Plate> plates = new Dictionary<Transform, Plate>();
    readonly Stack<Plate> freePlates = new Stack<Plate>();
    RectTransform canvasRect;
    Renderer playerRenderer;
    int wave = 1, score, combo;

    void Awake()
    {
        Instance = this;
        IsPaused = IsGameOver = false;
        canvasRect = (RectTransform)transform;
    }

    void Start()
    {
        if (!player) { var p = GameObject.FindWithTag("Player"); if (p) player = p.transform; }
        if (player) playerRenderer = player.GetComponentInChildren<Renderer>();

        pauseButton.onClick.AddListener(Pause);
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        pauseMenuButton.onClick.AddListener(MainMenu);
        fightAgainButton.onClick.AddListener(Restart);
        gameOverMenuButton.onClick.AddListener(MainMenu);

        SetHP(100, 100); SetScore(0, 1); SetCombo(0); SetWave(1, 0); SetFury(0); SetTyping("", 0); SetStats(0, 100);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !StartMenu.GameStarted) return;
        if (IsGameOver)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Restart();
            else if (kb.escapeKey.wasPressedThisFrame) MainMenu();
        }
        else if (IsPaused)
        {
            if (kb.escapeKey.wasPressedThisFrame) Resume();
            else if (kb.rKey.wasPressedThisFrame) Restart();
            else if (kb.mKey.wasPressedThisFrame) MainMenu();
        }
        else if (kb.escapeKey.wasPressedThisFrame) Pause();
    }

    // Keep the typing box, combo and word plates stuck to the characters on screen.
    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        if (playerRenderer)
        {
            var b = playerRenderer.bounds;

            var feet = ToCanvas(cam, new Vector3(b.center.x, b.min.y, b.center.z));
            var head = ToCanvas(cam, new Vector3(b.center.x, b.max.y, b.center.z));

            float minY = -canvasRect.rect.height / 2 + typingBox.rect.height + 10;

            typingBox.anchoredPosition =
                new Vector2(feet.x, Mathf.Max(feet.y - 10, minY));

            comboText.rectTransform.anchoredPosition =
                head + new Vector2(0, 8);

            // Player name above the head
            if (playerNameText != null)
            {
                playerNameText.text = StartMenu.PlayerName;
                playerNameText.rectTransform.anchoredPosition =
                    head + new Vector2(0, 55);   // Changed: was 38, which touched the combo text
            }
        }

        List<Transform> gone = null;
        placedPlates.Clear();   // Added
        foreach (var kv in plates)
        {
            var p = kv.Value;
            if (!kv.Key || !kv.Key.gameObject.activeInHierarchy) { (gone ??= new List<Transform>()).Add(kv.Key); continue; }
            var top = p.target ? new Vector3(p.target.bounds.center.x, p.target.bounds.max.y, 0) : kv.Key.position;
            p.rt.anchoredPosition = FreeSpot(ToCanvas(cam, top) + new Vector2(0, 10), p.rt.sizeDelta);   // Changed
            placedPlates.Add(p.rt);   // Added
        }
        if (gone != null) foreach (var t in gone) HideWord(t);
    }

    // Added: moves a word plate up until it no longer covers a plate that is already placed.
    readonly List<RectTransform> placedPlates = new List<RectTransform>();
    Vector2 FreeSpot(Vector2 pos, Vector2 size)
    {
        for (int i = 0; i < placedPlates.Count; i++)
        {
            Vector2 other = placedPlates[i].anchoredPosition, otherSize = placedPlates[i].sizeDelta;
            bool covers = Mathf.Abs(pos.x - other.x) < (size.x + otherSize.x) / 2 &&
                pos.y < other.y + otherSize.y && other.y < pos.y + size.y;
            if (!covers) continue;
            pos.y = other.y + otherSize.y + 4;
            i = -1;   // moved, so check every plate again
        }
        return pos;
    }

    Vector2 ToCanvas(Camera cam, Vector3 world)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, cam.WorldToScreenPoint(world), null, out var local);
        return local;
    }

    // ---------------- HUD ----------------
    public void SetHP(int hp, int max)
    {
        hpFill.fillAmount = max > 0 ? Mathf.Clamp01((float)hp / max) : 0f;
        hpText.text = Mathf.Max(hp, 0) + " / " + max;
    }

    public void SetScore(int value, int multiplier)
    {
        score = value;
        scoreText.text = value.ToString("000000");
        multiplierText.text = "×" + multiplier;
    }

    public void SetCombo(int value)
    {
        combo = value;
        comboText.text = value + " <size=60%>COMBO</size>";
    }

    public void SetWave(int value, int enemiesLeft)
    {
        wave = value;
        waveText.text = "WAVE " + value;
        enemiesLeftText.text = enemiesLeft + " ENEMIES LEFT · " + StartMenu.SelectedDifficulty.ToString().ToUpperInvariant();
    }

    public void SetFury(float amount)
    {
        amount = Mathf.Clamp01(amount);
        bool ready = amount >= 1f;
        furyFill.fillAmount = amount;
        furyText.text = Mathf.RoundToInt(amount * 100) + "%";
        furyPrompt.text = ready ? "ENTER · TVEAR 12 READY!" : "ENTER · TVEAR 12";
        furyPrompt.color = ready ? Gold : Lilac;
        furyFrame.color = ready ? Gold : Border;
    }

    public void SetTyping(string word, int typed)
    {
        // Added: Khmer words are shown as a picture + progress bar.
        bool khmer = !string.IsNullOrEmpty(word) && KhmerWords.WordPicture(word) != null;
        typingText.enabled = !khmer;
        if (khmer)
        {
            if (typingKhmer == null) typingKhmer = NewKhmerWord(typingBox);
            ShowKhmerWord(typingKhmer, word, typed, 26, typingBox.rect.width - 16);
            return;
        }
        if (typingKhmer != null) typingKhmer.root.gameObject.SetActive(false);

        typingText.text = string.IsNullOrEmpty(word) ? "" : Split(word, typed, "|");
    }

    public void SetStats(int wpm, int accuracy) => statsText.text = $"WPM <color=#F4B942>{wpm}</color>   ACC <color=#F4B942>{accuracy}%</color>";

    static string Split(string word, int typed, string caret)
    {
        typed = Mathf.Clamp(typed, 0, word.Length);
        return "<color=#F4B942><u>" + word.Substring(0, typed) + "</u></color>" + caret + word.Substring(typed);
    }

    // ---------------- word plates ----------------
    public void ShowWord(Transform enemy, string word, int typed, bool isTarget)
    {
        if (!enemy) return;
        if (!plates.TryGetValue(enemy, out var p))
        {
            p = freePlates.Count > 0 ? freePlates.Pop() : NewPlate();
            p.target = enemy.GetComponentInChildren<Renderer>();
            p.rt.gameObject.SetActive(true);
            plates[enemy] = p;
        }
        p.frame.color = isTarget ? Gold : Border;
        if (isTarget) p.rt.SetAsLastSibling();

        // Added: Khmer words are shown as a picture + progress bar.
        bool khmer = KhmerWords.WordPicture(word) != null;
        p.text.enabled = !khmer;
        if (khmer)
        {
            if (p.khmer == null) p.khmer = NewKhmerWord(p.rt);
            Vector2 khmerSize = ShowKhmerWord(p.khmer, word, typed, isTarget ? 26 : 20, 400);
            p.rt.sizeDelta = khmerSize + new Vector2(28, 14);
            return;
        }
        if (p.khmer != null) p.khmer.root.gameObject.SetActive(false);

        p.text.text = Split(word, typed, "");
        p.text.fontSize = isTarget ? 26 : 20;
        var size = p.text.GetPreferredValues(p.text.text);
        p.rt.sizeDelta = new Vector2(size.x + 28, size.y + 14);
    }

    public void HideWord(Transform enemy)
    {
        if (enemy == null)
        {
            // destroyed enemy: drop every plate whose key is gone
            var dead = new List<Transform>();
            foreach (var kv in plates) if (!kv.Key) dead.Add(kv.Key);
            foreach (var t in dead) Release(t);
            return;
        }
        Release(enemy);
    }

    void Release(Transform key)
    {
        if (!plates.TryGetValue(key, out var p)) return;
        plates.Remove(key);
        p.rt.gameObject.SetActive(false);
        freePlates.Push(p);
    }

    Plate NewPlate()
    {
        var p = new Plate();
        p.rt = UIKit.Node("WordPlate", plateLayer, UIKit.Center, Vector2.zero, new Vector2(120, 34));
        p.rt.pivot = new Vector2(0.5f, 0f);
        p.frame = p.rt.gameObject.AddComponent<Image>();
        p.frame.raycastTarget = false;
        UIKit.Inset(UIKit.Img("Fill", p.rt, UIKit.Center, Vector2.zero, Vector2.zero, Hex("#0C0920")).rectTransform, 2);
        p.text = UIKit.Txt(font, "Word", p.rt, UIKit.Center, Vector2.zero, Vector2.zero, "", 20, Cream, TextAlignmentOptions.Center, true);
        UIKit.Stretch(p.text.rectTransform);
        p.text.characterSpacing = 4;
        return p;
    }

    // Added: builds an empty Khmer word view (picture + progress bar) inside a plate or the typing box.
    KhmerWord NewKhmerWord(RectTransform parent)
    {
        var k = new KhmerWord();
        k.root = UIKit.Node("KhmerWord", parent, UIKit.Center, Vector2.zero, Vector2.zero);
        k.picture = new GameObject("Picture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        k.picture.rectTransform.SetParent(k.root, false);
        k.picture.rectTransform.anchorMin = k.picture.rectTransform.anchorMax = k.picture.rectTransform.pivot = new Vector2(0.5f, 1f);
        k.picture.raycastTarget = false;
        k.picture.color = Cream;

        var bar = UIKit.Img("ProgressBack", k.root, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, Hex("#3A2F5C"));
        bar.rectTransform.anchorMin = new Vector2(0f, 0f);
        bar.rectTransform.anchorMax = new Vector2(1f, 0f);
        bar.rectTransform.sizeDelta = new Vector2(0f, 4f);
        k.progress = UIKit.Fill("ProgressFill", bar.transform, Gold);
        return k;
    }

    // Added: shows a Khmer word picture at the given font size (shrunk to maxWidth) and fills the bar by typed / length.
    // Returns the size it takes up.
    Vector2 ShowKhmerWord(KhmerWord k, string word, int typed, float fontSize, float maxWidth)
    {
        Texture2D picture = KhmerWords.WordPicture(word);
        float height = picture.height * fontSize / KhmerWords.RenderSize;
        float width = picture.width * height / picture.height;
        if (maxWidth > 0f && width > maxWidth)
        {
            height *= maxWidth / width;
            width = maxWidth;
        }

        k.root.gameObject.SetActive(true);
        k.picture.texture = picture;
        k.picture.rectTransform.anchoredPosition = Vector2.zero;
        k.picture.rectTransform.sizeDelta = new Vector2(width, height);
        k.progress.fillAmount = word.Length > 0 ? Mathf.Clamp01((float)typed / word.Length) : 0f;

        Vector2 size = new Vector2(width, height + 8f);   // picture + gap + 4 px bar
        k.root.sizeDelta = size;
        return size;
    }

    // ---------------- pop-ups ----------------
    public void Popup(Vector3 worldPos, string text)
    {
        var cam = Camera.main;
        if (!cam) return;
        var t = UIKit.Txt(font, "Popup", popupLayer, UIKit.Center, ToCanvas(cam, worldPos), new Vector2(200, 30), text, 22, Gold, TextAlignmentOptions.Center, true);
        StartCoroutine(RiseAndFade(t));
    }

    IEnumerator RiseAndFade(TMP_Text t)
    {
        var start = t.rectTransform.anchoredPosition;
        for (float k = 0; k < 1f; k += Time.deltaTime / 0.5f)
        {
            t.rectTransform.anchoredPosition = start + new Vector2(0, 30 * k);
            t.alpha = 1f - k;
            yield return null;
        }
        Destroy(t.gameObject);
    }

    // ---------------- pause / game over ----------------
    public void Pause()
    {
        if (IsPaused || IsGameOver || !StartMenu.GameStarted) return;
        IsPaused = true;
        Time.timeScale = 0f;
        pauseInfoText.text = $"WAVE {wave}   SCORE {score:000000}   COMBO {combo}";
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    public void ShowGameOver(GameResult r)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        IsPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 0f;

        bool newBest = StartMenu.SubmitScore(r.score);
        goReason.text = "The Yaksha horde broke through the gate on Wave " + Mathf.Max(r.waveReached, wave) + ".";
        goScore.text = r.score.ToString("000000");
        goNewBest.SetActive(newBest);
        goBest.gameObject.SetActive(!newBest);
        goBest.text = "BEST <color=#F3E6C8>" + StartMenu.GetBest(StartMenu.SelectedDifficulty).ToString("000000") + "</color>";
        goPlayer.text = StartMenu.PlayerName + " · " + StartMenu.SelectedDifficulty.ToString().ToUpperInvariant();
        int[] v = { r.wpm, r.accuracy, r.maxCombo, r.wavesCleared, r.enemiesDefeated, r.tvearUsed };
        for (int i = 0; i < goStats.Length && i < v.Length; i++) goStats[i].text = i == 1 ? v[i] + "%" : v[i].ToString();
        gameOverPanel.SetActive(true);
    }

    public void Restart()
    {
        StartMenu.AutoStartNextLoad = true;
        Reload();
    }

    public void MainMenu() => Reload();

    static void Reload()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static Color Hex(string hex, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        c.a = alpha;
        return c;
    }
}

/// Small helpers for building UI from code, shared by UIBuilder and GameUI.
public static class UIKit
{
    public static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), TR = new Vector2(1, 1),
        BL = new Vector2(0, 0), BC = new Vector2(0.5f, 0), BR = new Vector2(1, 0), Center = new Vector2(0.5f, 0.5f),
        ML = new Vector2(0, 0.5f);

    static Sprite white;
    /// Plain white sprite so Image.Type.Filled bars can fill.
    public static Sprite White
    {
        get
        {
            if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return white;
        }
    }

    static Texture2D Checker(int w, int h)
    {
        var red = GameUI.Hex("#C8402F"); var cream = GameUI.Hex("#E2A38B");
        var tex = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) tex.SetPixel(x, y, (x + y) % 2 == 0 ? red : cream);
        tex.Apply();
        return tex;
    }

    static Texture2D stripTex;
    /// Red and cream krama checks, 8 px squares. A size.x of 0 means full width.
    public static RawImage KramaStrip(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        if (!stripTex) stripTex = Checker(2, 2);
        var raw = Node(name, parent, anchor, pos, size).gameObject.AddComponent<RawImage>();
        raw.texture = stripTex;
        raw.raycastTarget = false;
        float w = size.x > 0 ? size.x : 1280;
        raw.uvRect = new Rect(0, 0, w / 16f, size.y / 16f);
        if (size.x <= 0) { var rt = raw.rectTransform; rt.anchorMin = new Vector2(0, rt.anchorMin.y); rt.anchorMax = new Vector2(1, rt.anchorMax.y); }
        return raw;
    }

    static Sprite kramaBar;
    /// Krama checks for a filled bar about 290 x 22 px.
    public static Sprite KramaBar
    {
        get
        {
            if (!kramaBar) { var t = Checker(36, 3); kramaBar = Sprite.Create(t, new Rect(0, 0, 36, 3), new Vector2(0.5f, 0.5f)); }
            return kramaBar;
        }
    }

    /// anchor = pivot = the given point; pos and size in reference pixels (1280 x 720).
    public static RectTransform Node(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static void Stretch(RectTransform rt) => Inset(rt, 0);

    public static void Inset(RectTransform rt, float px)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(px, px); rt.offsetMax = new Vector2(-px, -px);
    }

    public static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var img = Node(name, parent, anchor, pos, size).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image Fill(string name, Transform parent, Color color)
    {
        var img = Img(name, parent, Center, Vector2.zero, Vector2.zero, color);
        Stretch(img.rectTransform);
        img.sprite = White;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        return img;
    }

    /// Coloured frame + dark fill + hard drop shadow. Children go on the returned transform.
    public static RectTransform Framed(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color border, out Image frame)
    {
        frame = Img(name, parent, anchor, pos, size, border);
        var sh = frame.gameObject.AddComponent<Shadow>();
        sh.effectColor = Color.black; sh.effectDistance = new Vector2(6, -6);
        Inset(Img("Fill", frame.transform, Center, Vector2.zero, Vector2.zero, GameUI.Hex("#0C0920")).rectTransform, 3);
        return frame.rectTransform;
    }

    public static RectTransform Framed(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color border)
        => Framed(name, parent, anchor, pos, size, border, out _);

    public static TextMeshProUGUI Txt(TMP_FontAsset font, string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
        string text, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
    {
        var t = Node(name, parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // Four edge images, so the line wraps all sides evenly at any screen size (uGUI Outline is 1px and uneven).
    public static void Border(Transform parent, Color c, float w)
    {
        Vector2[,] e = { { new Vector2(0, 1), new Vector2(1, 1) }, { new Vector2(0, 0), new Vector2(1, 0) },
                         { new Vector2(0, 0), new Vector2(0, 1) }, { new Vector2(1, 0), new Vector2(1, 1) } };
        for (int i = 0; i < 4; i++)
        {
            var rt = Img("Edge", parent, Center, Vector2.zero, Vector2.zero, c).rectTransform;
            rt.anchorMin = e[i, 0]; rt.anchorMax = e[i, 1];
            rt.pivot = new Vector2(e[i, 0].x, e[i, 0].y);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = i < 2 ? new Vector2(0, w) : new Vector2(w, 0);
        }
    }

    public static Button Btn(TMP_FontAsset font, string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
        string label, bool primary, float fontSize = 24)
    {
        var img = Img(name, parent, anchor, pos, size, primary ? GameUI.Gold : GameUI.Hex("#1E1740"));
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var sh = img.gameObject.AddComponent<Shadow>();
        sh.effectColor = primary ? GameUI.Hex("#9A6A12") : Color.black;
        sh.effectDistance = new Vector2(0, -6);
        if (!primary) Border(img.transform, GameUI.Cream, 2);
        var t = Txt(font, "Text", img.transform, Center, Vector2.zero, Vector2.zero, label, fontSize,
            primary ? GameUI.Hex("#140F2A") : GameUI.Cream, TextAlignmentOptions.Center, true);
        Stretch(t.rectTransform);
        t.characterSpacing = 8;
        return b;
    }
}

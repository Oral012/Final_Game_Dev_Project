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

    // Changed (redesign): Angkor sandstone, gold and jungle green.
    public static readonly Color Gold = Hex("#E8B95A"), Cream = Hex("#F5E9CF"), Lilac = Hex("#B9C4A0"),
        Border = Hex("#C9A46A"), PanelFill = Hex("#121A13"), Danger = Hex("#D9583B");   // Changed: added Danger. PanelFill is opaque (2026-12-25): at 0.9 the sand frame behind it showed through as brown in Unity

    // Filled in by UIBuilder.
    [HideInInspector] public TMP_FontAsset font;
    [HideInInspector] public Transform player;
    [HideInInspector] public GameObject hud, pausePanel, gameOverPanel;
    [HideInInspector] public Image hpFill, furyFill, furyFrame;
    [HideInInspector]
    public TMP_Text hpText, scoreText, multiplierText, waveText, enemiesLeftText, comboText,
    typingText, furyText, furyPrompt, wpmText, accText, pauseWaveText, pauseScoreText, pauseComboText, playerNameText;   // Changed: stats and pause info are separate texts
    [HideInInspector] public RectTransform typingBox, plateLayer, popupLayer;
    [HideInInspector] public RectTransform nameTag;   // Added (clean layout): small tag with the player name over Kun
    [HideInInspector] public GameObject comboChip;    // Added (clean layout): combo chip under the score
    [HideInInspector] public TMP_Text comboLabel, waveLabel, enemiesLeftLabel, furyLabel;   // Added (2026-12-25): placed next to their numbers
    [HideInInspector] public TMP_Text goScore, goBest, goPlayer, goDifficulty;   // Changed: goReason is fixed text now, goDifficulty added
    [HideInInspector] public GameObject goNewBest, goBestRow;
    [HideInInspector] public TMP_Text[] goStats;   // WPM, ACCURACY, MAX COMBO, WAVES CLEARED, ENEMIES DEFEATED, TVEAR 12 USED
    [HideInInspector] public Button pauseButton, resumeButton, restartButton, pauseMenuButton, fightAgainButton, gameOverMenuButton;

    // Changed: added khmer. Added (clean layout): fill, tip and glow, and boss for the Yaksha's red plate.
    class Plate { public RectTransform rt; public Image frame, fill, tip; public Outline glow; public TMP_Text text; public Renderer target; public KhmerWord khmer; public bool boss; }

    // Added: a Khmer word shown as a picture (TextMeshPro draws Khmer wrong), with a gold progress bar under it
    // that fills as the player types, because a picture can't colour the typed letters one by one.
    // Changed (2026-12-25): typed syllables also turn gold (picture `typed`, cut to the typed width).
    class KhmerWord { public RectTransform root; public RawImage picture, typed; public Image progress; public Texture2D painted; public string paintedKey; }   // Changed (2026-12-26): painted = word with typed letters gold
    KhmerWord typingKhmer;   // Added: the Khmer word in the typing box at Kun's feet
    // Added (2026-12-25): the wrong-keyboard hint. (The "NEXT" key chip was removed 2026-12-25.)
    RectTransform keyboardHint;
    TMP_Text keyboardHintText;
    float keyboardHintUntil;
    Vector2 typingBoxCanvasSize = new Vector2(-1, -1);   // Added: the typing box is placed once per canvas size
    readonly Dictionary<Transform, Plate> plates = new Dictionary<Transform, Plate>();
    readonly Stack<Plate> freePlates = new Stack<Plate>();
    RectTransform canvasRect;
    Renderer playerRenderer;
    int wave = 1, score, combo;
    float cameraX = float.NaN;   // Added: where the camera sits in the scene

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
        if (keyboardHint && keyboardHint.gameObject.activeSelf && Time.unscaledTime > keyboardHintUntil)
            keyboardHint.gameObject.SetActive(false);   // Added (2026-12-25)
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
        // Added: a screen narrower than 16:9 (many laptops are 16:10) shows less of the sides and cut off Kun.
        // Moving the camera left keeps the left edge where it is on 16:9. 16:9 and wider screens don't change.
        if (float.IsNaN(cameraX)) cameraX = cam.transform.position.x;
        var camPos = cam.transform.position;
        camPos.x = cameraX - Mathf.Max(0f, 16f / 9f - cam.aspect) * cam.orthographicSize;
        cam.transform.position = camPos;
        if (playerRenderer)
        {
            var b = playerRenderer.bounds;

            var feet = ToCanvas(cam, new Vector3(b.center.x, b.min.y, b.center.z));
            var head = ToCanvas(cam, new Vector3(b.center.x, b.max.y, b.center.z));

            // Changed (2026-12-25): the typing box stays in one place under Kun's starting spot, instead of
            // following him while he strikes. It is placed again only when the screen size changes.
            if (canvasRect.rect.size != typingBoxCanvasSize)
            {
                typingBoxCanvasSize = canvasRect.rect.size;
                float minY = -canvasRect.rect.height / 2 + typingBox.rect.height + 10;
                float halfW = canvasRect.rect.width / 2 - typingBox.rect.width / 2 - 12;
                typingBox.anchoredPosition =
                    new Vector2(Mathf.Clamp(feet.x, -halfW, halfW), Mathf.Max(feet.y - 10, minY));
            }

            // Changed (clean layout): the combo moved under the score, so the name tag sits just above the head.
            if (playerNameText != null && nameTag != null)
            {
                if (playerNameText.text != StartMenu.PlayerName) playerNameText.text = StartMenu.PlayerName;
                nameTag.sizeDelta = new Vector2(playerNameText.preferredWidth + 34, nameTag.sizeDelta.y);
                nameTag.anchoredPosition = head + new Vector2(0, 12);
            }
        }

        List<Transform> gone = null;
        placedPlates.Clear();   // Added
        foreach (var kv in plates)
        {
            var p = kv.Value;
            if (!kv.Key || !kv.Key.gameObject.activeInHierarchy) { (gone ??= new List<Transform>()).Add(kv.Key); continue; }
            var top = p.target ? new Vector3(p.target.bounds.center.x, p.target.bounds.max.y, 0) : kv.Key.position;
            p.rt.anchoredPosition = FreeSpot(ToCanvas(cam, top) + new Vector2(0, 16), p.rt.sizeDelta);   // Changed: 16 leaves room for the plate's arrow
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
        comboText.text = value.ToString();   // Changed: the word COMBO is its own text beside the number
        comboChip.SetActive(value > 0);       // Changed (clean layout): the whole chip hides at 0
        CenterPair(comboText, comboLabel, "combo");
    }

    public void SetWave(int value, int enemiesLeft)
    {
        wave = value;
        waveText.text = value.ToString();   // Changed: the labels WAVE and ENEMIES LEFT are their own texts
        enemiesLeftText.text = enemiesLeft.ToString();
        CenterPair(enemiesLeftText, enemiesLeftLabel, "enemies_left");
        // the label ends just left of the (right-aligned) wave number
        var lp = waveLabel.rectTransform.anchoredPosition;
        waveLabel.rectTransform.anchoredPosition = new Vector2(waveText.rectTransform.anchoredPosition.x - TextWidth(waveText) - 8f, lp.y);
    }

    // Added (2026-12-25): width the text really takes on screen, Khmer picture or English letters.
    static float TextWidth(TMP_Text t, string key = null)
    {
        float w = t.GetPreferredValues(t.text).x;
        var tex = key != null && Lang.Current == Language.Khmer ? Lang.Picture(key) : null;
        if (tex) w = tex.width * t.fontSize * KhmerWords.Scale / Lang.RenderSize;
        return Mathf.Min(w, t.rectTransform.sizeDelta.x);
    }

    // Added (2026-12-25): centres "number label" (e.g. "12 COMBO") as one group inside its chip.
    static void CenterPair(TMP_Text number, TMP_Text label, string key)
    {
        float numW = TextWidth(number), labW = TextWidth(label, key), gap = 8f;
        float x = (((RectTransform)number.transform.parent).sizeDelta.x - numW - gap - labW) / 2f;
        number.rectTransform.anchoredPosition = new Vector2(x, number.rectTransform.anchoredPosition.y);
        label.rectTransform.anchoredPosition = new Vector2(x + numW + gap, label.rectTransform.anchoredPosition.y);
    }

    public void SetFury(float amount)
    {
        amount = Mathf.Clamp01(amount);
        bool ready = amount >= 1f;
        furyFill.fillAmount = amount;
        furyText.text = Mathf.RoundToInt(amount * 100) + "%";
        var fp = furyText.rectTransform.anchoredPosition;   // Added (2026-12-25): no wide gap after the label
        furyText.rectTransform.anchoredPosition = new Vector2(TextWidth(furyLabel, "krama_fury") + 8f, fp.y);
        furyPrompt.text = ready ? "READY! Press ENTER" : "Press ENTER at 100%";   // Changed: these match ui_text.txt so they show in Khmer too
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
            // Changed (2026-12-25): fits inside the box; letters still to type are faded, like the English word
            ShowKhmerWord(typingKhmer, word, typed, 22, typingBox.rect.width - 20, typingBox.rect.height - 16, UIKit.WithAlpha(Cream, 0.5f));
            return;
        }
        if (typingKhmer != null) typingKhmer.root.gameObject.SetActive(false);

        typingText.text = string.IsNullOrEmpty(word) ? "" : Split(word, typed, "|", "<alpha=#80>");   // Changed: letters still to type are faded
    }

    public void SetStats(int wpm, int accuracy)   // Changed: labels are their own texts
    {
        wpmText.text = wpm.ToString();
        accText.text = accuracy + "%";
    }

    // Changed (clean layout): typed letters gold (no underline), then the caret, then the rest after restStyle.
    static string Split(string word, int typed, string caret, string restStyle = "")
    {
        typed = Mathf.Clamp(typed, 0, word.Length);
        return "<color=#E8B95A>" + word.Substring(0, typed) + "</color>" + caret + restStyle + word.Substring(typed);
    }

    // ---------------- word plates ----------------
    public void ShowWord(Transform enemy, string word, int typed, bool isTarget)
    {
        if (!enemy) return;
        if (!plates.TryGetValue(enemy, out var p))
        {
            p = freePlates.Count > 0 ? freePlates.Pop() : NewPlate();
            p.target = enemy.GetComponentInChildren<Renderer>();
            var foe = enemy.GetComponent<enemy>();   // Added: the Yaksha boss gets a red plate
            p.boss = foe != null && foe.IsBoss;
            p.rt.gameObject.SetActive(true);
            plates[enemy] = p;
        }
        // Changed (clean layout): the word being typed gets a thicker gold edge and a soft glow.
        p.frame.color = isTarget ? Gold : p.boss ? Danger : Border;
        p.tip.color = p.frame.color;
        p.fill.color = p.boss ? Hex("#2A0E0A", 0.95f) : Hex("#121A13", 0.95f);
        UIKit.Inset(p.fill.rectTransform, isTarget ? 3 : 2);
        p.glow.enabled = isTarget;
        if (isTarget) p.rt.SetAsLastSibling();

        // Added: Khmer words are shown as a picture + progress bar.
        bool khmer = KhmerWords.WordPicture(word) != null;
        p.text.enabled = !khmer;
        if (khmer)
        {
            if (p.khmer == null) p.khmer = NewKhmerWord(p.rt);
            Vector2 khmerSize = ShowKhmerWord(p.khmer, word, typed, 26, 400, 60, Color.white);   // Changed: same size for every plate, white like the English words
            p.rt.sizeDelta = khmerSize + new Vector2(32, 16);
            return;
        }
        if (p.khmer != null) p.khmer.root.gameObject.SetActive(false);

        p.text.text = Split(word, typed, "");
        p.text.fontSize = 26;   // Changed (clean layout): every plate big and bold, so words are easy to see
        var size = p.text.GetPreferredValues(p.text.text);
        p.rt.sizeDelta = new Vector2(size.x + 32, size.y + 16);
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
        UIKit.Round(p.frame, 10);   // Changed (redesign): rounded plate
        p.glow = p.rt.gameObject.AddComponent<Outline>();   // Added (clean layout): glow around the word being typed
        p.glow.effectColor = UIKit.WithAlpha(Gold, 0.35f);
        p.glow.effectDistance = new Vector2(3, 3);
        p.glow.enabled = false;
        p.fill = UIKit.Round(UIKit.Img("Fill", p.rt, UIKit.Center, Vector2.zero, Vector2.zero, Hex("#121A13")), 8);
        UIKit.Inset(p.fill.rectTransform, 2);
        p.tip = UIKit.Img("Tip", p.rt, UIKit.BC, new Vector2(0, -8), new Vector2(14, 8), Border);   // Added: small arrow down to the enemy
        p.tip.sprite = UIKit.Icon("tip");
        p.text = UIKit.Txt(font, "Word", p.rt, UIKit.Center, Vector2.zero, Vector2.zero, "", 26, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(p.text.rectTransform);
        p.text.characterSpacing = 4;
        return p;
    }

    // Added: builds an empty Khmer word view (picture + progress bar) inside a plate or the typing box.
    // Changed (2026-12-25): a gold copy of the picture on top shows the typed syllables, and the bar is thicker.
    KhmerWord NewKhmerWord(RectTransform parent)
    {
        var k = new KhmerWord();
        k.root = UIKit.Node("KhmerWord", parent, UIKit.Center, Vector2.zero, Vector2.zero);
        k.picture = NewPicture("Picture", k.root, new Vector2(0.5f, 1f));
        k.typed = NewPicture("Typed", k.picture.rectTransform, new Vector2(0f, 0.5f));
        k.typed.color = Gold;
        var t = k.typed.rectTransform;
        t.anchorMin = Vector2.zero; t.anchorMax = new Vector2(0f, 1f);   // full height, width set per letter

        var bar = UIKit.Img("ProgressBack", k.root, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, Hex("#2C3A2A"));
        bar.rectTransform.anchorMin = new Vector2(0f, 0f);
        bar.rectTransform.anchorMax = new Vector2(1f, 0f);
        bar.rectTransform.sizeDelta = new Vector2(0f, 3f);
        k.progress = UIKit.Fill("ProgressFill", bar.transform, Gold);
        return k;
    }

    static RawImage NewPicture(string name, Transform parent, Vector2 pivot)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        img.rectTransform.SetParent(parent, false);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = pivot;
        img.raycastTarget = false;
        return img;
    }

    // Added: shows a Khmer word picture, KhmerWords.Scale bigger than Latin text of fontSize, shrunk to fit
    // maxWidth x maxHeight. Typed syllables are gold, the rest restColor; the bar fills by typed / length.
    // Returns the size it takes up.
    Vector2 ShowKhmerWord(KhmerWord k, string word, int typed, float fontSize, float maxWidth, float maxHeight, Color restColor)
    {
        // Changed (2026-12-26): every typed key turns its own letter gold, like the English words, with no
        // progress line (Thida). Uses the word's order map; the old syllable picture + bar is only a fallback.
        string key = word + "|" + typed + "|" + ColorUtility.ToHtmlStringRGBA(restColor);
        bool painted = key == k.paintedKey || KhmerWords.PaintTyped(word, typed, restColor, Gold, ref k.painted);
        if (painted)
        {
            k.paintedKey = key;
            Vector2 drawn = FitKhmer(k.painted, fontSize, maxWidth, maxHeight);
            k.root.gameObject.SetActive(true);
            k.picture.texture = k.painted;
            k.picture.color = Color.white;
            k.picture.rectTransform.anchoredPosition = Vector2.zero;
            k.picture.rectTransform.sizeDelta = drawn;
            k.typed.enabled = false;
            k.progress.transform.parent.gameObject.SetActive(false);
            k.root.sizeDelta = drawn;
            return drawn;
        }

        Texture2D picture = KhmerWords.WordPicture(word);
        float height = picture.height * fontSize * KhmerWords.Scale / KhmerWords.RenderSize;
        float width = picture.width * height / picture.height;
        if (maxWidth > 0f && width > maxWidth) { height *= maxWidth / width; width = maxWidth; }
        if (maxHeight > 0f && height > maxHeight) { width *= maxHeight / height; height = maxHeight; }

        k.root.gameObject.SetActive(true);
        k.picture.texture = k.typed.texture = picture;
        k.picture.color = restColor;
        k.picture.rectTransform.anchoredPosition = Vector2.zero;
        k.picture.rectTransform.sizeDelta = new Vector2(width, height);

        float done = KhmerWords.TypedFraction(word, typed);
        k.typed.enabled = done > 0f;
        k.typed.uvRect = new Rect(0f, 0f, done, 1f);
        k.typed.rectTransform.anchoredPosition = Vector2.zero;
        k.typed.rectTransform.sizeDelta = new Vector2(width * done, 0f);
        k.progress.fillAmount = word.Length > 0 ? Mathf.Clamp01((float)typed / word.Length) : 0f;
        k.progress.transform.parent.gameObject.SetActive(typed > 0);   // the bar shows only once typing starts

        Vector2 size = new Vector2(width, height + 7f);   // picture + gap + 3 px bar
        k.root.sizeDelta = size;
        return size;
    }

    // Added (2026-12-26): size of a Khmer picture drawn KhmerWords.Scale bigger than Latin text of fontSize, shrunk to fit.
    static Vector2 FitKhmer(Texture2D picture, float fontSize, float maxWidth, float maxHeight)
    {
        float height = picture.height * fontSize * KhmerWords.Scale / KhmerWords.RenderSize;
        float width = picture.width * height / picture.height;
        if (maxWidth > 0f && width > maxWidth) { height *= maxWidth / width; width = maxWidth; }
        if (maxHeight > 0f && height > maxHeight) { width *= maxHeight / height; height = maxHeight; }
        return new Vector2(width, height);
    }

    // Added (2026-12-25): called by enemy.cs when a key is ignored because it is in the other script,
    // e.g. Latin letters while the typing words are Khmer. Tells the player to switch the keyboard.
    public void KeyboardHint(char typed)
    {
        bool wantKhmer = StartMenu.Typing == TypingMode.Khmer;
        if (wantKhmer ? KhmerWords.IsKhmer(typed) || !char.IsLetter(typed) : !KhmerWords.IsKhmer(typed)) return;
        if (!keyboardHint)
        {
            keyboardHint = UIKit.Round(UIKit.Img("KeyboardHint", typingBox, UIKit.TL, new Vector2(0, 100), new Vector2(440, 40), Hex("#2A0E0A", 0.95f)), 8).rectTransform;
            UIKit.Border(keyboardHint, Danger, 1.5f);
            keyboardHintText = UIKit.Txt(font, "Text", keyboardHint, UIKit.Center, Vector2.zero, Vector2.zero, "", 15, Cream, TextAlignmentOptions.Center, true);
            UIKit.Stretch(keyboardHintText.rectTransform);
            keyboardHintText.margin = new Vector4(12, 0, 12, 0);
        }
        keyboardHintText.text = wantKhmer ? "Switch your keyboard to Khmer (Shift + Alt)" : "Switch your keyboard to English (Shift + Alt)";
        keyboardHint.gameObject.SetActive(true);
        keyboardHintUntil = Time.unscaledTime + 3f;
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
        pauseWaveText.text = wave.ToString();   // Changed: three label + value pairs
        pauseScoreText.text = score.ToString("000000");
        pauseComboText.text = combo.ToString();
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
        goScore.text = r.score.ToString("000000");
        goNewBest.SetActive(newBest);
        goBestRow.SetActive(!newBest);
        goBest.text = StartMenu.GetBest(StartMenu.SelectedDifficulty).ToString("000000");
        goPlayer.text = StartMenu.PlayerName;
        goDifficulty.text = StartMenu.SelectedDifficulty.ToString().ToUpperInvariant();   // e.g. WARRIOR, shown in Khmer too
        int[] v = { r.wpm, r.accuracy, r.maxCombo, r.wavesCleared, r.enemiesDefeated, r.tvearUsed };
        for (int i = 0; i < goStats.Length && i < v.Length; i++) goStats[i].text = i == 1 ? v[i] + "%" : v[i].ToString();
        // Added (2026-12-26): game over is one clean screen (Thida): the HUD, word plates, typing box, Kun and the
        // enemies are hidden, only the temple background stays. Fight again / Main menu reload the scene, which
        // brings everything back.
        hud.SetActive(false);
        HideFighters();
        gameOverPanel.SetActive(true);
    }

    // Added (2026-12-26): hides every sprite in the scene except the temple background.
    static void HideFighters()
    {
        var background = GameObject.Find("background");
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (!background || !r.transform.IsChildOf(background.transform)) r.enabled = false;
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
        ML = new Vector2(0, 0.5f), MR = new Vector2(1, 0.5f);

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
    /// Changed (2026-12-25): looks like real krama cloth: red and cream bands crossing each other, so the
    /// checks come in three tones (deep red, light red, cream) instead of flat red / cream blocks.
    static Texture2D KramaCloth()
    {
        Color deep = GameUI.Hex("#B3261E"), mid = GameUI.Hex("#D9786A"), cream = GameUI.Hex("#F3E6D3");
        var tex = new Texture2D(8, 8) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        for (int x = 0; x < 8; x++)
            for (int y = 0; y < 8; y++)
            {
                bool rx = x < 4, ry = y < 4;
                tex.SetPixel(x, y, rx && ry ? deep : rx || ry ? mid : cream);
            }
        tex.Apply();
        return tex;
    }

    /// Krama checks, 4 px bands. A size.x of 0 means full width.
    public static RawImage KramaStrip(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        if (!stripTex) stripTex = KramaCloth();
        var raw = Node(name, parent, anchor, pos, size).gameObject.AddComponent<RawImage>();
        raw.texture = stripTex;
        raw.raycastTarget = false;
        float w = size.x > 0 ? size.x : 1280;
        raw.uvRect = new Rect(0, 0, w / 8f, size.y / 8f);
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

    /// Added (clean layout): a soft fade from color a to color b, left to right (horizontal) or bottom to top.
    /// Anchored at the bottom left; callers usually stretch it to a screen edge.
    public static RectTransform Gradient(string name, Transform parent, Vector2 pos, Vector2 size, Color a, Color b, bool horizontal)
    {
        const int n = 32;
        var tex = new Texture2D(horizontal ? n : 1, horizontal ? 1 : n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int i = 0; i < n; i++)
        {
            var c = Color.Lerp(a, b, i / (n - 1f));
            if (horizontal) tex.SetPixel(i, 0, c); else tex.SetPixel(0, i, c);
        }
        tex.Apply();
        var raw = Node(name, parent, BL, pos, size).gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;
        return raw.rectTransform;
    }

    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    /// Added (clean layout): small white icons drawn in code, tinted by the Image colour:
    /// "dot", "heart", "check", "tip" (arrow pointing down), "speaker" and "mute".
    public static Sprite Icon(string kind)
    {
        if (icons.TryGetValue(kind, out var sprite) && sprite) return sprite;
        const int n = 64, ss = 4;   // 64 px, 4 x 4 samples per pixel for smooth edges
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int px = 0; px < n; px++)
            for (int py = 0; py < n; py++)
            {
                int hits = 0;
                for (int sx = 0; sx < ss; sx++)
                    for (int sy = 0; sy < ss; sy++)
                    {
                        float x = (px + (sx + 0.5f) / ss) / n * 2f - 1f, y = (py + (sy + 0.5f) / ss) / n * 2f - 1f;
                        if (IconInside(kind, x, y)) hits++;
                    }
                tex.SetPixel(px, py, new Color(1, 1, 1, hits / (float)(ss * ss)));
            }
        tex.Apply();
        sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        icons[kind] = sprite;
        return sprite;
    }

    // x and y go from -1 (left / bottom) to 1 (right / top).
    static bool IconInside(string kind, float x, float y)
    {
        switch (kind)
        {
            case "dot": return x * x + y * y <= 0.96f;
            case "heart":
            {
                float hx = x * 1.2f, hy = y * 1.3f + 0.2f, q = hx * hx + hy * hy - 1f;
                return q * q * q - hx * hx * hy * hy * hy <= 0f;
            }
            case "check": return Mathf.Min(Segment(x, y, -0.6f, 0.05f, -0.15f, -0.45f), Segment(x, y, -0.15f, -0.45f, 0.65f, 0.5f)) < 0.17f;
            case "tip": return y <= 1f && Mathf.Abs(x) <= (y + 1f) / 2f;
            case "lotus":   // Added (2026-12-25): a Khmer lotus bud (kbach), pointing up, with two side petals and a base
                return Lens(x, y, 0f, 0.12f, 0f, 0.8f, 0.36f)
                    || Lens(x, y, -0.42f, -0.18f, -0.75f, 0.52f, 0.2f) || Lens(x, y, 0.42f, -0.18f, 0.75f, 0.52f, 0.2f)
                    || (y >= -0.88f && y <= -0.7f && Mathf.Abs(x) <= 0.5f);
            case "speaker":
            case "mute":
            {
                bool body = x >= -0.8f && x <= -0.35f && Mathf.Abs(y) <= 0.28f;
                bool cone = x >= -0.36f && x <= 0.1f && Mathf.Abs(y) <= 0.28f + (x + 0.36f) * 1.25f;
                if (body || cone) return true;
                if (kind == "mute") return Mathf.Min(Segment(x, y, 0.35f, -0.3f, 0.85f, 0.3f), Segment(x, y, 0.35f, 0.3f, 0.85f, -0.3f)) < 0.09f;
                float r = Mathf.Sqrt((x - 0.05f) * (x - 0.05f) + y * y);
                bool front = x > 0.2f && Mathf.Abs(y) < (x - 0.05f) * 1.2f;
                return front && (Mathf.Abs(r - 0.45f) < 0.08f || Mathf.Abs(r - 0.78f) < 0.08f);
            }
        }
        return false;
    }

    // Added (2026-12-25): a pointed petal (two circles overlapping) centred at (cx, cy), turned by angle
    // radians from pointing up, with half length l and half width w.
    static bool Lens(float x, float y, float cx, float cy, float angle, float l, float w)
    {
        float dx = x - cx, dy = y - cy, c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        float u = dx * c - dy * s, v = dx * s + dy * c;   // v runs along the petal
        float r = (l * l + w * w) / (2f * w), off = r - w;
        return (u - off) * (u - off) + v * v <= r * r && (u + off) * (u + off) + v * v <= r * r;
    }

    static float Segment(float x, float y, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
        float ex = x - (ax + t * dx), ey = y - (ay + t * dy);
        return Mathf.Sqrt(ex * ex + ey * ey);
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

    /// Changed (redesign): a carved frame like temple stone. Rounded sandstone edge, jungle-green fill,
    /// a thin inner line, and small stone gems on the corners of big panels. Children go on the returned transform.
    public static RectTransform Framed(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color border, out Image frame)
    {
        frame = Round(Img(name, parent, anchor, pos, size, border), 14);
        var sh = frame.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(0, -6);
        Inset(Round(Img("Fill", frame.transform, Center, Vector2.zero, Vector2.zero, GameUI.PanelFill), 12).rectTransform, 2);
        if (size.y >= 60) Inset(Ring(Img("Line", frame.transform, Center, Vector2.zero, Vector2.zero, WithAlpha(border, 0.4f)), 9).rectTransform, 5);
        if (size.y > 100)
        {
            // Changed (2026-12-25): lotus buds point out of the corners (was a plain diamond), and a lotus
            // crest sits in the middle of the top edge, like the carved kbach on temple lintels.
            var corners = new[] { TL, TR, BL, BR };
            float[] turn = { 45f, -45f, 135f, -135f };
            for (int i = 0; i < 4; i++)
            {
                var bud = Img("Lotus", frame.transform, corners[i], Vector2.zero, new Vector2(18, 18), border);
                bud.sprite = Icon("lotus");
                bud.rectTransform.pivot = Center;
                bud.rectTransform.localEulerAngles = new Vector3(0, 0, turn[i]);
            }
            var gap = Round(Img("CrestGap", frame.transform, TC, Vector2.zero, new Vector2(40, 8), GameUI.PanelFill), 4);
            gap.rectTransform.pivot = Center;
            var crest = Img("Crest", frame.transform, TC, new Vector2(0, 4), new Vector2(24, 24), border);
            crest.sprite = Icon("lotus");
            crest.rectTransform.pivot = Center;
        }
        return frame.rectTransform;
    }

    public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    static readonly Dictionary<int, Sprite> roundFill = new Dictionary<int, Sprite>(), roundRing = new Dictionary<int, Sprite>();
    /// Gives an Image rounded corners (a 9-sliced sprite made in code). Returns the same Image.
    public static Image Round(Image img, int radius) => UseSprite(img, RoundSprite(radius, false, roundFill));
    /// Like Round, but only a 1 px outline.
    public static Image Ring(Image img, int radius) => UseSprite(img, RoundSprite(radius, true, roundRing));

    static Image UseSprite(Image img, Sprite sprite)
    {
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        return img;
    }

    static Sprite RoundSprite(int r, bool ring, Dictionary<int, Sprite> cache)
    {
        if (cache.TryGetValue(r, out var sprite) && sprite) return sprite;
        int n = r * 2 + 4;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
            {
                // distance outside the rounded rectangle (negative = inside), anti-aliased over 1 px
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - r), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - r), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                float a = Mathf.Clamp01(0.5f - d);
                if (ring) a = Mathf.Min(a, Mathf.Clamp01(d + 1.5f));
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
        cache[r] = sprite;
        return sprite;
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
        t.gameObject.AddComponent<LocText>();   // Added: shows the Khmer picture when the interface language is Khmer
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

    public static readonly Color ButtonFill = GameUI.Hex("#1F2A1F"), DarkText = GameUI.Hex("#1B140A");

    /// Changed (redesign): rounded button. Primary = gold, other = dark green with a light outline.
    /// key = a small key hint on the right, like "ENTER" (empty = none).
    public static Button Btn(TMP_FontAsset font, string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
        string label, bool primary, float fontSize = 24, string key = "")
    {
        var img = Round(Img(name, parent, anchor, pos, size, primary ? GameUI.Gold : ButtonFill), 12);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var sh = img.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.35f);
        sh.effectDistance = new Vector2(0, -4);
        Inset(Ring(Img("Outline", img.transform, Center, Vector2.zero, Vector2.zero, WithAlpha(GameUI.Cream, primary ? 0f : 0.25f)), 12).rectTransform, 0);
        var t = Txt(font, "Text", img.transform, Center, Vector2.zero, Vector2.zero, label, fontSize,
            primary ? DarkText : GameUI.Cream, TextAlignmentOptions.Center, true);
        Stretch(t.rectTransform);
        t.characterSpacing = 2;
        if (!string.IsNullOrEmpty(key))
        {
            var chip = Ring(Img("Key", img.transform, new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(key.Length * 8 + 14, 20),
                WithAlpha(primary ? DarkText : GameUI.Cream, 0.6f)), 5);
            var k = Txt(font, "KeyText", chip.transform, Center, Vector2.zero, Vector2.zero, key, 11,
                WithAlpha(primary ? DarkText : GameUI.Cream, 0.75f), TextAlignmentOptions.Center, true);
            Stretch(k.rectTransform);
        }
        return b;
    }
}

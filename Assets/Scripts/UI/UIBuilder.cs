using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// Builds the start-menu UI by code (Canvas, EventSystem, title, name box, difficulty buttons, PLAY)
/// and wires it to StartMenu. Put this on any empty GameObject.
/// Needs TMP Essentials: Window > TextMeshPro > Import TMP Essential Resources.
/// Only depends on StartMenu.cs.
public class UIBuilder : MonoBehaviour
{
    public TMP_FontAsset font;                    
    public string title = "KUN LBOKATOR";
    public string subtitle = "SPIRIT OF ANGKOR";
    public Color panelColor = new Color(0.10f, 0.07f, 0.16f, 0.95f);   
    public Color accent = new Color(1f, 0.8f, 0.2f);                  
    public bool freezeUntilPlay = true;
    public GameObject[] showOnPlay;
    void Awake() => Build();
    TMP_FontAsset resolvedFont;
    void Build()
    {
        resolvedFont = ResolveFont();
        EnsureEventSystem();

        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = Rect("MenuPanel", canvas.transform);
        Place(panel, 0, 0, 1, 1);
        panel.gameObject.AddComponent<Image>().color = panelColor;

        Label("Title", panel, title, 110, TextAlignmentOptions.Center, accent, 0.05f, 0.76f, 0.95f, 0.92f, true);
        Label("Subtitle", panel, subtitle, 52, TextAlignmentOptions.Center, Color.white, 0.05f, 0.68f, 0.95f, 0.76f);
        Label("NameLabel", panel, "PLAYER NAME", 34, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.7f), 0.3f, 0.60f, 0.7f, 0.66f);
        var input = MakeInput(panel, 0.35f, 0.52f, 0.65f, 0.60f);

        var bA = MakeButton(panel, "ApprenticeButton", "APPRENTICE", 0.17f, 0.38f, 0.37f, 0.48f);
        var bW = MakeButton(panel, "WarriorButton", "WARRIOR", 0.40f, 0.38f, 0.60f, 0.48f);
        var bG = MakeButton(panel, "GrandmasterButton", "GRANDMASTER", 0.63f, 0.38f, 0.83f, 0.48f);

        var desc = Label("ModeDescription", panel, "", 34, TextAlignmentOptions.Center, Color.white, 0.1f, 0.31f, 0.9f, 0.37f);
        var best = Label("BestScore", panel, "", 38, TextAlignmentOptions.Center, accent, 0.1f, 0.25f, 0.9f, 0.31f);
        var play = MakeButton(panel, "PlayButton", "PLAY", 0.40f, 0.10f, 0.60f, 0.21f, 64);
        Label("Hint", panel, "Type the word above each enemy to strike. Press ENTER at full Fury for TVEAR 12.",
              28, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.55f), 0.05f, 0.02f, 0.95f, 0.07f);

        // StartMenu goes on the Canvas so it stays active when the panel is hidden
        var sm = canvasGO.AddComponent<StartMenu>();
        sm.freezeUntilPlay = freezeUntilPlay;
        sm.showOnPlay = showOnPlay;
        sm.menuPanel = panel.gameObject;
        sm.playButton = play;
        sm.apprenticeButton = bA;
        sm.warriorButton = bW;
        sm.grandmasterButton = bG;
        sm.nameInput = input;
        sm.modeDescriptionText = desc;
        sm.bestScoreText = best;
        sm.selectedColor = accent;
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

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Place(RectTransform r, float x0, float y0, float x1, float y1)
    {
        r.anchorMin = new Vector2(x0, y0);
        r.anchorMax = new Vector2(x1, y1);
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    TextMeshProUGUI Label(string name, Transform parent, string text, float size, TextAlignmentOptions align,
                          Color color, float x0, float y0, float x1, float y1, bool bold = false)
    {
        var r = Rect(name, parent);
        Place(r, x0, y0, x1, y1);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (resolvedFont) t.font = resolvedFont;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string name, string text, float x0, float y0, float x1, float y1, float size = 38)
    {
        var r = Rect(name, parent);
        Place(r, x0, y0, x1, y1);
        var img = r.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Label("Text", r, text, size, TextAlignmentOptions.Center, new Color(0.1f, 0.07f, 0.16f), 0f, 0f, 1f, 1f, true);
        return b;
    }

    TMP_InputField MakeInput(Transform parent, float x0, float y0, float x1, float y1)
    {
        var root = Rect("NameInput", parent);
        Place(root, x0, y0, x1, y1);
        var img = root.gameObject.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0.14f);

        var viewport = Rect("Viewport", root);
        Place(viewport, 0, 0, 1, 1);
        viewport.offsetMin = new Vector2(24, 6);
        viewport.offsetMax = new Vector2(-24, -6);
        viewport.gameObject.AddComponent<RectMask2D>();

        var text = Label("Text", viewport, "", 42, TextAlignmentOptions.Center, Color.white, 0, 0, 1, 1);
        var hint = Label("Placeholder", viewport, "TYPE YOUR NAME", 42, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.4f), 0, 0, 1, 1);
        hint.fontStyle = FontStyles.Italic;

        var field = root.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = viewport;
        field.textComponent = text;
        field.placeholder = hint;
        field.targetGraphic = img;
        return field;
    }
}
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Language { English, Khmer }

// NEW SCRIPT: the interface language (menus, HUD, messages, facts), picked on the start menu.
// This is separate from the typing practice language (StartMenu.Typing).
//
// The texts are in Assets/Resources/KunKhmer/ui_text.txt (key, English, Khmer).
// TextMeshPro cannot draw Khmer correctly, so each Khmer text is a picture in
// Assets/Resources/KunKhmer/ui/<key>.png, made by Tools/KhmerText/make_khmer_ui.py.
//
// Every text made with UIKit.Txt gets a LocText. When the text matches an English line of
// ui_text.txt and the language is Khmer, LocText shows the Khmer picture in its place.
public static class Lang
{
    const string SaveKey = "kls_ui_language";
    public const int RenderSize = 64;   // font size the pictures were drawn at (same as KhmerWords)

    static Language? current;
    public static Language Current => current ??= (Language)PlayerPrefs.GetInt(SaveKey, (int)Language.Khmer);

    static Dictionary<string, string> keyOfEnglish;
    static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();

    public static void Set(Language language)
    {
        current = language;
        PlayerPrefs.SetInt(SaveKey, (int)language);   // every LocText notices the change on the next frame
    }

    /// The key of an English interface text, or null if it is not in ui_text.txt (names, numbers...).
    public static string KeyOf(string english)
    {
        if (keyOfEnglish == null) Load();
        return english != null && keyOfEnglish.TryGetValue(english, out var key) ? key : null;
    }

    /// The Khmer picture for a key, or null if it is missing.
    public static Texture2D Picture(string key)
    {
        if (key == null) return null;
        if (!pictures.TryGetValue(key, out var picture))
        {
            picture = Resources.Load<Texture2D>("KunKhmer/ui/" + key);
            if (picture == null) Debug.LogWarning("Lang: missing picture Resources/KunKhmer/ui/" + key + ".png");
            pictures[key] = picture;
        }
        return picture;
    }

    static void Load()
    {
        keyOfEnglish = new Dictionary<string, string>();
        var file = Resources.Load<TextAsset>("KunKhmer/ui_text");
        if (file == null) { Debug.LogWarning("Lang: Resources/KunKhmer/ui_text.txt is missing, so the game stays in English."); return; }
        foreach (var line in file.text.Split('\n'))
        {
            if (line.StartsWith("#")) continue;
            var cols = line.TrimEnd('\r').Split('\t');
            if (cols.Length >= 3 && cols[0].Length > 0) keyOfEnglish[cols[1]] = cols[0];
        }
    }
}

/// Shows the Khmer picture of its text when the language is Khmer. Added by UIKit.Txt.
[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    TMP_Text text;
    RawImage picture;
    TMP_InputField field;   // set when this text is an input field's placeholder
    string shownText;
    Language shownLanguage;
    bool showingPicture;

    void Awake() => text = GetComponent<TMP_Text>();

    void Start()
    {
        // In Start, because UIBuilder adds the input field after its placeholder text.
        field = GetComponentInParent<TMP_InputField>();
        if (field && field.placeholder != text) field = null;
        shownText = null;
    }

    void OnEnable() => shownText = null;   // refresh on the next frame

    void LateUpdate()
    {
        if (text.text != shownText || Lang.Current != shownLanguage) Refresh();
        if (!showingPicture) return;
        Color color = text.color;
        if (field)
        {
            color.a = 1f;   // Changed: Refresh hides the English hint with alpha 0, which hid this Khmer hint too
            picture.enabled = string.IsNullOrEmpty(field.text);
        }
        picture.color = color;
    }

    void Refresh()
    {
        shownText = text.text;
        shownLanguage = Lang.Current;
        string key = Lang.KeyOf(shownText);
        bool alwaysKhmer = shownText.Length > 0 && KhmerWords.IsKhmer(shownText[0]);   // e.g. the "ខ្មែរ" language button
        Texture2D tex = key != null && (alwaysKhmer || Lang.Current == Language.Khmer) ? Lang.Picture(key) : null;

        showingPicture = tex != null;
        if (field) text.alpha = showingPicture ? 0f : 1f;   // the input field switches its placeholder on and off itself
        else text.enabled = !showingPicture;
        if (!showingPicture)
        {
            if (picture) picture.enabled = false;
            return;
        }

        if (!picture)
        {
            picture = new GameObject("Khmer", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.rectTransform.SetParent(transform, false);
            picture.raycastTarget = false;
        }
        picture.enabled = true;
        picture.texture = tex;

        // Changed (2026-12-25): Khmer is drawn a bit bigger than the English text (KhmerWords.Scale) so small
        // labels stay readable, then shrunk to fit the box width (and height, for long texts).
        var box = ((RectTransform)transform).rect;
        float size = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
        float h = tex.height * size * KhmerWords.Scale / Lang.RenderSize, w = tex.width * h / tex.height;
        float maxW = Mathf.Max(1f, box.width - text.margin.x - text.margin.z);
        float maxH = Mathf.Max(box.height, size * 1.6f);
        if (w > maxW) { h *= maxW / w; w = maxW; }
        if (h > maxH) { w *= maxH / h; h = maxH; }

        float ax = text.horizontalAlignment == HorizontalAlignmentOptions.Left ? 0f :
                   text.horizontalAlignment == HorizontalAlignmentOptions.Right ? 1f : 0.5f;
        float ay = text.verticalAlignment == VerticalAlignmentOptions.Top ? 1f :
                   text.verticalAlignment == VerticalAlignmentOptions.Bottom ? 0f : 0.5f;
        var rt = picture.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
        rt.anchoredPosition = new Vector2(ax == 0f ? text.margin.x : ax == 1f ? -text.margin.z : 0f, 0f);
        rt.sizeDelta = new Vector2(w, h);
    }
}

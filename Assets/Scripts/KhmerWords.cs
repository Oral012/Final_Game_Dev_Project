using System.Collections.Generic;
using System.Text;
using UnityEngine;

// NEW SCRIPT: pictures of the Khmer enemy words, for Khmer typing practice.
//
// Why pictures: TextMeshPro cannot place Khmer vowels and stacked consonants correctly
// (https://issuetracker.unity3d.com/issues/khmer-is-displayed-wrong-when-used-in-the-text-field),
// so every Khmer word in the word list is drawn correctly by Tools/KhmerText/make_khmer_images.py
// and saved in Assets/Resources/KunKhmer/words/.
//
// File name rule: "w" + the 4-digit hex code of every character.  ខ្លា -> w178117D2179B17B6.png
// The Python script uses the same rule, so the two always match.
public static class KhmerWords
{
    public const int RenderSize = 64;   // font size the pictures were drawn at
    public const float Scale = 1.25f;   // Added: Khmer is drawn 25% bigger than Latin text of the same size, so it reads as clearly

    private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();

    // Added (2026-12-25): where each typed character of a word ends, as a fraction of the picture width
    // (Resources/KunKhmer/word_progress.txt, made by make_khmer_images.py). A character counts once its
    // whole syllable is typed, because vowels like េ are drawn before their consonant.
    private static Dictionary<string, float[]> progress;
    private static readonly Dictionary<string, Texture2D> keyPictures = new Dictionary<string, Texture2D>();
    private const char Coeng = '\u17D2', DottedCircle = '\u25CC';

    /// How much of the word's picture is typed (0-1) after `typed` characters.
    public static float TypedFraction(string word, int typed)
    {
        if (string.IsNullOrEmpty(word) || typed <= 0) return 0f;
        if (typed >= word.Length) return 1f;
        if (progress == null)
        {
            progress = new Dictionary<string, float[]>();
            TextAsset file = Resources.Load<TextAsset>("KunKhmer/word_progress");
            if (file != null)
            {
                foreach (string line in file.text.Split('\n'))
                {
                    string[] cols = line.TrimEnd('\r').Split('\t');
                    if (cols.Length != 2 || line.StartsWith("#")) continue;
                    string[] parts = cols[1].Split(',');
                    float[] ends = new float[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                        float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ends[i]);
                    progress[cols[0]] = ends;
                }
            }
        }
        return progress.TryGetValue(Name("w", word), out float[] e) && typed - 1 < e.Length ? e[typed - 1] : 0f;
    }

    /// Picture of the key to press after `typed` characters (the subscript key ្ is shown with its consonant), or null.
    public static Texture2D NextKeyPicture(string word, int typed)
    {
        if (string.IsNullOrEmpty(word) || typed < 0 || typed >= word.Length || !IsKhmer(word[0])) return null;
        char c = word[typed];
        string key = c == Coeng && typed + 1 < word.Length ? "" + DottedCircle + c + word[typed + 1]
                   : IsMark(c) ? "" + DottedCircle + c
                   : c.ToString();
        string name = Name("k", key);
        if (!keyPictures.TryGetValue(name, out Texture2D picture))
        {
            picture = Resources.Load<Texture2D>("KunKhmer/keys/" + name);
            keyPictures[name] = picture;
        }
        return picture;
    }

    // vowel signs, signs and the subscript key (same rule as make_khmer_images.py)
    private static bool IsMark(char c) => (c >= '\u17B6' && c <= '\u17D3') || c == '\u17DD';

    private static string Name(string prefix, string text)
    {
        StringBuilder key = new StringBuilder(prefix);
        foreach (char c in text) key.Append(((int)c).ToString("X4"));
        return key.ToString();
    }

    public static bool IsKhmer(char c)
    {
        return c >= '\u1780' && c <= '\u17FF';
    }

    /// The picture for a Khmer word, or null if the word is not Khmer or has no picture.
    public static Texture2D WordPicture(string word)
    {
        if (string.IsNullOrEmpty(word) || !IsKhmer(word[0]))
        {
            return null;
        }

        if (!pictures.TryGetValue(word, out Texture2D picture))
        {
            string key = Name("w", word);   // Changed: same rule, now shared with the progress and key pictures
            picture = Resources.Load<Texture2D>("KunKhmer/words/" + key);
            if (picture == null)
            {
                Debug.LogWarning("KhmerWords: missing picture Resources/KunKhmer/words/" + key + ".png for " + word);
            }
            pictures[word] = picture;
        }
        return picture;
    }
}

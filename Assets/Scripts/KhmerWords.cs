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

    private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();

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
            StringBuilder key = new StringBuilder("w");
            foreach (char c in word)
            {
                key.Append(((int)c).ToString("X4"));
            }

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

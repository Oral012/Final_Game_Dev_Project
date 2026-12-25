"""Draws every Khmer word in the word list as a PNG, for Khmer typing practice.

Why: Unity's TextMeshPro cannot place Khmer vowels and stacked consonants correctly,
so the game shows each Khmer enemy word as a picture. Run this again after changing the word list.

Usage (from this folder):
    python make_khmer_images.py "<project>/Assets/WordList/Bokator_Khmer_Word_Bank_Bilingual-v2.csv" "<project>/Assets/Resources/KunKhmer"
Needs: pip install pillow   (with Raqm text shaping)

Writes, inside the KunKhmer folder:
  words/w<hex>.png   one picture per word, white on transparent so the game can tint it.
                     File name: "w" + 4-digit hex code of every character (same rule as KhmerWords.cs).
  keys/k<hex>.png    the "next key" hint pictures: every character used, with a dotted circle under
                     vowel signs and marks, and the subscript key ្ shown together with its consonant.
  word_progress.txt  for every word: where each typed character ends, as a fraction of the picture
                     width, so the game can colour the typed part gold.
Changed (2026-12-25): pictures are cut to the ink, so stacked letters and low vowels are never cut off
(18 words were cut before), and the progress file and key pictures were added.
"""
import csv, os, sys
from PIL import Image, ImageDraw, ImageFont, features

HERE = os.path.dirname(os.path.abspath(__file__))
RENDER_SIZE = 64   # must match KhmerWords.RenderSize
PAD = 3            # transparent pixels kept around the ink
DOTTED = "\u25CC"
COENG = "\u17D2"

def hex_name(prefix, text):
    return prefix + "".join("%04X" % ord(c) for c in text) + ".png"

def is_mark(c):
    # vowel signs, signs and the subscript key: drawn on a dotted circle when shown alone
    return "\u17B6" <= c <= "\u17D3" or c == "\u17DD"

def draw_cropped(font, text):
    """Draws text on a roomy canvas and cuts it to the ink. Returns (image, left x of the text in the image)."""
    margin = RENDER_SIZE
    w = int(font.getlength(text, language="km")) + 2 * margin
    h = 3 * RENDER_SIZE
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    ImageDraw.Draw(img).text((margin, margin // 2), text, font=font, fill=(255, 255, 255, 255), language="km")
    box = img.getchannel("A").getbbox()
    assert box and box[1] > 0 and box[3] < h and box[0] > 0 and box[2] < w, "ink touches the canvas edge: " + text
    left, top, right, bottom = box[0] - PAD, box[1] - PAD, box[2] + PAD, box[3] + PAD
    return img.crop((left, top, right, bottom)), margin - left

def starts_syllable(word, i):
    """True when word[i] begins a new syllable: a consonant or independent vowel not under the subscript key."""
    c = word[i]
    return ("\u1780" <= c <= "\u17B3") and word[i - 1] != COENG

def key_text(word, i):
    """The hint for the character at i: the subscript key goes with the consonant after it."""
    c = word[i]
    if c == COENG and i + 1 < len(word):
        return DOTTED + c + word[i + 1]
    return DOTTED + c if is_mark(c) else c

def main(word_csv, out_dir):
    if not features.check("raqm"):
        sys.exit("Pillow has no Raqm support, so Khmer would be drawn wrong. Install libraqm and try again.")
    words_dir, keys_dir = os.path.join(out_dir, "words"), os.path.join(out_dir, "keys")
    os.makedirs(words_dir, exist_ok=True)
    os.makedirs(keys_dir, exist_ok=True)
    font = ImageFont.truetype(os.path.join(HERE, "fonts", "KantumruyPro-Bold.ttf"), RENDER_SIZE,
                              layout_engine=ImageFont.Layout.RAQM)
    words = set()
    with open(word_csv, encoding="utf-8-sig") as f:
        for row in csv.reader(f):
            if len(row) >= 4 and row[0] != "enemy_type" and row[3].strip():
                words.add(row[3].strip().strip('"'))
    progress, keys = [], set()
    for word in sorted(words):
        img, x0 = draw_cropped(font, word)
        img.save(os.path.join(words_dir, hex_name("w", word)))
        # A letter is gold once its whole syllable (consonant + subscripts + vowels + signs) is typed,
        # because a vowel like េ is drawn before its consonant, so single keys can't be cut left to right.
        ends, done = [], 0.0
        for i in range(1, len(word) + 1):
            if i == len(word) or starts_syllable(word, i):
                done = max(done, min(1.0, (x0 + font.getlength(word[:i], language="km")) / img.width))
            ends.append(1.0 if i == len(word) else done)
        progress.append(hex_name("w", word)[:-4] + "\t" + ",".join("%.3f" % e for e in ends))
        keys.update(key_text(word, i) for i in range(len(word)))
    for k in sorted(keys):
        draw_cropped(font, k)[0].save(os.path.join(keys_dir, hex_name("k", k)))
    with open(os.path.join(out_dir, "word_progress.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("# Made by Tools/KhmerText/make_khmer_images.py. Picture name<TAB>where each typed character ends (0-1)\n")
        f.write("\n".join(progress) + "\n")
    print("Wrote %d word pictures, %d key pictures and word_progress.txt to %s" % (len(words), len(keys), out_dir))

if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])

"""Draws every Khmer word in the word list as a PNG, for Khmer typing practice.

Why: Unity's TextMeshPro cannot place Khmer vowels and stacked consonants correctly,
so the game shows each Khmer enemy word as a picture. Run this again after changing the word list.

Usage (from this folder):
    python make_khmer_images.py "<project>/Assets/WordList/Bokator_Khmer_Word_Bank_Bilingual-v2.csv" "<project>/Assets/Resources/KunKhmer/words"
Needs: pip install pillow   (with Raqm text shaping)
Words are white on transparent so the game can tint them.
File name: "w" + 4-digit hex code of every character (same rule as KhmerWords.cs).
"""
import csv, os, sys
from PIL import Image, ImageDraw, ImageFont, features

HERE = os.path.dirname(os.path.abspath(__file__))
RENDER_SIZE = 64   # must match KhmerWords.RenderSize

def file_name(word):
    return "w" + "".join("%04X" % ord(c) for c in word) + ".png"

def main(word_csv, out_dir):
    if not features.check("raqm"):
        sys.exit("Pillow has no Raqm support, so Khmer would be drawn wrong. Install libraqm and try again.")
    os.makedirs(out_dir, exist_ok=True)
    font = ImageFont.truetype(os.path.join(HERE, "fonts", "KantumruyPro-Bold.ttf"), RENDER_SIZE,
                              layout_engine=ImageFont.Layout.RAQM)
    ascent, descent = font.getmetrics()
    words = []
    with open(word_csv, encoding="utf-8-sig") as f:
        for row in csv.reader(f):
            if len(row) >= 4 and row[0] != "enemy_type" and row[3].strip():
                words.append(row[3].strip().strip('"'))
    for word in sorted(set(words)):
        img = Image.new("RGBA", (int(font.getlength(word)) + 4, ascent + descent), (255, 255, 255, 0))
        ImageDraw.Draw(img).text((2, 0), word, font=font, fill=(255, 255, 255, 255), language="km")
        img.save(os.path.join(out_dir, file_name(word)))
    print("Wrote %d word pictures to %s" % (len(set(words)), out_dir))

if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])

"""Draws the Khmer interface texts (menus, HUD, messages, facts) as PNG pictures.

Why: Unity's TextMeshPro cannot place Khmer vowels and stacked consonants correctly,
so the game shows Khmer interface text as pictures. Run this again after changing ui_text.txt.

Usage (from this folder):
    python make_khmer_ui.py "<project>/Assets/Resources/KunKhmer/ui_text.txt" "<project>/Assets/Resources/KunKhmer/ui"
Needs: pip install pillow   (with Raqm text shaping)
Pictures are white on transparent so the game can tint them. File name = the key + ".png".
In the Khmer column, | starts a new line (lines are centred; start the column with < to line them up on the left).
Start the column with ~ to fill each line up to WRAP_WIDTH and break only at a space or | (left-aligned; used for the facts).
Changed (2026-12-25): pictures are cut to the ink, with more room between lines, so nothing is cut off.
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont, features

HERE = os.path.dirname(os.path.abspath(__file__))
RENDER_SIZE = 64    # must match Lang.RenderSize
LINE_PITCH = 92     # distance between lines: low vowels of one line never touch the next line
PAD = 3
WRAP_WIDTH = 2000  # about the width of the "Did you know?" box at size 64 (476 px at 12 pt x 1.25)

def wrap(font, text):
    lines, line = [], ""
    for word in text.split(" "):
        test = word if not line else line + " " + word
        # never break before a number, so "ទី ២" or "ឆ្នាំ ២០២៣" stays on one line
        if line and not word[:1].isdigit() and font.getlength(test, language="km") > WRAP_WIDTH:
            lines.append(line)
            line = word
        else:
            line = test
    return lines + [line]

def main(table, out_dir):
    if not features.check("raqm"):
        sys.exit("Pillow has no Raqm support, so Khmer would be drawn wrong. Install libraqm and try again.")
    os.makedirs(out_dir, exist_ok=True)
    font = ImageFont.truetype(os.path.join(HERE, "fonts", "KantumruyPro-Bold.ttf"), RENDER_SIZE,
                              layout_engine=ImageFont.Layout.RAQM)
    margin = RENDER_SIZE
    count = 0
    with open(table, encoding="utf-8-sig") as f:
        for row in f:
            cols = row.rstrip("\r\n").split("\t")
            if row.startswith("#") or len(cols) < 3 or not cols[2].strip():
                continue
            text = cols[2].strip()
            left = text.startswith("<") or text.startswith("~")   # Added: left-aligned lines, for left-aligned texts in the game
            key, lines = cols[0], text.lstrip("<").split("|")
            if text.startswith("~"):   # Added (2026-12-25): fill the line before breaking, so no space is wasted
                lines = wrap(font, text[1:].replace("|", " "))
            widths = [int(font.getlength(l, language="km")) for l in lines]
            w, h = max(widths) + 2 * margin, LINE_PITCH * len(lines) + 2 * margin
            img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
            draw = ImageDraw.Draw(img)
            for i, (l, lw) in enumerate(zip(lines, widths)):
                draw.text((margin if left else (w - lw) // 2, margin + i * LINE_PITCH), l, font=font, fill=(255, 255, 255, 255), language="km")
            box = img.getchannel("A").getbbox()
            assert box and box[0] > 0 and box[1] > 0 and box[2] < w and box[3] < h, "ink touches the edge: " + key
            img.crop((box[0] - PAD, box[1] - PAD, box[2] + PAD, box[3] + PAD)).save(os.path.join(out_dir, key + ".png"))
            count += 1
    print("Wrote %d interface pictures to %s" % (count, out_dir))

if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])

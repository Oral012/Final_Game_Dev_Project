"""Draws every Khmer word in the word list as a PNG, for Khmer typing practice.

Why: Unity's TextMeshPro cannot place Khmer vowels and stacked consonants correctly,
so the game shows each Khmer enemy word as a picture. Run this again after changing the word list.

Usage (from this folder):
    python make_khmer_images.py "<project>/Assets/WordList/Bokator_Khmer_Word_Bank_Bilingual-v2.csv" "<project>/Assets/Resources/KunKhmer"
Needs: pip install pillow uharfbuzz freetype-py   (Pillow with Raqm text shaping)

Writes, inside the KunKhmer folder:
  words/w<hex>.png   one picture per word, white on transparent so the game can tint it.
                     File name: "w" + 4-digit hex code of every character (same rule as KhmerWords.cs).
  keys/k<hex>.png    the "next key" hint pictures: every character used, with a dotted circle under
                     vowel signs and marks, and the subscript key ្ shown together with its consonant.
  word_progress.txt  for every word: where each typed character ends, as a fraction of the picture
                     width (older way of showing progress, kept as a fallback).
  order/o<hex>.png   Added (2026-12-26): the "order map" of every word. Alpha is the ink; the red value
                     says which character of the word drew that pixel (1 = first character), so the game
                     can turn each letter gold the moment its key is typed, like the English words.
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

COENG_CP = 0x17D2

def order_maps(font_path):
    """Returns a function word -> RGBA image (red = 1-based character index, alpha = ink).
    HarfBuzz shapes the word like Pillow does; FreeType draws each glyph on its own, so every pixel
    knows which glyph, and so which typed character, it belongs to."""
    import numpy as np, uharfbuzz as hb, freetype
    hbfont = hb.Font(hb.Face(hb.Blob.from_file_path(font_path)))
    hbfont.scale = (RENDER_SIZE * 64, RENDER_SIZE * 64)
    ft = freetype.Face(font_path)
    ft.set_char_size(RENDER_SIZE * 64)
    char_of_glyph, glyph_of_char = {}, {}
    for cp, gid in ft.get_chars():
        char_of_glyph.setdefault(gid, cp)
        glyph_of_char.setdefault(cp, gid)

    def parts(gid):
        # a ligature glyph such as "uni178117B6" (ខ + ា drawn as one shape) -> [0x1781, 0x17B6]
        name = ft.get_glyph_name(gid).decode().split(".")[0]   # "uni179417B6.post_" -> "uni179417B6"
        if name.startswith("uni") and len(name) > 7 and (len(name) - 3) % 4 == 0:
            try:
                return [int(name[k:k + 4], 16) for k in range(3, len(name), 4)]
            except ValueError:
                pass
        return None

    def owners(word, infos):
        # Khmer joins a syllable into one HarfBuzz cluster, so split it again by hand.
        out, taken = [None] * len(infos), set()

        def find(c, start, after=-1):
            return next((j for j in range(max(start, after + 1), len(word)) if ord(word[j]) == c and j not in taken), None)

        # 1. ligature glyphs, e.g. "uni178117B6" (ខ + ា as one shape) or "uni17D21793" (subscript ន)
        for i, g in enumerate(infos):
            lig = None if g.codepoint in char_of_glyph else parts(g.codepoint)
            if not lig:
                continue
            if lig[0] == COENG_CP and len(lig) == 2:
                j = find(COENG_CP, g.cluster)
                if j is not None and j + 1 < len(word) and ord(word[j + 1]) == lig[1]:
                    out[i] = j + 1   # a subscript appears when the consonant after ្ is typed
                    taken.update((j, j + 1))
                continue
            first = find(lig[0], g.cluster)
            last = find(lig[-1], g.cluster, first) if first is not None else None
            if last is not None:
                out[i] = (first, last, glyph_of_char.get(lig[0]), glyph_of_char.get(lig[-1]))
                taken.update((first, last))
        # 2. the rest, one cluster at a time: a plain glyph belongs to its own character, a subscript form
        #    to the consonant after ្, anything left to a free character (e.g. the second half of ៀ)
        starts = sorted(set(g.cluster for g in infos)) + [len(word)]
        for a, b in zip(starts, starts[1:]):
            glyphs = [i for i, g in enumerate(infos) if g.cluster == a and out[i] is None]
            free, left = [j for j in range(a, b) if j not in taken], []
            for i in glyphs:
                cp = char_of_glyph.get(infos[i].codepoint)
                j = next((j for j in free if ord(word[j]) == cp), None)
                if j is None:
                    left.append(i)
                else:
                    out[i] = j
                    free.remove(j)
            subscripts = [j + 1 for j in range(a, b - 1) if ord(word[j]) == COENG_CP and j + 1 in free]
            for i in left:
                if subscripts:
                    out[i] = subscripts.pop(0)
                    free.remove(out[i])
            for i in glyphs:
                if out[i] is None:
                    out[i] = free.pop(0) if free else b - 1
        return out

    def draw(word):
        buf = hb.Buffer()
        buf.add_codepoints([ord(c) for c in word])
        buf.guess_segment_properties()
        buf.cluster_level = hb.BufferClusterLevel.MONOTONE_CHARACTERS
        hb.shape(hbfont, buf, {})
        infos, pos = buf.glyph_infos, buf.glyph_positions
        w, h, base = sum(p.x_advance for p in pos) // 64 + 4 * RENDER_SIZE, 3 * RENDER_SIZE, 2 * RENDER_SIZE
        cover = np.zeros((len(infos), h, w), np.uint8)
        x, xs_of = RENDER_SIZE, []
        for i, (g, p) in enumerate(zip(infos, pos)):
            xs_of.append(x)
            ft.load_glyph(g.codepoint, freetype.FT_LOAD_DEFAULT | freetype.FT_LOAD_NO_HINTING)
            ft.glyph.render(freetype.FT_RENDER_MODE_NORMAL)
            bm = ft.glyph.bitmap
            if bm.width and bm.rows:
                ink = np.array(bm.buffer, np.uint8).reshape(bm.rows, bm.pitch)[:, :bm.width]
                gx = int(round(x + p.x_offset / 64)) + ft.glyph.bitmap_left
                gy = int(round(base - p.y_offset / 64)) - ft.glyph.bitmap_top
                cover[i, gy:gy + bm.rows, gx:gx + bm.width] = np.maximum(cover[i, gy:gy + bm.rows, gx:gx + bm.width], ink)
            x += p.x_advance / 64
        alpha, top_glyph = cover.max(0), cover.argmax(0)
        own = owners(word, infos)
        index = np.zeros((h, w), np.int32)
        for i, o in enumerate(own):
            here = top_glyph == i
            if isinstance(o, tuple):
                # split the shape in two columns: a spacing vowel such as ា keeps its own width on the right,
                # otherwise the first character keeps the width of its own glyph on the left
                first, last, plain_first, plain_last = o
                left = int(round(xs_of[i] + pos[i].x_offset / 64))
                ft.load_glyph(infos[i].codepoint, freetype.FT_LOAD_DEFAULT | freetype.FT_LOAD_NO_HINTING)
                ft.glyph.render(freetype.FT_RENDER_MODE_NORMAL)
                lig_right = left + ft.glyph.bitmap_left + ft.glyph.bitmap.width
                ft.load_glyph(plain_last, freetype.FT_LOAD_DEFAULT | freetype.FT_LOAD_NO_HINTING)
                ft.glyph.render(freetype.FT_RENDER_MODE_NORMAL)
                if ft.glyph.advance.x > 0:
                    edge = lig_right - ft.glyph.bitmap.width
                else:
                    ft.load_glyph(plain_first, freetype.FT_LOAD_DEFAULT | freetype.FT_LOAD_NO_HINTING)
                    ft.glyph.render(freetype.FT_RENDER_MODE_NORMAL)
                    edge = left + ft.glyph.bitmap_left + ft.glyph.bitmap.width
                cols = np.arange(w)[None, :]
                index[here & (cols < edge)] = first + 1
                index[here & (cols >= edge)] = last + 1
            else:
                index[here] = o + 1
        index = index * (alpha > 0)
        ys, xs = np.nonzero(alpha)
        t, b, l, r = ys.min() - PAD, ys.max() + 1 + PAD, xs.min() - PAD, xs.max() + 1 + PAD
        assert t > 0 and l > 0 and b < h and r < w, "ink touches the canvas edge: " + word
        assert set(np.unique(index[alpha > 0])) <= set(range(1, len(word) + 1))
        rgba = np.zeros((b - t, r - l, 4), np.uint8)
        rgba[..., 0] = index[t:b, l:r]
        rgba[..., 3] = alpha[t:b, l:r]
        return Image.fromarray(rgba, "RGBA")
    return draw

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
    order_dir = os.path.join(out_dir, "order")
    os.makedirs(order_dir, exist_ok=True)
    order = order_maps(os.path.join(HERE, "fonts", "KantumruyPro-Bold.ttf"))
    progress, keys = [], set()
    for word in sorted(words):
        img, x0 = draw_cropped(font, word)
        img.save(os.path.join(words_dir, hex_name("w", word)))
        order(word).save(os.path.join(order_dir, hex_name("o", word)))   # Added (2026-12-26)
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
    print("Wrote %d word pictures, %d order maps, %d key pictures and word_progress.txt to %s" % (len(words), len(words), len(keys), out_dir))

if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])

"""Builds the two heavier fonts that the game uses from the originals in tools/fonts/src.

    pip install fonttools freetype-py
    python3 tools/fonts/make_bold_fonts.py

GameTitle.ttf is Orbitron at weight 900. Unity cannot pick a weight from a variable font, so it drew the regular one.
GameText.ttf is Rajdhani Bold with thicker strokes, because Bold is the heaviest weight that Rajdhani has.
Both are renamed, as the Open Font License asks of modified fonts.
"""
import os
from ctypes import byref
import freetype
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "../../Assets/Resources/Fonts")
EXTRA_STROKE = 0.030  # of the em size
EXTRA_ADVANCE = 0.018


def rename(font, family):
    for r in list(font["name"].names):
        if r.nameID in (1, 3, 4, 6, 16):
            r.string = family
        elif r.nameID in (2, 17):
            r.string = "Regular"
        elif r.nameID in (21, 22, 25):
            font["name"].removeNames(nameID=r.nameID)


def title():
    font = instantiateVariableFont(TTFont(f"{HERE}/src/Orbitron.ttf"), {"wght": 900})
    rename(font, "GameTitle")
    font.save(f"{OUT}/GameTitle.ttf")


def text():
    path = f"{HERE}/src/Rajdhani-Bold.ttf"
    font, face = TTFont(path), freetype.Face(path)
    upem = font["head"].unitsPerEm
    glyf, hmtx = font["glyf"], font["hmtx"]
    stroke, advance = round(upem * EXTRA_STROKE), round(upem * EXTRA_ADVANCE)
    face.set_pixel_sizes(upem, upem)  # coordinates come back as 64ths of a font unit
    new = {}
    for gid, name in enumerate(font.getGlyphOrder()):
        face.load_glyph(gid, freetype.FT_LOAD_NO_HINTING)
        o = face.glyph.outline
        if not o.points:
            continue
        freetype.FT_Outline_Embolden(byref(o._FT_Outline), stroke * 64)
        pen = TTGlyphPen(None)
        # Embolden grows a glyph up and to the right. Centre it again, keeping the baseline overshoot even.
        shift_x, shift_y = -stroke / 2 + advance / 2, -stroke / 2
        pts = [(round(x / 64 + shift_x), round(y / 64 + shift_y)) for x, y in o.points]
        draw_contours(pen, pts, o.tags, o.contours)
        new[name] = pen.glyph()
    for name, g in new.items():
        glyf[name] = g
        g.recalcBounds(glyf)
        hmtx[name] = (hmtx[name][0] + advance, g.xMin)
    for tag in ("fpgm", "prep", "cvt ", "hdmx", "VDMX", "LTSH", "gasp", "DSIG"):
        if tag in font:
            del font[tag]
    font["OS/2"].usWeightClass = 800
    font["OS/2"].sCapHeight += stroke
    font["OS/2"].sxHeight += stroke
    rename(font, "GameText")
    font.save(f"{OUT}/GameText.ttf")


def draw_contours(pen, pts, tags, ends):
    start = 0
    for end in ends:
        p, on = pts[start:end + 1], [t & 1 for t in tags[start:end + 1]]
        start = end + 1
        if 1 not in on:
            pen.qCurveTo(*p, None)
            pen.closePath()
            continue
        k = on.index(1)
        p, on = p[k:] + p[:k], on[k:] + on[:k]
        pen.moveTo(p[0])
        off = []
        for q, is_on in list(zip(p, on))[1:] + [(p[0], 1)]:
            if not is_on:
                off.append(q)
            elif off:
                pen.qCurveTo(*off, q)
                off = []
            else:
                pen.lineTo(q)
        pen.closePath()


title()
text()

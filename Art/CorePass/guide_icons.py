"""Guide marker art: python guide_icons.py <repo root>   (needs cairocffi)
Writes 256 px PNGs to Assets/Resources/UI/Guide. All are white on clear so the game tints them, as UiGuild's marks are."""
import os, sys, math
import cairocffi as cairo
OUT = os.path.join(sys.argv[1], 'Assets', 'Resources', 'UI', 'Guide'); os.makedirs(OUT, exist_ok=True)
def poly(c, pts, close=True):
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; close and c.close_path()
def icon(name):
    def wrap(fn):
        s = cairo.ImageSurface(cairo.FORMAT_ARGB32, 256, 256); c = cairo.Context(s)
        c.set_source_rgba(1, 1, 1, 1); c.set_line_join(cairo.LINE_JOIN_MITER); c.set_line_cap(cairo.LINE_CAP_BUTT); fn(c)
        # clear pixels keep white colour, so bilinear edges do not darken
        import numpy as np
        from PIL import Image
        a = np.frombuffer(s.get_data(), np.uint8).reshape(256, 256, 4)[..., 3]
        px = np.full((256, 256, 4), 255, np.uint8); px[..., 3] = a; Image.fromarray(px, 'RGBA').save(os.path.join(OUT, name + '.png'))
    return wrap
def cut(c, fn):
    c.set_operator(cairo.OPERATOR_CLEAR); fn(); c.set_operator(cairo.OPERATOR_OVER); c.set_source_rgba(1, 1, 1, 1)
# The plate: the guild's split diamond with a three-step foot, pointing down at the thing it marks.
PLATE = [(128, 6), (232, 110), (196, 146), (184, 146), (184, 166), (164, 166), (164, 186), (148, 186), (128, 250), (108, 186), (92, 186), (92, 166), (72, 166), (72, 146), (60, 146), (24, 110)]
@icon('guide_plate')
def _(c): poly(c, PLATE); c.fill()
@icon('guide_rim')
def _(c): c.set_line_width(9); poly(c, [(128 + (x - 128) * .955, 122 + (y - 122) * .955) for x, y in PLATE]); c.stroke()
@icon('guide_shadow')
def _(c):
    for i in range(18):
        c.set_source_rgba(1, 1, 1, .045); k = .72 + i * .018; poly(c, [(128 + (x - 128) * k, 122 + (y - 122) * k) for x, y in PLATE]); c.fill()
@icon('guide_edge')
def _(c):                                   # points right; the game turns it toward an off-screen target
    poly(c, [(250, 128), (150, 40), (166, 104), (96, 104), (96, 116), (56, 116), (56, 140), (96, 140), (96, 152), (166, 152), (150, 216)]); c.fill()
# Glyphs: solid cut silhouettes that still read at 24 px.
@icon('glyph_expedition')
def _(c):                                   # a folded map with a route
    for i, d in enumerate((0, 18, 0)):
        x = 34 + i * 64; e = 18 - d; poly(c, [(x, 52 + d), (x + 58, 52 + e), (x + 58, 186 + e), (x, 186 + d)]); c.fill()
    def f():
        c.set_line_width(11); c.set_dash([18, 12]); c.move_to(56, 158); c.curve_to(96, 90, 130, 180, 168, 118); c.stroke(); c.set_dash([])
        c.set_line_width(12); c.move_to(166, 84); c.line_to(200, 118); c.move_to(200, 84); c.line_to(166, 118); c.stroke()
    cut(c, f)
@icon('glyph_caravan')
def _(c):                                   # the covered wagon
    c.move_to(38, 128); c.curve_to(34, 30, 196, 30, 192, 128); c.close_path(); c.fill(); poly(c, [(26, 138), (206, 138), (238, 126), (242, 138), (206, 160), (196, 170), (36, 170)]); c.fill()
    def f():
        c.set_line_width(8)
        for x in (88, 142): c.move_to(x, 54 if x == 88 else 54); c.line_to(x, 128); c.stroke()
        for x in (74, 160): c.arc(x, 182, 38, 0, 7); c.fill()
    cut(c, f)
    for x in (74, 160):
        c.set_line_width(11); c.arc(x, 182, 24, 0, 7); c.stroke(); c.arc(x, 182, 8, 0, 7); c.fill()
@icon('glyph_guild')
def _(c):                                   # the guild hall: gate cut by three steps, under a pennant
    poly(c, [(44, 214), (44, 118), (70, 118), (70, 96), (128, 62), (186, 96), (186, 118), (212, 118), (212, 214)]); c.fill(); poly(c, [(122, 70), (122, 14), (182, 28), (134, 44), (134, 70)]); c.fill()
    cut(c, lambda: (poly(c, [(92, 216), (92, 158), (104, 158), (104, 144), (116, 144), (116, 130), (140, 130), (140, 144), (152, 144), (152, 158), (164, 158), (164, 216)]), c.fill()))
@icon('glyph_deliver')
def _(c):                                   # a sack going down onto the tray
    c.move_to(98, 92); c.curve_to(40, 130, 52, 180, 82, 182); c.line_to(174, 182); c.curve_to(204, 180, 216, 130, 158, 92); c.close_path(); c.fill(); poly(c, [(92, 44), (112, 56), (128, 42), (144, 56), (164, 44), (152, 80), (104, 80)]); c.fill(); poly(c, [(30, 196), (226, 196), (212, 220), (44, 220)]); c.fill()
    cut(c, lambda: (poly(c, [(128, 108), (152, 136), (128, 164), (104, 136)]), c.fill()))
@icon('glyph_pay')
def _(c):                                   # stacked coins, the front one marked with the split diamond
    for y in (206, 178): c.save(); c.translate(176, y); c.scale(1, .3); c.arc(0, 0, 50, 0, 7); c.restore(); c.fill()
    cut(c, lambda: (c.arc(108, 116, 86, 0, 7), c.fill())); c.arc(108, 116, 74, 0, 7); c.fill()
    def f(): c.set_line_width(8); c.arc(108, 116, 58, 0, 7); c.stroke(); poly(c, [(108, 78), (104, 116), (108, 154), (76, 116)]); c.fill(); poly(c, [(114, 78), (146, 116), (114, 154), (118, 116)]); c.fill()
    cut(c, f)
@icon('glyph_carve')
def _(c):                                   # a skinning knife over a cut
    c.move_to(212, 28); c.curve_to(224, 92, 172, 142, 124, 158); c.line_to(98, 132); c.close_path(); c.fill(); poly(c, [(86, 128), (128, 170), (116, 182), (74, 140)]); c.fill(); poly(c, [(76, 156), (100, 180), (58, 222), (34, 198)]); c.fill()
    c.set_line_width(11); c.move_to(126, 218); c.curve_to(160, 206, 190, 206, 224, 218); c.stroke()
@icon('glyph_leave')
def _(c):                                   # out through the gate
    poly(c, [(40, 218), (40, 92), (60, 92), (60, 66), (84, 66), (84, 42), (150, 42), (150, 66), (174, 66), (174, 92), (194, 92), (194, 104), (164, 104), (164, 94), (146, 94), (146, 74), (88, 74), (88, 94), (70, 94), (70, 218)]); c.fill(); poly(c, [(232, 160), (176, 116), (184, 146), (104, 146), (104, 174), (184, 174), (176, 204)]); c.fill()
@icon('glyph_bell')
def _(c):                                   # call it: commit the choice
    c.move_to(128, 34); c.curve_to(190, 40, 180, 130, 214, 176); c.line_to(42, 176); c.curve_to(76, 130, 66, 40, 128, 34); c.fill(); c.rectangle(34, 184, 188, 14); c.fill(); c.arc(128, 208, 20, 0, 7); c.fill(); c.set_line_width(12); c.arc(128, 26, 12, 0, 7); c.stroke()
@icon('glyph_journal')
def _(c):                                   # you: the open book and quill
    for q in (-1, 1): poly(c, [(128 + q * 5, 116), (128 + q * 60, 96), (128 + q * 108, 104), (128 + q * 108, 204), (128 + q * 60, 196), (128 + q * 5, 216)]); c.fill()
    def f():
        c.set_line_width(7)
        for y in (132, 152, 172): c.move_to(40, y - 6); c.line_to(104, y + 2); c.stroke()
        c.set_line_width(26); c.move_to(150, 190); c.line_to(214, 52); c.stroke()
    cut(c, f); poly(c, [(148, 196), (158, 158), (178, 76), (232, 22), (222, 84), (172, 164)]); c.fill()
@icon('glyph_smith')
def _(c):                                   # gear: the anvil under a hammer
    poly(c, [(24, 108), (92, 108), (92, 100), (226, 100), (226, 124), (182, 140), (164, 162), (164, 184), (196, 200), (196, 220), (76, 220), (76, 200), (108, 184), (108, 162), (84, 142), (48, 132)]); c.fill()
    c.save(); c.translate(140, 58); c.rotate(-.32); c.rectangle(-34, -24, 68, 38); c.fill(); c.rectangle(34, -11, 74, 13); c.fill(); c.restore()
@icon('glyph_mystic')
def _(c):                                   # the Mystic: a crystal ball with the split diamond
    c.arc(128, 104, 80, 0, 7); c.fill(); poly(c, [(78, 190), (178, 190), (204, 224), (52, 224)]); c.fill()
    cut(c, lambda: (poly(c, [(124, 54), (118, 104), (124, 154), (84, 104)]), c.fill(), poly(c, [(132, 54), (172, 104), (132, 154), (138, 104)]), c.fill()))

#!/usr/bin/env python3
"""Generates the hex-graphics prototype sprite sheets as plain SVG (standard library only, deterministic).

  python tools/art/make_hex_sprites.py            -> docs/design/hex-graphics/sprite-sheet.svg, phone-size-test.svg
  python tools/art/make_hex_sprites.py --png      -> also rasterises both with headless Edge or Chrome (if installed)

Design reference: docs/design/hex-graphics.md. Colours mirror ArtKit.cs / UnitToken.cs (flat-top hexes, token radius 0.6 of the
hex radius, side 0 = round gold counter, side 1 = hexagonal red counter). Nothing here is shipped yet: it is the visual spec.
"""
import math, os, re, shutil, subprocess, sys

R = 50.0                       # hex radius in sheet units (the game uses 1.0)
S3 = math.sqrt(3)
INK, CREAM = "#2B1C12", "#F3E7C9"
SIDE = {0: ("#DBA329", INK), 1: ("#BD2929", CREAM)}          # fill, glyph colour (chosen for contrast)
SIDE_CB = {0: ("#F59E1A", INK), 1: ("#2461C7", CREAM)}       # colour-blind palette (orange / blue)


def rgb(r, g, b): return "#%02X%02X%02X" % (round(r * 255), round(g * 255), round(b * 255))


TERRAIN_FILL = {  # ArtKit.cs colours
    "open": rgb(.78, .74, .44), "forest": rgb(.32, .44, .28), "hill": rgb(.70, .60, .40), "river": rgb(.45, .62, .70),
    "marsh": rgb(.50, .60, .46), "road": rgb(.82, .72, .53), "water": rgb(.32, .49, .62), "town": rgb(.66, .55, .46),
    "works": rgb(.55, .48, .30), "slope": rgb(.64, .66, .38), "wall": rgb(.66, .62, .50), "gate": rgb(.66, .62, .50),
    "breach": rgb(.66, .62, .50)}
STONE, STONE_D = "#A39E91", "#6E695C"


def lum(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    c = [x / 12.92 if x <= .03928 else ((x + .055) / 1.055) ** 2.4 for x in c]
    return .2126 * c[0] + .7152 * c[1] + .0722 * c[2]


def contrast(a, b):
    la, lb = sorted((lum(a), lum(b)), reverse=True)
    return (la + .05) / (lb + .05)


def mix(a, b, t):
    ca = [int(a[i:i + 2], 16) for i in (1, 3, 5)]
    cb = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return "#%02X%02X%02X" % tuple(round(x + (y - x) * t) for x, y in zip(ca, cb))


def desat(h, t):
    g = round(lum(h) ** (1 / 2.2) * 255)
    return mix(h, "#%02X%02X%02X" % (g, g, g), t)


def f(x): return ("%.2f" % x).rstrip("0").rstrip(".")


def hex_pts(r, rot=0.0):  # flat-top: vertices at 0, 60, ... degrees
    return " ".join("%s,%s" % (f(r * math.cos(math.radians(60 * i + rot))), f(r * math.sin(math.radians(60 * i + rot)))) for i in range(6))


def pol(r, ang):  # angle clockwise from north
    a = math.radians(ang)
    return (r * math.sin(a), -r * math.cos(a))


# ---------------------------------------------------------------- glyphs (centred, extent about +-26, colour = currentColor)
GLYPHS = {
    "shield": '<circle r="21" fill="none" stroke="currentColor" stroke-width="6"/><circle r="6.5" fill="currentColor"/>',
    "kite": '<path d="M-17,-22 H17 V-2 Q17,15 0,26 Q-17,15 -17,-2 Z" fill="none" stroke="currentColor" stroke-width="6" stroke-linejoin="round"/><path d="M0,-22 V24" stroke="currentColor" stroke-width="5"/>',
    "pike": ''.join('<path d="M%d,24 V-12" stroke="currentColor" stroke-width="4.5"/><path d="M%d,-26 L%d,-10 L%d,-10 Z" fill="currentColor"/>' % (x, x, x - 6, x + 6) for x in (-15, 0, 15)),
    "horseshoe": '<path d="M-17,24 V-3 A17,17 0 0 1 17,-3 V24" fill="none" stroke="currentColor" stroke-width="8"/>',
    "bow": '<path d="M-8,-25 Q24,0 -8,25" fill="none" stroke="currentColor" stroke-width="6"/><path d="M-8,-25 V25" stroke="currentColor" stroke-width="2.5"/><path d="M-24,0 H18" stroke="currentColor" stroke-width="4"/><path d="M26,0 L12,-8 V8 Z" fill="currentColor"/>',
    "musket": '<path d="M-24,15 L21,-13" stroke="currentColor" stroke-width="5" stroke-linecap="round"/><path d="M-26,10 L-12,22 L-6,16 L-20,6 Z" fill="currentColor"/><path d="M22,-24 L26,-12 L16,-14 Z" fill="currentColor"/>',
    "bayonets": '<g stroke="currentColor" stroke-width="5" stroke-linecap="round"><path d="M-20,20 L20,-16"/><path d="M20,20 L-20,-16"/></g><path d="M22,-24 L26,-12 L14,-14 Z M-22,-24 L-26,-12 L-14,-14 Z" fill="currentColor"/>',
    "cannon": '<g transform="rotate(-14)"><path d="M-26,-8 H10 L14,-12 H24 V4 H14 L10,0 H-26 Z" fill="currentColor"/></g><circle cx="-8" cy="12" r="11" fill="none" stroke="currentColor" stroke-width="5"/><circle cx="-8" cy="12" r="3" fill="currentColor"/>',
    "trebuchet": '<path d="M-24,24 H24" stroke="currentColor" stroke-width="5"/><path d="M-14,24 L0,-6 L14,24" fill="none" stroke="currentColor" stroke-width="5" stroke-linejoin="round"/><path d="M-24,-22 L12,14" stroke="currentColor" stroke-width="5"/><rect x="8" y="10" width="14" height="14" fill="currentColor"/><circle cx="-24" cy="-22" r="4.5" fill="currentColor"/>',
    "ship": '<path d="M-26,6 H26 L16,22 H-16 Z" fill="currentColor"/><path d="M0,6 V-26" stroke="currentColor" stroke-width="4"/><path d="M4,-24 V1 H23 Z" fill="currentColor"/>',
    "horsearcher": '<g transform="translate(0,-9) scale(.78)"><path d="M-8,-25 Q24,0 -8,25" fill="none" stroke="currentColor" stroke-width="7"/><path d="M-8,-25 V25" stroke="currentColor" stroke-width="3"/><path d="M-24,0 H16" stroke="currentColor" stroke-width="4.5"/><path d="M27,0 L12,-9 V9 Z" fill="currentColor"/></g><path d="M-10,27 V19 A10,10 0 0 1 10,19 V27" fill="none" stroke="currentColor" stroke-width="5.5"/>',
    "banner": '<path d="M-12,26 V-26" stroke="currentColor" stroke-width="5"/><path d="M-12,-26 H24 L16,-14 L24,-2 H-12 Z" fill="currentColor"/>',
}
GLYPH_NOTES = [
    ("shield", "Infantry (ancient)"), ("kite", "Infantry (medieval)"), ("pike", "Heavy, pike-and-shot"),
    ("horseshoe", "Cavalry (all eras)"), ("bow", "Ranged, skirmishers"), ("musket", "Musketeers"),
    ("bayonets", "Line infantry (Napoleonic)"), ("cannon", "Artillery"), ("trebuchet", "Siege engine (future)"),
    ("ship", "Ship (future)"), ("horsearcher", "Horse archers"), ("banner", "Commander (future)")]


# ---------------------------------------------------------------- tokens
def token(side, glyph, strength=1.0, facing=0, state="ready", morale=1.0, sel=False, tgt=False, square=False, cb=False, number=None, bare=False):
    fill, gcol = (SIDE_CB if cb else SIDE)[side]
    sat = {"ready": morale, "shaken": .45, "routing": .5}.get(state, 1.0)
    body = desat(fill, 1 - sat) if sat < 1 else fill
    out = []
    if not bare:
        out.append('<ellipse cx="2.5" cy="3.5" rx="31" ry="29" fill="#140C06" opacity=".35"/>')
    if sel: out.append('<circle r="40" fill="none" stroke="#F2D21B" stroke-width="3.4"/>')
    if tgt: out.append('<circle r="40" fill="none" stroke="#E03A2B" stroke-width="3.4" stroke-dasharray="6 3.5"/>')
    inner = []
    if square:
        for i in range(8):
            a = 45 * i
            x, y = pol(30, a)
            inner.append('<path d="M-4.5,0 L0,-8 L4.5,0 Z" transform="translate(%s,%s) rotate(%d)" fill="%s" stroke="%s" stroke-width="1.4"/>' % (f(x), f(y), a, INK, INK))
    dash = ' stroke-dasharray="5 4"' if state == "routing" else ""
    if side == 0:
        inner.append('<circle r="30" fill="%s" stroke="%s" stroke-width="2.6"%s/>' % (body, INK, dash))
    else:
        inner.append('<polygon points="%s" fill="%s" stroke="%s" stroke-width="2.6" stroke-linejoin="round"%s/>' % (hex_pts(31.5, 0), body, INK, dash))
    inner.append('<circle r="25" fill="none" stroke="#FFF" stroke-opacity=".22" stroke-width="2"/>')
    inner.append('<g transform="scale(.78)" color="%s">%s</g>' % (gcol, GLYPHS[glyph]))
    if state == "routing":
        out.append('<g transform="rotate(13)" opacity=".8">%s</g>' % "".join(inner))
        x, y = pol(37, facing * 60 + 180)
        for k in range(2):
            out.append('<path d="M-9,%d L0,%d L9,%d" transform="translate(%s,%s) rotate(%d)" fill="none" stroke="%s" stroke-width="3" stroke-linecap="round" opacity="%s"/>'
                       % (-6 * k + 3, -6 * k - 4, -6 * k + 3, f(x), f(y), facing * 60 + 180, INK, f(1 - .35 * k)))
    else:
        out.extend(inner)
    if not bare:  # strength arc, clockwise from north, on a dark track
        r = 36.2
        out.append('<circle r="%s" fill="none" stroke="#2B1C12" stroke-opacity=".35" stroke-width="3.6"/>' % f(r))
        if strength >= .999:
            out.append('<circle r="%s" fill="none" stroke="%s" stroke-width="3.6"/>' % (f(r), CREAM))
        elif strength > 0:
            a = 360 * strength
            x, y = pol(r, a)
            out.append('<path d="M0,%s A%s,%s 0 %d 1 %s,%s" fill="none" stroke="%s" stroke-width="3.6"/>' % (f(-r), f(r), f(r), 1 if a > 180 else 0, f(x), f(y), CREAM))
    if not square and state != "routing":  # a square has no front, so no facing pip
        out.append('<path d="M-6.5,-31 L0,-43 L6.5,-31 Z" transform="rotate(%d)" fill="%s" stroke="%s" stroke-width="1.6" stroke-linejoin="round"/>' % (facing * 60, INK, CREAM))
    if state == "shaken":
        out.append('<circle cx="-22" cy="-22" r="9.5" fill="#F2C21B" stroke="%s" stroke-width="2"/><rect x="-23.6" y="-28" width="3.2" height="8" fill="%s"/><circle cx="-22" cy="-15.6" r="1.9" fill="%s"/>' % (INK, INK, INK))
    if number:
        out.append('<rect x="-14" y="17" width="28" height="15" rx="7" fill="%s" stroke="%s" stroke-width="1.6"/><text y="28.6" text-anchor="middle" font-weight="700" font-size="13" fill="%s">%s</text>' % (INK, CREAM, CREAM, number))
    return "".join(out)


def reserve_marker(glyph):
    return '<circle r="30" fill="none" stroke="%s" stroke-width="3" stroke-dasharray="4 4"/><g transform="scale(.7)" color="%s" opacity=".7">%s</g>' % (INK, INK, GLYPHS[glyph])


def destroyed_marker():
    return '<g stroke="%s" stroke-width="5" stroke-linecap="round" opacity=".75"><path d="M-14,-14 L14,14 M14,-14 L-14,14"/></g><circle r="22" fill="%s" opacity=".18"/>' % (INK, INK)


# ---------------------------------------------------------------- terrain tiles (centre 0,0, flat-top hex radius R)
def tree(x, y, s=1.0, c="#2F4A2A"):
    return ('<g transform="translate(%s,%s) scale(%s)"><rect x="-1.6" y="3" width="3.2" height="6" fill="#5B3F27"/><circle cx="0" cy="-2" r="8" fill="%s" stroke="%s" stroke-width="1" stroke-opacity=".6"/>'
            '<circle cx="-3" cy="-4" r="3" fill="#FFF" opacity=".12"/></g>' % (f(x), f(y), f(s), c, INK))


def tile(kind, mask=0):
    fill = TERRAIN_FILL[kind]
    base = '<polygon points="%s" fill="%s" stroke="%s" stroke-opacity=".55" stroke-width="1.4" stroke-linejoin="round"/>' % (hex_pts(R), fill, INK)
    m = []
    if kind == "open":
        for x, y in ((-14, -8), (6, 10), (18, -14), (-22, 14), (-2, -22)):
            m.append('<path d="M%s,%s l-2,-6 M%s,%s l0,-7 M%s,%s l2,-6" stroke="#8C8440" stroke-width="1.6" fill="none" stroke-linecap="round"/>' % (x - 2, y, x, y, x + 2, y))
    elif kind == "forest":
        for x, y, s in ((-16, 8, 1.05), (14, 10, 1.1), (-2, -8, 1.25), (-22, -10, .8), (22, -8, .8)): m.append(tree(x, y, s))
    elif kind == "hill":
        for dy, s in ((-14, .8), (2, 1.0), (16, .85)):
            m.append('<path d="M-26,%s Q0,%s 26,%s" fill="none" stroke="#6F5A35" stroke-width="3" stroke-linecap="round"/>' % (f(dy + 12 * s), f(dy - 22 * s), f(dy + 12 * s)))
            m.append('<path d="M-12,%s l3,6 M-2,%s l3,6 M8,%s l3,6" stroke="#6F5A35" stroke-width="1.6" stroke-linecap="round"/>' % (f(dy - 4 * s), f(dy - 8 * s), f(dy - 4 * s)))
    elif kind == "river":
        m.append('<path d="M-44,-14 C-26,-30 -8,2 12,-10 S34,-18 44,-14 V14 C34,10 22,22 8,10 S-28,32 -44,14 Z" fill="#6A99B2" stroke="#3E6F8A" stroke-width="2"/>')
        m.append('<path d="M-30,0 q6,-4 12,0 M-4,2 q6,-4 12,0 M18,-4 q6,-4 12,0" fill="none" stroke="#DCEBF2" stroke-width="2" stroke-linecap="round"/>')
    elif kind == "marsh":
        for x, y in ((-16, 4), (10, -10), (16, 14), (-10, -16)):
            m.append('<ellipse cx="%s" cy="%s" rx="9" ry="4" fill="#6F9AAE" opacity=".8"/>' % (x, y + 6))
            m.append('<path d="M%s,%s v-9 M%s,%s l-3,-7 M%s,%s l3,-7" stroke="#3E5C33" stroke-width="1.8" stroke-linecap="round"/>' % (x, y + 2, x, y + 2, x, y + 2))
    elif kind == "road":
        m.append('<path d="M-46,-10 L46,10" stroke="#BFA06C" stroke-width="15"/><path d="M-46,-10 L46,10" stroke="#EAD9AE" stroke-width="2" stroke-dasharray="5 6"/>')
    elif kind == "water":
        for x, y in ((-18, -10), (8, 6), (-6, 18), (20, -14), (-24, 10)):
            m.append('<path d="M%s,%s q5,-5 10,0 q5,5 10,0" fill="none" stroke="#C9E1EE" stroke-width="2" stroke-linecap="round" opacity=".85"/>' % (x, y))
    elif kind == "town":
        for x, y, w in ((-14, 4, 15), (10, -6, 17), (12, 14, 13), (-8, -14, 12)):
            m.append('<g transform="translate(%s,%s)"><rect x="%s" y="0" width="%s" height="%s" fill="#E1CDA5" stroke="%s" stroke-width="1.4"/><path d="M%s,0 L0,-%s L%s,0 Z" fill="#9B4B34" stroke="%s" stroke-width="1.4" stroke-linejoin="round"/></g>'
                     % (x, y, f(-w / 2), w, f(w * .55), INK, f(-w / 2 - 2), f(w * .5), f(w / 2 + 2), INK))
    elif kind == "works":
        m.append('<path d="M-36,-10 Q0,-22 36,-10" fill="none" stroke="#5A4A28" stroke-width="7" opacity=".5"/>')
        for i in range(-4, 5):
            x = i * 8
            y = i * i * -.25 - 10 + 1
            m.append('<path d="M%s,%s v14 L%s,%s L%s,%s Z" fill="#8A6A3C" stroke="%s" stroke-width="1.2" stroke-linejoin="round"/>' % (x - 3, f(y + 18), x, f(y - 6), x + 3, f(y + 18), INK))
        m.append('<path d="M-36,22 Q0,12 36,22" fill="none" stroke="#5A4A28" stroke-width="3" stroke-dasharray="2 4"/>')
    elif kind == "slope":
        for i in range(-3, 4):
            m.append('<path d="M%s,-20 l0,34" stroke="#7E8441" stroke-width="2" stroke-dasharray="7 4" transform="skewX(-14)"/>' % (i * 9))
        m.append('<path d="M-20,-22 Q0,-30 20,-22" fill="none" stroke="#5E6430" stroke-width="3.5" stroke-linecap="round"/><path d="M0,26 L-7,16 L7,16 Z" fill="#5E6430"/>')
    elif kind in ("wall", "gate", "breach"):
        m.append(wall_parts(kind, mask))
    return base + "".join(m)


def edge_pt(d, r=R * S3 / 2):  # midpoint of the hex edge in direction d (0=N, 1=NE ... clockwise)
    return pol(r, 60 * d)


def wall_parts(kind, mask):
    """Wall autotile: bars run from the centre to each connected hex edge (mask bit d = connected in direction d); a tower sits at the centre."""
    dirs = [d for d in range(6) if mask & (1 << d)] or [0, 3]
    s = []
    for width, col in ((19, INK), (15, STONE)):
        for d in dirs:
            x, y = edge_pt(d)
            s.append('<path d="M0,0 L%s,%s" stroke="%s" stroke-width="%d"/>' % (f(x * 1.0), f(y * 1.0), col, width))
    for d in dirs:
        x, y = edge_pt(d)
        s.append('<path d="M0,0 L%s,%s" stroke="%s" stroke-width="4" stroke-dasharray="5 4"/>' % (f(x), f(y), STONE_D))
    if kind == "gate":
        s.append('<rect x="-13" y="-13" width="26" height="26" rx="4" fill="%s" stroke="%s" stroke-width="2"/>' % (STONE, INK))
        s.append('<path d="M-7,10 V-1 A7,7 0 0 1 7,-1 V10 Z" fill="#6B4425" stroke="%s" stroke-width="1.8"/><path d="M0,-8 V10" stroke="%s" stroke-width="1.2"/>' % (INK, INK))
    elif kind == "breach":
        s.append('<circle r="15" fill="#A69470" stroke="%s" stroke-width="1.6" stroke-opacity=".6"/>' % INK)
        for x, y, w in ((-8, -4, 8), (3, 5, 9), (7, -7, 6), (-4, 8, 6), (-10, 6, 5)):
            s.append('<rect x="%s" y="%s" width="%s" height="%s" fill="%s" stroke="%s" stroke-width="1.3" transform="rotate(%d %s %s)"/>' % (x - w / 2, y - w / 2, w, w, STONE, INK, (x * 7) % 40, x, y))
    else:
        s.append('<rect x="-12" y="-12" width="24" height="24" rx="2" fill="%s" stroke="%s" stroke-width="2.2"/>' % (STONE, INK))
        for x, y in ((-9, -9), (3, -9), (-9, 3), (3, 3)):
            s.append('<rect x="%d" y="%d" width="6" height="6" fill="%s"/>' % (x, y, STONE_D))
    return "".join(s)


TERRAINS = ["open", "road", "forest", "hill", "slope", "river", "marsh", "water", "town", "works", "wall", "gate", "breach"]
TERRAIN_NOTES = {"open": "Open", "road": "Road", "forest": "Forest", "hill": "Hill", "slope": "Slope (reverse)", "river": "River / ford", "marsh": "Marsh",
                 "water": "Water (impassable)", "town": "Town / village", "works": "Works (palisade)", "wall": "Wall + tower", "gate": "Gate", "breach": "Breach (rubble)"}


# ---------------------------------------------------------------- layout helpers
def hex_xy(col, row):  # offset coords: odd columns sit half a hex lower (same shape as the game's axial layout)
    return (1.5 * R * col, S3 * R * (row + .5 * (col & 1)))


def T(x, y, inner, s=1.0): return '<g transform="translate(%s,%s) scale(%s)">%s</g>' % (f(x), f(y), f(s), inner)


def label(x, y, text, size=13, anchor="middle", weight="400", fill=INK):
    return '<text x="%s" y="%s" text-anchor="%s" font-size="%s" font-weight="%s" fill="%s">%s</text>' % (f(x), f(y), anchor, size, weight, fill, text)


def heading(x, y, text): return label(x, y, text, 22, "start", "700")


def scene():
    """A small assault on a walled town: ship at the water edge, guns, pike, walls with gate and breach, a square, a rout."""
    W, H = 10, 6
    land = {(c, r): "open" for c in range(W) for r in range(H)}
    for r in range(H): land[(0, r)] = "water"
    land[(1, 0)] = land[(1, 5)] = "water"
    land[(2, 0)] = "forest"; land[(3, 5)] = "forest"
    land[(3, 2)] = land[(3, 3)] = "works"
    land[(2, 4)] = "marsh"; land[(2, 3)] = "road"; land[(4, 3)] = "road"
    for r in range(H): land[(5, r)] = "wall"
    land[(5, 2)] = "gate"; land[(5, 4)] = "breach"
    land[(6, 1)] = "town"; land[(7, 2)] = "town"; land[(7, 4)] = "hill"; land[(8, 3)] = "hill"; land[(8, 1)] = "slope"; land[(9, 1)] = "slope"
    land[(7, 0)] = "forest"; land[(6, 4)] = "road"; land[(7, 3)] = "road"
    out = []
    for (c, r) in sorted(land, key=lambda p: (hex_xy(*p)[1], p[0])):
        k = land[(c, r)]
        x, y = hex_xy(c, r)
        mask = (1 << 0) | (1 << 3)
        if k in ("wall", "gate", "breach"):
            if r == 0: mask = 1 << 3
            if r == H - 1: mask = 1 << 0
        out.append(T(x, y, tile(k, mask)))
    units = [  # col, row, side, glyph, strength, facing, state, extras
        (1, 2, 0, "ship", 1.0, 1, "ready", {}), (1, 3, 0, "cannon", .8, 2, "ready", {}), (2, 2, 0, "cannon", 1.0, 2, "ready", {}),
        (3, 1, 0, "bayonets", .75, 2, "ready", {}), (4, 2, 0, "pike", .9, 2, "ready", {"sel": True}), (4, 1, 0, "musket", .5, 2, "shaken", {}),
        (4, 4, 0, "horseshoe", 1.0, 2, "ready", {}), (3, 4, 0, "trebuchet", 1.0, 2, "ready", {}),
        (6, 2, 1, "kite", .6, 4, "ready", {"tgt": True}), (6, 3, 1, "banner", 1.0, 4, "ready", {}), (6, 5, 1, "bow", .4, 4, "ready", {}),
        (6, 0, 1, "musket", .85, 4, "ready", {}), (7, 1, 1, "bayonets", .9, 4, "ready", {"square": True}), (8, 4, 1, "horseshoe", .3, 4, "routing", {}),
        (8, 2, 1, "cannon", 1.0, 4, "ready", {})]
    for c, r, side, g, st, fc, state, ex in sorted(units, key=lambda u: (hex_xy(u[0], u[1])[1], u[0])):
        x, y = hex_xy(c, r)
        out.append(T(x, y, token(side, g, st, fc, state, **ex)))
    return "".join(out), (1.5 * R * (W - 1) + R, S3 * R * (H + .5) + 10)


# ---------------------------------------------------------------- sheets
def svg(w, h, body, extra_defs=""):
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d" font-family="Georgia,\'Times New Roman\',serif">%s<rect width="100%%" height="100%%" fill="#E6D6B0"/>%s</svg>\n'
            % (w, h, w, h, extra_defs, body))


def sprite_sheet():
    W = 1280
    y = 40
    b = [label(30, y, "Tactia hex graphics: sprite sheet prototype", 30, "start", "700"),
         label(30, y + 24, "Generated by tools/art/make_hex_sprites.py. Flat-top hexes, token radius 0.6 of the hex, glyph colour picked for contrast.", 14, "start")]
    y += 70
    b.append(heading(30, y, "1. Terrain (one hex each; walls autotile toward connected neighbours)"))
    y += 20
    for i, k in enumerate(TERRAINS):
        cx = 80 + (i % 7) * 170
        cy = y + 60 + (i // 7) * 130
        b.append(T(cx, cy, tile(k, (1 << 0) | (1 << 3)), 1.15))
        b.append(label(cx, cy + 62, TERRAIN_NOTES[k], 13))
    y += 60 + 130 + 100
    b.append(heading(30, y, "2. Unit glyphs: side 0 (round, gold) and side 1 (hexagonal, red)"))
    y += 20
    for i, (g, note) in enumerate(GLYPH_NOTES):
        cx = 60 + (i % 6) * 205
        cy = y + 55 + (i // 6) * 170
        b.append(T(cx, cy, token(0, g, 1.0, 0)))
        b.append(T(cx + 72, cy, token(1, g, 1.0, 0)))
        b.append(label(cx + 36, cy + 55, g, 13, "middle", "700"))
        b.append(label(cx + 36, cy + 71, note, 10.5))
    y += 20 + 2 * 170 + 40
    b.append(heading(30, y, "3. State, morale, strength, facing"))
    y += 20
    states = [("Ready", {}), ("Morale 70%", dict(morale=.7)), ("Shaken", dict(state="shaken")), ("Routing", dict(state="routing")),
              ("Selected", dict(sel=True)), ("Can be hit", dict(tgt=True)), ("Square", dict(square=True)), ("Reserve", dict(state="reserve")), ("Destroyed", dict(state="destroyed"))]
    for i, (n, kw) in enumerate(states):
        cx = 70 + i * 135
        cy = y + 60
        if kw.get("state") == "reserve": b.append(T(cx, cy, reserve_marker("bayonets")))
        elif kw.get("state") == "destroyed": b.append(T(cx, cy, '<polygon points="%s" fill="#B5A982" opacity=".45"/>' % hex_pts(R) + destroyed_marker()))
        else: b.append(T(cx, cy, token(1 if n == "Square" else 0, "bayonets" if n == "Square" else "pike", 1.0, 1, number="42", **kw)))
        b.append(label(cx, cy + 62, n, 13))
    y += 120
    for i, s in enumerate((1.0, .75, .5, .25)):
        cx = 70 + i * 135
        cy = y + 60
        b.append(T(cx, cy, token(0, "shield", s, 0)))
        b.append(label(cx, cy + 62, "Strength %d%%" % round(s * 100), 13))
    for d in range(6):
        cx = 640 + d * 100
        cy = y + 60
        b.append(T(cx, cy, token(0, "horseshoe", 1.0, d), .8))
        b.append(label(cx, cy + 62, ["N", "NE", "SE", "S", "SW", "NW"][d], 13))
    y += 170
    b.append(heading(30, y, "4. Colour-blind palette (orange and blue), and a greyscale check"))
    y += 20
    names = ("shield", "pike", "horseshoe", "bow", "musket", "bayonets", "cannon", "ship")
    for i, g in enumerate(names):
        cx = 60 + i * 90
        b.append(T(cx, y + 50, token(0, g, 1.0, 0, cb=True), .8))
        b.append(T(cx, y + 130, token(1, g, 1.0, 0, cb=True), .8))
    b.append('<g filter="url(#grey)">')
    for i, g in enumerate(names):
        cx = 800 + i * 55
        b.append(T(cx, y + 50, token(0, g, 1.0, 0, bare=True), .5))
        b.append(T(cx, y + 110, token(1, g, 1.0, 0, bare=True), .5))
    b.append('</g>')
    b.append(label(800, y + 150, "Greyscale: round and hexagonal outlines and the glyphs still read", 12, "start"))
    y += 190
    b.append(heading(30, y, "5. Mini scene: an assault on a walled town (ship, guns, siege engine, walls, gate, breach, square, rout)"))
    body, (sw, sh) = scene()
    b.append(T(120, y + 60, body))
    y += sh + 90
    defs = '<defs><filter id="grey"><feColorMatrix type="saturate" values="0"/></filter></defs>'
    return svg(W, int(y), "".join(b), defs)


def phone_test():
    """Tokens at real phone size (44 px at 1x, the 44 pt minimum) and at 2x, plus the contrast table."""
    glyphs = [g for g, _ in GLYPH_NOTES]
    b = [label(20, 30, "Phone-size test: counters at 44 px (1x) and about 70 px (1.6x with strength arc and number)", 16, "start", "700")]
    s = 44 / 60.0
    for row, side in enumerate((0, 1)):
        for i, g in enumerate(glyphs):
            b.append(T(40 + i * 56, 80 + row * 64, token(side, g, 1.0, 0, bare=True), s))
    for i, g in enumerate(glyphs):
        b.append(T(50 + i * 80, 250, token(0, g, .75, 1, number="42"), .9))
        b.append(T(50 + i * 80, 330, token(1, g, .75, 1), .9))
    b.append(label(20, 395, "States at 44 px scale: ready, shaken, routing, selected, target, square(side 1), reserve", 13, "start"))
    for i, kw in enumerate((dict(), dict(state="shaken"), dict(state="routing"), dict(sel=True), dict(tgt=True))):
        b.append(T(50 + i * 70, 440, token(0, "pike", .6, 1, **kw), 44 / 60.0 * 1.3))
    b.append(T(50 + 5 * 70, 440, token(1, "bayonets", 1.0, 1, square=True), 44 / 60.0 * 1.3))
    b.append(T(50 + 6 * 70, 440, reserve_marker("pike"), 44 / 60.0 * 1.3))
    y = 500
    b.append(label(20, y, "Glyph contrast (WCAG ratio, glyph colour on counter body; aim 4.5 or more)", 13, "start", "700"))
    rows = []
    for name, pal in (("standard", SIDE), ("colour-blind", SIDE_CB)):
        for s_ in (0, 1):
            fill, gc = pal[s_]
            rows.append("%s side %d: glyph %s on %s = %.1f : 1" % (name, s_, gc, fill, contrast(gc, fill)))
    rows.append("side 0 vs side 1 body: standard %.1f : 1, colour-blind %.1f : 1" % (contrast(SIDE[0][0], SIDE[1][0]), contrast(SIDE_CB[0][0], SIDE_CB[1][0])))
    for i, r_ in enumerate(rows): b.append(label(20, y + 20 + i * 18, r_, 12, "start"))
    return svg(1000, y + 30 + len(rows) * 18, "".join(b)), rows


def find_browser():
    for p in (r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
              r"C:\Program Files\Google\Chrome\Application\chrome.exe"):
        if os.path.exists(p): return p
    return shutil.which("msedge") or shutil.which("chrome") or shutil.which("google-chrome")


def rasterise(svg_path, png_path, w, h):
    b = find_browser()
    if not b:
        print("no Edge/Chrome found; skipped", png_path)
        return
    subprocess.run([b, "--headless", "--disable-gpu", "--hide-scrollbars", "--default-background-color=FFFFFFFF", "--window-size=%d,%d" % (w, h),
                    "--screenshot=" + os.path.abspath(png_path), "file:///" + os.path.abspath(svg_path).replace("\\", "/")],
                   check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=120)


def main():
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
    out = os.path.join(root, "docs", "design", "hex-graphics")
    os.makedirs(out, exist_ok=True)
    sheet = sprite_sheet()
    test, rows = phone_test()
    sp, tp = os.path.join(out, "sprite-sheet.svg"), os.path.join(out, "phone-size-test.svg")
    open(sp, "w", encoding="utf-8", newline="\n").write(sheet)
    open(tp, "w", encoding="utf-8", newline="\n").write(test)
    print("\n".join(rows))
    print("wrote", sp, tp)
    if "--png" in sys.argv:
        for p in (sp, tp):
            m = re.search(r'width="(\d+)" height="(\d+)"', open(p, encoding="utf-8").read())
            rasterise(p, p[:-4] + ".png", int(m.group(1)), int(m.group(2)))


if __name__ == "__main__":
    main()

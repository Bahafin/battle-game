#!/usr/bin/env python3
"""Era cards and battle illustrations, painted-board-game look, drawn entirely in code (SVG, standard library only, deterministic).

  python tools/art/make_cards.py            -> SVG sources in tools/art/cards/
  python tools/art/make_cards.py --png      -> also renders with headless Edge/Chrome and ffmpeg into Assets/Game/Resources/Art/
                                               (battle scenes 1024x480 jpg for battles without art, thumbnails 512x240 png, era cards 360x480 png)

No text is drawn anywhere (the game renders names in its own font). No people's likenesses; figures are small silhouettes.
Nothing here is AI-generated and nothing is downloaded. Policy: docs/design/art-direction.md (2026-12-07 update).
"""
import math, os, random, shutil, subprocess, sys, tempfile, time

W, H = 1024, 480
INK = "#2B1C12"
PARCH = "#E6D4AA"


def f(x): return ("%.1f" % x).rstrip("0").rstrip(".")


def lerp(a, b, t):
    ca = [int(a[i:i + 2], 16) for i in (1, 3, 5)]
    cb = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return "#%02X%02X%02X" % tuple(round(x + (y - x) * t) for x, y in zip(ca, cb))


# ------------------------------------------------------------------ symbols (figures stand with feet at 0,0; about 30 units tall)
DEFS = """
<defs>
<filter id="grain" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency="0.9" numOctaves="2" seed="7" result="n"/>
<feColorMatrix type="matrix" values="0 0 0 0 0.17  0 0 0 0 0.11  0 0 0 0 0.07  0 0 0 0.16 0"/></filter>
<filter id="wash" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency="0.012 0.02" numOctaves="3" seed="3" result="t"/><feDisplacementMap in="SourceGraphic" in2="t" scale="9"/></filter>
<filter id="soft"><feGaussianBlur stdDeviation="6"/></filter>
<radialGradient id="vig" cx="50%" cy="50%" r="75%"><stop offset="55%" stop-color="#2B1C12" stop-opacity="0"/><stop offset="100%" stop-color="#2B1C12" stop-opacity=".55"/></radialGradient>
<symbol id="hoplite" overflow="visible"><circle cy="-27" r="3.4"/><path d="M-3,-23 H3 L4,-7 H-4 Z"/><path d="M-3,-7 V0 M3,-7 V0" stroke-width="2.4"/><circle cx="-5" cy="-14" r="7" fill="#fff" fill-opacity=".30" stroke-width="1.6"/><path d="M7,2 L9,-42" stroke-width="1.5"/></symbol>
<symbol id="pike" overflow="visible"><circle cy="-27" r="3.4"/><path d="M-3,-23 H3 L4,-7 H-4 Z"/><path d="M-3,-7 V0 M3,-7 V0" stroke-width="2.4"/><path d="M6,3 L22,-62" stroke-width="1.4"/></symbol>
<symbol id="foot" overflow="visible"><circle cy="-27" r="3.2"/><path d="M-3,-23 H3 L4,-8 H-4 Z"/><path d="M-3,-8 V0 M3,-8 V0" stroke-width="2.4"/><path d="M-5,-27 H5 L3,-32 H-3 Z"/><path d="M-6,-8 L10,-30" stroke-width="1.5"/></symbol>
<symbol id="musket" overflow="visible"><circle cy="-27" r="3.2"/><path d="M-3,-23 H3 L4,-8 H-4 Z"/><path d="M-3,-8 V0 M3,-8 V0" stroke-width="2.4"/><path d="M-3,-30 H3 V-35 H-3 Z"/><path d="M-5,-16 L12,-26" stroke-width="1.6"/></symbol>
<symbol id="archer" overflow="visible"><circle cy="-27" r="3.3"/><path d="M-3,-23 H3 L4,-7 H-4 Z"/><path d="M-3,-7 V0 M3,-7 V0" stroke-width="2.4"/><path d="M8,-34 Q15,-20 8,-6" fill="none" stroke-width="1.6"/><path d="M8,-34 V-6" stroke-width=".8"/></symbol>
<symbol id="horse" overflow="visible"><ellipse cx="0" cy="-17" rx="14" ry="6"/><path d="M10,-20 L18,-30 L22,-27 L14,-14 Z"/><path d="M18,-30 L26,-27 L22,-24 Z"/><path d="M-9,-13 L-12,0 M-4,-12 L-4,0 M5,-12 L7,0 M10,-12 L15,-3" stroke-width="2.2"/><path d="M-14,-19 Q-20,-14 -18,-8" fill="none" stroke-width="1.8"/><circle cx="-2" cy="-31" r="3.2"/><path d="M-5,-27 H1 L2,-19 H-6 Z"/><path d="M3,-27 L30,-34" stroke-width="1.4"/></symbol>
<symbol id="hussar" overflow="visible"><use href="#horse"/><path d="M-6,-28 L-14,-46 L-9,-44 L-8,-52 L-3,-40 Z" fill-opacity=".9"/><path d="M-2,-28 L-6,-42 L-1,-39 Z" fill-opacity=".9"/></symbol>
<symbol id="gun" overflow="visible"><path d="M-14,-12 H12 L16,-15 H22 V-8 H16 L12,-8 H-14 Z"/><circle cx="-4" cy="-6" r="7" fill="none" stroke-width="2.4"/><circle cx="-4" cy="-6" r="1.8"/></symbol>
<symbol id="tent" overflow="visible"><path d="M-22,0 L0,-26 L22,0 Z"/><path d="M0,-26 V-34" stroke-width="1.6"/><path d="M0,-34 l7,2 -7,2z"/></symbol>
<symbol id="tree" overflow="visible"><rect x="-1.5" y="-8" width="3" height="8" fill="#4B3522"/><ellipse cx="0" cy="-17" rx="10" ry="12"/></symbol>
<symbol id="cypress" overflow="visible"><rect x="-1.2" y="-6" width="2.4" height="6" fill="#4B3522"/><path d="M0,-40 Q9,-20 3,-6 H-3 Q-9,-20 0,-40 Z"/></symbol>
<symbol id="banner" overflow="visible"><path d="M0,0 V-52" stroke-width="2"/><path d="M0,-52 H22 L16,-44 L22,-36 H0 Z"/></symbol>
<symbol id="horsetail" overflow="visible"><path d="M0,0 V-50" stroke-width="2"/><circle cy="-52" r="3"/><path d="M0,-48 Q-9,-38 -6,-26 M0,-48 Q0,-34 0,-24 M0,-48 Q9,-38 6,-26" fill="none" stroke-width="2.2"/></symbol>
</defs>
"""


def use(sym, x, y, s=1.0, flip=False, op=1.0):
    t = "translate(%s,%s) scale(%s,%s)" % (f(x), f(y), f(-s if flip else s), f(s))
    return '<use href="#%s" transform="%s"%s/>' % (sym, t, (' opacity="%s"' % op) if op < 1 else "")


def sky(top, mid, bot, y1=0.62):
    return ('<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="%s"/><stop offset="%s" stop-color="%s"/><stop offset="1" stop-color="%s"/></linearGradient></defs>'
            '<rect width="%d" height="%d" fill="url(#sky)"/>' % (top, y1, mid, bot, W, H))


def ridge(y, amp, color, seed, op=1.0, x0=-20, x1=W + 20, wiggle=1.0, bottom=H + 10):
    r = random.Random(seed)
    ph = [r.uniform(0, 6.28) for _ in range(4)]
    pts = []
    n = 60
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        v = (math.sin(x / 150 * wiggle + ph[0]) * .5 + math.sin(x / 61 * wiggle + ph[1]) * .3 + math.sin(x / 27 * wiggle + ph[2]) * .12 + math.sin(x / 11 + ph[3]) * .05)
        pts.append("%s,%s" % (f(x), f(y - amp * v)))
    return '<path d="M%s L%s,%d L%s,%d Z" fill="%s" opacity="%s" filter="url(#wash)"/>' % ("L".join(pts).replace("L", " L", 0), f(x1), bottom, f(x0), bottom, color, op)


def haze(y, h, color, op=.5):
    return '<rect x="-10" y="%s" width="%d" height="%s" fill="%s" opacity="%s" filter="url(#soft)"/>' % (f(y), W + 20, f(h), color, op)


def sun(x, y, r, color, glow):
    return '<circle cx="%s" cy="%s" r="%s" fill="%s" opacity=".35" filter="url(#soft)"/><circle cx="%s" cy="%s" r="%s" fill="%s"/>' % (f(x), f(y), f(r * 2.2), glow, f(x), f(y), f(r), color)


def cloud(x, y, w, color, op=.7):
    return ''.join('<ellipse cx="%s" cy="%s" rx="%s" ry="%s" fill="%s" opacity="%s" filter="url(#soft)"/>' % (f(x + dx * w), f(y + dy), f(w * rx), f(w * ry), color, op) for dx, dy, rx, ry in ((0, 0, .5, .14), (.3, -6, .35, .12), (-.3, 4, .3, .1)))


def smoke(x, y, n, seed, color="#C9C3B6", op=.55, spread=40, rise=50):
    r = random.Random(seed)
    return ''.join('<circle cx="%s" cy="%s" r="%s" fill="%s" opacity="%s" filter="url(#soft)"/>' % (f(x + r.uniform(-spread, spread)), f(y - r.uniform(0, rise)), f(r.uniform(10, 26)), color, f(op * r.uniform(.5, 1))) for _ in range(n))


def rows(sym, x0, y0, n, dx, color, rows_=1, dy=9, s=1.0, flip=False, seed=1, jitter=2.0, skew=0.0):
    r = random.Random(seed)
    out = ['<g fill="%s" stroke="%s" stroke-linecap="round" stroke-linejoin="round">' % (color, color)]
    items = []
    for j in range(rows_):
        for i in range(n):
            items.append((y0 + j * dy + r.uniform(-jitter, jitter) + skew * i, x0 + i * dx + (j % 2) * dx / 2 + r.uniform(-jitter, jitter)))
    for y, x in sorted(items):
        out.append(use(sym, x, y, s * r.uniform(.95, 1.05), flip))
    out.append("</g>")
    return "".join(out)


def scatter(sym, color, pts, s=1.0, flip=False):
    return '<g fill="%s" stroke="%s" stroke-linecap="round">%s</g>' % (color, color, "".join(use(sym, x, y, s * z, flip) for x, y, z in pts))


def ground(y, c1, c2, seed, amp=5):
    return ('<defs><linearGradient id="gr%d" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="%s"/><stop offset="1" stop-color="%s"/></linearGradient></defs>' % (seed, c1, c2)
            + ridge(y, amp, "url(#gr%d)" % seed, seed, wiggle=.6))


def frame(inner, w=W, h=H, border=True):
    b = '<rect width="%d" height="%d" fill="url(#vig)"/><rect width="%d" height="%d" filter="url(#grain)"/>' % (w, h, w, h)
    if border:
        b += '<rect x="5" y="5" width="%d" height="%d" fill="none" stroke="%s" stroke-width="3" opacity=".85"/><rect x="11" y="11" width="%d" height="%d" fill="none" stroke="#E6D4AA" stroke-width="1.2" opacity=".5"/>' % (w - 10, h - 10, INK, w - 22, h - 22)
    return '<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d">%s%s%s</svg>\n' % (w, h, w, h, DEFS, inner, b)


# ------------------------------------------------------------------ battle scenes
def cannae():
    o = [sky("#B9C6C0", "#E9D9A8", "#F0DEB0"), sun(780, 120, 34, "#FBEFC4", "#FFF3C9"), cloud(220, 90, 220, "#FFF6DC"), cloud(640, 60, 160, "#FFF6DC", .5),
         ridge(250, 14, "#B9B79A", 11, .8), ridge(268, 10, "#A9A67F", 12, .8), ground(285, "#C8BB78", "#A79B55", 13, 4)]
    o.append('<path d="M-10,330 C200,300 420,352 640,318 S900,330 1040,312 V340 C880,352 700,346 600,350 S200,330 -10,356 Z" fill="#6D9AB2" opacity=".9" filter="url(#wash)"/>')
    o.append(haze(330, 40, "#E9E0B8", .4))
    o.append(rows("hoplite", 150, 322, 26, 11, "#6B2A22", 3, 8, .72, False, 21))
    o.append(rows("hoplite", 190, 330, 24, 11, "#6B2A22", 3, 8, .72, False, 22))
    o.append(rows("horse", 90, 372, 7, 22, "#4A3A28", 1, 0, .8, False, 23))
    o.append(rows("horse", 700, 360, 9, 24, "#3E3426", 1, 0, .8, True, 24))
    o.append(rows("foot", 480, 372, 18, 10, "#B8862B", 3, 9, .8, True, 25))
    o.append(rows("foot", 300, 382, 12, 12, "#B8862B", 3, 9, .85, True, 26))
    o.append(rows("foot", 540, 392, 16, 13, "#A67621", 3, 9, .85, False, 27))
    o.append(smoke(500, 330, 12, 5, "#D9C58D", .55, 280, 12))
    return frame("".join(o))


def thermopylae():
    o = [sky("#8F9CA6", "#D9CFAE", "#E8DDB6"), cloud(300, 70, 240, "#F6EFD8", .6),
         ridge(110, 40, "#7C7568", 31, 1.0, 0, 520), ridge(160, 26, "#6B6558", 32, 1.0, -20, 480)]
    o.append('<path d="M-10,0 H520 L430,170 L360,330 L-10,330 Z" fill="#6E675A" filter="url(#wash)"/><path d="M-10,0 H300 L260,200 L-10,230 Z" fill="#5C564B" opacity=".7"/>')
    o.append('<rect x="440" y="170" width="600" height="310" fill="#8FB1C0"/>' + haze(250, 60, "#E6EEEF", .45))
    o.append('<path d="M440,168 Q620,150 840,176 T1050,160 V250 Q700,235 440,268 Z" fill="#C9C09A"/>')
    o.append(ground(330, "#C7BB7C", "#9D9150", 33, 3))
    o.append('<path d="M430,330 L560,330 L640,480 L300,480 Z" fill="#B7A972" opacity=".8"/>')
    o.append(rows("hoplite", 380, 392, 6, 15, "#7A2C22", 4, 10, .95, False, 35, 1.5))
    o.append(rows("hoplite", 340, 438, 9, 17, "#7A2C22", 2, 14, 1.05, False, 36, 1.5))
    o.append(rows("foot", 700, 345, 12, 14, "#3F4F63", 3, 9, .66, True, 37))
    o.append(rows("archer", 780, 355, 10, 16, "#3F4F63", 2, 9, .7, True, 38))
    o.append(scatter("tree", "#53703E", [(100, 300, .9), (170, 310, .7), (60, 290, .8)]))
    o.append(smoke(520, 400, 8, 9, "#D7CFB6", .5, 150, 14))
    return frame("".join(o))


def marathon():
    o = [sky("#9DB5BF", "#EBDDB0", "#F3E6BB"), sun(180, 130, 30, "#FBEFC4", "#FFF3C9"), cloud(560, 80, 200, "#FFF6DC", .6),
         '<rect y="205" width="%d" height="70" fill="#7BA3B6"/>' % W, haze(210, 50, "#E9EFEA", .5)]
    for x in (700, 770, 835, 905, 970):  # ships
        o.append('<g transform="translate(%d,232) scale(.8)"><path d="M-22,0 H22 L14,10 H-14 Z" fill="#4A3A28"/><path d="M0,0 V-32" stroke="#4A3A28" stroke-width="2"/><path d="M2,-30 V-5 H16 Z" fill="#E9E0C8"/></g>' % x)
    o.append(ridge(268, 12, "#9CA77C", 41, 1.0, wiggle=.7))
    o.append(ground(290, "#C5BA76", "#A09552", 42, 4))
    o.append(scatter("tree", "#6F8350", [(80, 320, 1.0), (140, 335, .9), (860, 330, 1.0), (940, 322, .85), (560, 316, .7)]))
    o.append(rows("tent", 760, 350, 4, 60, "#D6C69A", 1, 0, 1.0, False, 43, 3))
    o.append(rows("foot", 700, 372, 18, 12, "#3F4F63", 2, 9, .72, True, 44))
    o.append(rows("archer", 840, 392, 8, 17, "#3F4F63", 1, 0, .74, True, 45))
    o.append(rows("hoplite", 140, 372, 24, 15, "#7A2C22", 2, 10, .85, False, 46))
    o.append(rows("hoplite", 120, 412, 22, 17, "#7A2C22", 1, 10, .95, False, 47))
    o.append(smoke(560, 395, 10, 12, "#DCCB96", .55, 170, 12))
    return frame("".join(o))


def leuctra():
    o = [sky("#A7B3B5", "#E6DAB1", "#EFE2B8"), cloud(280, 80, 230, "#FFF6DC", .55), sun(860, 110, 28, "#FBEFC4", "#FFF3C9"),
         ridge(235, 22, "#A29C7E", 51, .9), ridge(268, 12, "#98966F", 52, .9), ground(290, "#BFB571", "#9B8F4F", 53, 4)]
    o.append(scatter("cypress", "#4A6140", [(60, 300, 1.0), (110, 296, .8), (950, 298, 1.0)]))
    # Spartan long thin line (right), Theban deep column (left, strong wing facing it)
    o.append(rows("hoplite", 470, 340, 36, 14, "#8A2E22", 2, 9, .78, True, 54, 1.2))
    o.append(rows("hoplite", 500, 384, 34, 14, "#8A2E22", 1, 0, .88, True, 55, 1.2))
    o.append(rows("hoplite", 130, 336, 12, 13, "#3E5A7A", 8, 10, .78, False, 56, 1.2))
    o.append(rows("hoplite", 120, 420, 12, 14, "#3E5A7A", 3, 10, .92, False, 57, 1.2))
    o.append(rows("horse", 360, 374, 4, 28, "#3E5A7A", 1, 0, .8, False, 58))
    o.append(rows("horse", 520, 330, 8, 26, "#8A2E22", 1, 0, .7, True, 59))
    o.append(smoke(430, 380, 10, 14, "#DDCD9A", .55, 200, 12))
    return frame("".join(o))


def mohacs():
    o = [sky("#8F9AA0", "#D8CBA5", "#E5D8AE"), cloud(260, 70, 230, "#F1E8CF", .6), cloud(720, 100, 190, "#F1E8CF", .5),
         ridge(260, 10, "#9DA37F", 61, .9), ground(280, "#B6B873", "#8F9459", 62, 3)]
    o.append('<path d="M-10,300 C120,286 260,318 420,300 S760,312 1040,296 V330 C760,342 560,326 300,338 S60,326 -10,334 Z" fill="#7B9FB0" opacity=".85" filter="url(#wash)"/>')
    for (x, y) in ((120, 356), (880, 350), (940, 380)): o.append('<g fill="#7C927A" stroke="#4E6A4E"><path d="M%d,%d q8,-14 16,0 q8,-14 16,0" fill="none" stroke-width="2"/></g>' % (x, y))
    o.append(rows("tent", 600, 330, 5, 60, "#D3C19A", 1, 0, 1.0, False, 63, 3))
    o.append(rows("gun", 690, 372, 8, 38, "#3A3128", 1, 0, .8, True, 64, 1))
    o.append(rows("horse", 90, 392, 10, 30, "#3B4E66", 2, 22, .95, False, 65, 3))
    o.append(rows("horse", 100, 424, 9, 32, "#3B4E66", 1, 0, 1.0, False, 66, 3))
    o.append(rows("foot", 520, 362, 16, 11, "#2E5E4A", 2, 9, .8, True, 67))
    o.append(rows("horsetail", 640, 360, 3, 130, "#6B2A22", 1, 0, 1.0, False, 68, 2))
    o.append(smoke(660, 368, 14, 15, "#D7CCB2", .65, 190, 16))
    return frame("".join(o))


def vienna():
    o = [sky("#97A7B5", "#E3D6B1", "#EDDDB4"), sun(840, 100, 28, "#FBEFC4", "#FFF3C9"), cloud(260, 70, 220, "#FFF6DC", .55),
         ridge(220, 34, "#8A9373", 71, 1.0, 520, W + 20), ridge(250, 14, "#9CA07B", 72, 1.0), ground(285, "#B8BB74", "#8E935A", 73, 3)]
    # city on the left: wall, towers, spire
    o.append('<g stroke="#2B1C12" stroke-width="2.2"><rect x="-10" y="250" width="330" height="70" fill="#C9BFA6"/>'
             + ''.join('<rect x="%d" y="236" width="22" height="22" fill="#C9BFA6"/>' % x for x in range(0, 320, 70))
             + ''.join('<rect x="%d" y="240" width="9" height="12" fill="#B3A98F"/>' % x for x in range(-6, 318, 18))
             + '<rect x="120" y="150" width="46" height="110" fill="#D4CAB0"/><path d="M116,150 L143,70 L170,150 Z" fill="#7A4A3A"/><path d="M143,70 V40" stroke-width="2"/>'
             + '<rect x="40" y="192" width="40" height="64" fill="#D4CAB0"/><path d="M36,192 L60,150 L84,192 Z" fill="#7A4A3A"/>'
             + '<rect x="232" y="200" width="50" height="60" fill="#D4CAB0"/><path d="M228,200 L257,168 L286,200 Z" fill="#7A4A3A"/></g>')
    o.append(smoke(210, 250, 10, 74, "#CFC8B8", .6, 120, 20))
    o.append(rows("tent", 360, 322, 6, 50, "#D9C99C", 2, 16, .9, False, 75, 3))
    o.append(rows("horsetail", 380, 335, 2, 190, "#6B2A22", 1, 0, .9, False, 76))
    o.append(rows("horse", 640, 365, 9, 30, "#5C2E22", 1, 0, .8, False, 77, 3))
    o.append(rows("hussar", 800, 392, 8, 26, "#B8862B", 2, 22, 1.0, True, 78, 3))
    o.append(rows("hussar", 780, 436, 8, 28, "#B8862B", 1, 0, 1.05, True, 79, 3))
    o.append(rows("musket", 470, 382, 10, 13, "#7A2C22", 2, 10, .8, True, 80))
    o.append(smoke(560, 380, 10, 81, "#D5CDB6", .5, 140, 14))
    return frame("".join(o))


def austerlitz():
    o = [sky("#B5B3B6", "#EBD6B0", "#F2E2BC", .5), sun(560, 150, 40, "#FFF1C2", "#FFE6A0"), cloud(220, 70, 200, "#F5E9D0", .45),
         ridge(205, 24, "#A9A388", 91, .9, wiggle=.5), ridge(235, 12, "#9E9C7C", 92, .9), ground(262, "#B3B77C", "#8D9660", 93, 3)]
    o.append('<g opacity=".95">' + '<ellipse cx="420" cy="360" rx="130" ry="18" fill="#9EC2D2"/><ellipse cx="660" cy="372" rx="170" ry="22" fill="#9EC2D2"/>' + '</g>')
    o.append(haze(250, 90, "#F2EBD9", .7) + haze(300, 120, "#F4EEDF", .55))
    o.append(rows("foot", 80, 336, 26, 11, "#2F4C7A", 2, 9, .72, False, 94))
    o.append(rows("foot", 100, 352, 24, 12, "#2F4C7A", 3, 9, .78, False, 95))
    o.append(rows("musket", 700, 372, 16, 13, "#4D5A4A", 3, 10, .8, True, 96))
    o.append(rows("gun", 560, 400, 4, 70, "#3A3128", 1, 0, .85, False, 97, 1))
    o.append(rows("horse", 470, 410, 6, 30, "#2F4C7A", 1, 0, .8, False, 98, 2))
    o.append(smoke(520, 380, 10, 99, "#E8E1D0", .6, 200, 24))
    o.append(haze(380, 100, "#F4EEDF", .35))
    return frame("".join(o))


def waterloo():
    o = [sky("#8E9498", "#BBB9AE", "#D2CBB0", .55), cloud(250, 60, 260, "#CFCFCB", .8), cloud(700, 90, 220, "#CFCFCB", .7), cloud(480, 40, 180, "#B8B8B6", .6),
         ridge(238, 20, "#8F9A6E", 101, 1.0, wiggle=.6), ground(260, "#A7B067", "#7F8A50", 102, 7)]
    o.append('<path d="M-10,300 Q300,286 540,296 T1040,288 V312 Q760,306 540,316 T-10,324 Z" fill="#B49A63" opacity=".8" filter="url(#wash)"/>')
    for x in range(0, 1024, 14): o.append('<path d="M%d,%d l1,-12 M%d,%d l3,-11" stroke="#C8B25F" stroke-width="1.4"/>' % (x, 340 + (x * 7) % 31, x + 5, 346 + (x * 3) % 23))
    # Hougoumont farm and smoke
    o.append('<g stroke="#2B1C12" stroke-width="2"><rect x="760" y="262" width="110" height="46" fill="#C9B79A"/><path d="M752,262 L815,232 L878,262 Z" fill="#8A4A38"/><rect x="800" y="270" width="16" height="22" fill="#6B5642"/></g>')
    o.append(smoke(820, 250, 14, 103, "#9A9690", .8, 90, 60))
    # squares
    for cx, cy in ((250, 384), (440, 400)):
        o.append(rows("musket", cx - 36, cy - 18, 6, 12, "#2F4C7A", 1, 0, .82, False, cx, 1))
        o.append(rows("musket", cx - 36, cy + 18, 6, 12, "#2F4C7A", 1, 0, .86, False, cx + 1, 1))
        o.append(rows("musket", cx - 36, cy, 2, 60, "#2F4C7A", 1, 0, .84, False, cx + 2, 1))
        o.append(rows("musket", cx - 16, cy - 8, 2, 20, "#2F4C7A", 1, 0, .8, False, cx + 3, 1))
    o.append(rows("horse", 600, 372, 9, 34, "#2D2F3A", 1, 0, .9, False, 104, 3))
    o.append(rows("horse", 660, 420, 6, 40, "#2D2F3A", 1, 0, .98, False, 105, 3))
    o.append(rows("gun", 120, 330, 3, 60, "#3A3128", 1, 0, .8, False, 106, 1))
    o.append(smoke(600, 360, 12, 107, "#B9B5AB", .6, 250, 18))
    return frame("".join(o))


def constantinople():
    o = [sky("#8F9CA8", "#E1CFA6", "#EFDFB6", .58), sun(180, 110, 26, "#FBEFC4", "#FFF3C9"), cloud(560, 64, 240, "#FFF3D8", .5),
         '<path d="M-10,190 Q260,176 520,188 T1040,182 V222 Q700,230 400,224 T-10,226 Z" fill="#7FA1B4" opacity=".85"/>',   # the Golden Horn and the sea behind the city
         ridge(236, 16, "#9B9F78", 111, 1.0, wiggle=.7), ground(272, "#B7B073", "#8D8A56", 112, 4)]
    # the double land wall: outer low wall, inner high wall with towers, a gate, and a breach where the guns have worked
    o.append('<g stroke="#2B1C12" stroke-width="2.2">'
             + '<rect x="-10" y="296" width="1050" height="26" fill="#B9AB8C"/>'
             + ''.join('<rect x="%d" y="288" width="9" height="10" fill="#A99B7C"/>' % x for x in range(-6, 1030, 20))
             + '<rect x="-10" y="226" width="1050" height="62" fill="#D2C6A6"/>'
             + ''.join('<rect x="%d" y="218" width="10" height="12" fill="#BFB292"/>' % x for x in range(-6, 1030, 22))
             + ''.join('<rect x="%d" y="190" width="40" height="98" fill="#DCD0B0"/><rect x="%d" y="182" width="12" height="12" fill="#C4B796"/><rect x="%d" y="182" width="12" height="12" fill="#C4B796"/><rect x="%d" y="182" width="12" height="12" fill="#C4B796"/>' % (x, x, x + 14, x + 28) for x in range(40, 1000, 150))
             + '<rect x="468" y="236" width="52" height="86" fill="#5C3F2A"/><path d="M468,236 Q494,206 520,236 Z" fill="#5C3F2A"/>'
             + '<path d="M690,226 L706,248 L720,236 L736,262 L748,246 L762,288 L690,288 Z" fill="#8B7A5E"/>'   # the breach: broken stone and rubble
             + '<path d="M670,296 l14,-8 l10,10 l18,-12 l12,12 l22,-6 l8,14 H670 Z" fill="#9C8B6C"/></g>')
    o.append('<g fill="#2B1C12"><path d="M700,190 V150" stroke="#2B1C12" stroke-width="2"/><path d="M700,150 H724 L716,160 L724,170 H700 Z" fill="#8E2A22"/></g>')   # a defender's banner above the breach
    o.append(smoke(716, 250, 14, 113, "#B9B2A0", .75, 90, 70))
    o.append(rows("foot", 700, 300, 5, 14, "#5C3A8A", 1, 0, .6, False, 114))   # defenders in the gap
    # the Ottoman camp and the great bombard in front of the wall
    o.append(rows("tent", 80, 372, 6, 60, "#C9B889", 2, 22, .95, False, 115, 4))
    o.append(rows("horsetail", 330, 386, 2, 200, "#6B2A22", 1, 0, .95, False, 116))
    o.append(rows("gun", 560, 392, 2, 90, "#2E2823", 1, 0, 1.5, False, 117, 1))
    o.append(rows("gun", 770, 408, 2, 80, "#2E2823", 1, 0, 1.0, True, 118, 1))
    o.append(rows("foot", 520, 430, 14, 16, "#7A2C22", 2, 12, .9, True, 119))
    o.append(rows("foot", 860, 440, 10, 17, "#7A2C22", 1, 0, 1.0, True, 120))
    o.append(smoke(600, 385, 12, 121, "#D5CDB6", .6, 180, 40))
    return frame("".join(o))


BATTLES = {"cannae": cannae, "thermopylae": thermopylae, "marathon": marathon, "leuctra": leuctra,
           "mohacs": mohacs, "vienna": vienna, "austerlitz": austerlitz, "waterloo": waterloo, "constantinople": constantinople}
HAS_AI_BRIEFING = {"cannae", "thermopylae", "marathon", "leuctra"}   # keep the existing AI briefing JPGs

# ------------------------------------------------------------------ era cards (portrait 360x480): one emblem each, no text
CW, CH = 360, 480


def card(sky_top, sky_bot, ground_c, emblem, seed):
    inner = ('<defs><linearGradient id="cs" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="%s"/><stop offset="1" stop-color="%s"/></linearGradient></defs>' % (sky_top, sky_bot)
             + '<rect width="%d" height="%d" fill="url(#cs)"/>' % (CW, CH)
             + '<g transform="translate(-332,-40) scale(.9)">' + ridge(520, 20, lerp(ground_c, "#FFFFFF", .2), seed, .8, 300, 1000, bottom=900) + '</g>'
             + '<path d="M-10,400 Q180,384 370,404 V490 H-10 Z" fill="%s" filter="url(#wash)"/>' % ground_c
             + emblem)
    return frame(inner, CW, CH).replace("viewBox", 'viewBox', 1)


def era_ancient():
    e = ('<circle cx="180" cy="130" r="38" fill="#FBEFC4" opacity=".9"/>'
         '<g stroke="%s" stroke-width="3"><rect x="52" y="210" width="26" height="190" fill="#E2D4B0"/><rect x="282" y="210" width="26" height="190" fill="#E2D4B0"/>'
         '<rect x="40" y="196" width="50" height="16" fill="#CDBF99"/><rect x="270" y="196" width="50" height="16" fill="#CDBF99"/><rect x="40" y="398" width="50" height="10" fill="#CDBF99"/><rect x="270" y="398" width="50" height="10" fill="#CDBF99"/></g>'
         '<g transform="translate(180,330)"><circle r="68" fill="#B8862B" stroke="%s" stroke-width="5"/><circle r="54" fill="none" stroke="%s" stroke-width="3"/><circle r="14" fill="%s"/>'
         '<path d="M-86,70 L96,-150" stroke="%s" stroke-width="5"/><path d="M96,-150 l-9,28 l22,-10 Z" fill="%s"/></g>'
         '<g fill="#5E7A3E" stroke="%s" stroke-width="1.5">%s</g>') % (
        INK, INK, INK, INK, INK, INK, INK, "".join('<ellipse cx="%d" cy="%d" rx="14" ry="6" transform="rotate(%d %d %d)"/>' % (x, y, a, x, y) for x, y, a in ((112, 420, -30), (130, 434, 10), (150, 442, 25), (248, 420, 30), (230, 434, -10), (210, 442, -25))))
    return card("#B8C6C0", "#EEDDAE", "#B9AA6A", e, 201)


def era_medieval():
    e = ('<g stroke="%s" stroke-width="3"><rect x="110" y="190" width="140" height="210" fill="#B9AE94"/><rect x="100" y="170" width="160" height="26" fill="#A89D84"/>' % INK
         + ''.join('<rect x="%d" y="150" width="20" height="26" fill="#A89D84"/>' % x for x in (100, 136, 172, 208, 240))
         + '<rect x="160" y="300" width="40" height="100" rx="20" fill="#4A3524"/><rect x="132" y="228" width="12" height="30" fill="#2B1C12"/><rect x="216" y="228" width="12" height="30" fill="#2B1C12"/></g>'
         '<path d="M180,150 V80" stroke="%s" stroke-width="3"/><path d="M180,80 H228 L216,96 L228,112 H180 Z" fill="#7A2C22" stroke="%s" stroke-width="2"/>'
         '<g transform="translate(88,360) rotate(-8)"><path d="M-30,-48 H30 V-6 Q30,34 0,56 Q-30,34 -30,-6 Z" fill="#3E5A7A" stroke="%s" stroke-width="5" stroke-linejoin="round"/><path d="M0,-48 V56 M-30,0 H30" stroke="#F0DEB0" stroke-width="7"/></g>'
         '<g transform="translate(280,330)"><path d="M-6,100 L26,-170" stroke="%s" stroke-width="6"/><path d="M26,-170 l-8,36 l22,-6 Z" fill="%s"/><path d="M14,-120 l30,10 l-6,22 l-28,-8 Z" fill="#B8862B" stroke="%s" stroke-width="2"/></g>') % (INK, INK, INK, INK, INK, INK)
    return card("#9FADB6", "#E6D8B0", "#9DA56B", e, 202)


def era_earlymodern():
    e = ('<g stroke="%s" stroke-width="3"><path d="M180,170 L300,250 L254,386 H106 L60,250 Z" fill="#B8A98B"/><path d="M180,200 L270,260 L238,360 H122 L90,260 Z" fill="#9D9066"/>' % INK
         + '<path d="M180,170 L214,150 L250,176 L226,214 Z M60,250 L40,282 L74,308 L96,270 Z M300,250 L320,282 L286,308 L264,270 Z" fill="#A9997A"/></g>'
         '<g transform="translate(180,350)"><path d="M-110,40 L100,-26" stroke="%s" stroke-width="7" stroke-linecap="round"/><path d="M-118,30 L-90,56 L-76,44 L-104,18 Z" fill="#6B4425" stroke="%s" stroke-width="2"/></g>'
         '<g transform="translate(120,300)"><path d="M0,120 L60,-190" stroke="%s" stroke-width="5"/><path d="M60,-190 l-9,30 l22,-8 Z" fill="%s"/></g>'
         '<g transform="translate(250,396)"><path d="M-34,-6 H12 L18,-14 H34 V4 H18 L12,-2 H-34 Z" fill="%s"/><circle cx="-14" cy="6" r="18" fill="none" stroke="%s" stroke-width="6"/><circle cx="-14" cy="6" r="4" fill="%s"/></g>'
         '<g fill="#D8D2C0" opacity=".85" filter="url(#soft)"><circle cx="292" cy="360" r="18"/><circle cx="312" cy="342" r="22"/><circle cx="298" cy="320" r="18"/></g>') % (INK, INK, INK, INK, INK, INK, INK)
    return card("#9CA8B2", "#E4D4AC", "#A3A66D", e, 203)


def era_napoleonic():
    e = ('<circle cx="180" cy="120" r="46" fill="#FFF1C2" opacity=".9"/><g fill="#EFE8D6" opacity=".8" filter="url(#soft)"><ellipse cx="180" cy="330" rx="200" ry="40"/></g>'
         '<g transform="translate(180,300)" stroke="%s" stroke-width="4" stroke-linejoin="round"><path d="M-70,-40 Q0,-110 70,-40 L50,-20 H-50 Z" fill="#2F4C7A"/><path d="M-60,-30 Q0,-66 60,-30" fill="none" stroke="#E4C766" stroke-width="5"/>'
         '<circle cx="0" cy="-60" r="9" fill="#C94A32"/><path d="M-72,-42 L-96,-20 L-60,-18 Z M72,-42 L96,-20 L60,-18 Z" fill="#2F4C7A"/></g>'
         '<g transform="translate(180,380)" stroke="%s" stroke-width="7" stroke-linecap="round"><path d="M-90,50 L90,-60"/><path d="M90,50 L-90,-60"/></g>'
         '<g transform="translate(60,396)"><path d="M-20,-8 H18 L22,-14 H38 V4 H22 L18,-2 H-20 Z" fill="%s"/><circle cx="-6" cy="6" r="18" fill="none" stroke="%s" stroke-width="6"/></g>'
         '<g transform="translate(296,396) scale(-1,1)"><path d="M-20,-8 H18 L22,-14 H38 V4 H22 L18,-2 H-20 Z" fill="%s"/><circle cx="-6" cy="6" r="18" fill="none" stroke="%s" stroke-width="6"/></g>') % (INK, INK, INK, INK, INK, INK)
    return card("#B5B3B6", "#EBD8B2", "#A7AD74", e, 204)


ERAS = {"ancient": era_ancient, "medieval": era_medieval, "earlymodern": era_earlymodern, "napoleonic": era_napoleonic}


# ------------------------------------------------------------------ output
def find_browser():
    for p in (r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", r"C:\Program Files\Microsoft\Edge\Application\msedge.exe", r"C:\Program Files\Google\Chrome\Application\chrome.exe"):
        if os.path.exists(p): return p
    return shutil.which("msedge") or shutil.which("chrome") or shutil.which("google-chrome")


def render(svg_path, png_path, w, h):
    b = find_browser()
    if not b: raise SystemExit("Edge or Chrome is needed for --png")
    if os.path.exists(png_path): os.remove(png_path)
    for attempt in range(25):   # headless Edge occasionally exits without writing the screenshot; retry
        cmd = [b, "--headless", "--hide-scrollbars", "--default-background-color=FFFFFFFF", "--virtual-time-budget=10000", "--window-size=%d,%d" % (w, h),
               "--screenshot=" + os.path.abspath(png_path), "file:///" + os.path.abspath(svg_path).replace("\\", "/")]
        proc = subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            proc.wait(timeout=60)
        except subprocess.TimeoutExpired:
            pass
        if proc.poll() is None or os.name == "nt":   # always clean up the whole process tree: orphaned Edge children exhaust memory on small PCs
            subprocess.run(["taskkill", "/T", "/F", "/PID", str(proc.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        if os.path.exists(png_path) and os.path.getsize(png_path) > 60000:   # a blank (unpainted) screenshot is only a few KB
            time.sleep(2)
            return
    raise SystemExit("could not render " + svg_path)


def ff(*args):
    for attempt in range(6):   # the PNG can still be locked by a slow browser process for a moment
        if subprocess.run(["ffmpeg", "-loglevel", "error", "-y"] + list(args)).returncode == 0: return
        time.sleep(5)
    raise SystemExit("ffmpeg failed: " + " ".join(args))


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    svg_dir = os.path.join(here, "cards")
    os.makedirs(svg_dir, exist_ok=True)
    art = os.path.join(here, "..", "..", "Assets", "Game", "Resources", "Art")
    for name, fn in list(BATTLES.items()) + [("era_" + k, v) for k, v in ERAS.items()]:
        open(os.path.join(svg_dir, name + ".svg"), "w", encoding="utf-8", newline="\n").write(fn())
    print("wrote SVGs to", svg_dir)
    if "--png" not in sys.argv: return
    tmp = os.path.join(svg_dir, "_tmp")
    os.makedirs(tmp, exist_ok=True)
    force = "--force" in sys.argv   # without it, outputs that already exist are kept (headless Edge is slow and flaky; rerun to resume)
    for name in BATTLES:
        thumb = os.path.join(art, "thumb_" + name + ".png")
        if not force and os.path.exists(thumb) and (name in HAS_AI_BRIEFING or os.path.exists(os.path.join(art, name + ".jpg"))): continue
        full = os.path.join(tmp, name + ".png")
        render(os.path.join(svg_dir, name + ".svg"), full, W, H)
        ff("-i", full, "-vf", "scale=512:240:flags=lanczos", os.path.join(art, "thumb_" + name + ".png"))
        if name not in HAS_AI_BRIEFING:
            ff("-i", full, "-q:v", "3", "-pix_fmt", "yuvj420p", os.path.join(art, name + ".jpg"))
    for name in ERAS:
        if not force and os.path.exists(os.path.join(art, "era_" + name + ".png")): continue
        full = os.path.join(tmp, "era_" + name + ".png")
        render(os.path.join(svg_dir, "era_" + name + ".svg"), full, CW, CH)
        shutil.copy(full, os.path.join(art, "era_" + name + ".png"))
    shutil.rmtree(tmp, ignore_errors=True)
    print("rendered into", art)


if __name__ == "__main__":
    main()

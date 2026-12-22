import math
import os
import random
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SVG_DIR = os.path.join(ROOT, "tools", "sprites", "svg")
PNG_DIR = os.path.join(ROOT, "RiverRiderContent", "Textures")
CHROME = os.environ.get("CHROME", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome")

FONT = "'Avenir Next', 'Avenir', 'Helvetica Neue', Arial, sans-serif"

W, H = 800, 600


def svg(width, height, body, defs=""):
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" '
        f'viewBox="0 0 {width} {height}">\n<defs>{defs}</defs>\n{body}\n</svg>\n'
    )


def lin(id_, stops, x1=0, y1=0, x2=0, y2=1):
    s = "".join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in stops)
    return f'<linearGradient id="{id_}" x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}">{s}</linearGradient>'


def rad(id_, stops, cx=0.5, cy=0.5, r=0.5):
    s = "".join(
        f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o, c, a in stops
    )
    return f'<radialGradient id="{id_}" cx="{cx}" cy="{cy}" r="{r}">{s}</radialGradient>'


def jet(palette, prefix):
    p = prefix
    defs = (
        lin(f"{p}body", [(0, palette["body_l"]), (0.5, palette["body_m"]), (1, palette["body_r"])], 0, 0, 1, 0)
        + lin(f"{p}wing", [(0, palette["wing_a"]), (1, palette["wing_b"])], 0, 0, 0, 1)
        + lin(f"{p}glass", [(0, "#bfefff"), (0.45, "#3aa7e0"), (1, "#0b3d66")], 0, 0, 0, 1)
        + rad(f"{p}flame", [(0, "#fff6c2", 1), (0.45, "#ffb02e", 0.95), (1, "#ff5a1f", 0)])
    )
    accent = palette["accent"]
    body = f"""
  <ellipse cx="64" cy="138" rx="9" ry="7" fill="url(#{p}flame)"/>
  <path d="M64 104 L98 128 L96 136 L64 128 L32 136 L30 128 Z" fill="url(#{p}wing)" stroke="{palette['line']}" stroke-width="1.5" stroke-linejoin="round"/>
  <path d="M64 42 L120 92 L118 104 L70 96 L58 96 L10 104 L8 92 Z" fill="url(#{p}wing)" stroke="{palette['line']}" stroke-width="1.5" stroke-linejoin="round"/>
  <path d="M104 84 L120 92 L118 104 L106 102 Z" fill="{accent}"/>
  <path d="M24 84 L8 92 L10 104 L22 102 Z" fill="{accent}"/>
  <path d="M64 4 C71 18 75 36 76 60 L75 124 Q64 134 53 124 L52 60 C53 36 57 18 64 4 Z" fill="url(#{p}body)" stroke="{palette['line']}" stroke-width="1.5" stroke-linejoin="round"/>
  <path d="M64 6 C67 14 69 22 70 30 L58 30 C59 22 61 14 64 6 Z" fill="{palette['nose']}"/>
  <ellipse cx="64" cy="48" rx="7.5" ry="15" fill="url(#{p}glass)" stroke="{palette['line']}" stroke-width="1.2"/>
  <ellipse cx="62" cy="43" rx="2.4" ry="6" fill="#ffffff" fill-opacity="0.65"/>
  <rect x="61" y="70" width="6" height="40" rx="3" fill="{accent}" fill-opacity="0.9"/>
  <rect x="56" y="122" width="16" height="7" rx="3" fill="#2b2f36"/>
"""
    return defs, body


PLAYER = dict(
    body_l="#ffffff", body_m="#e9eef3", body_r="#aab6c3",
    wing_a="#e6ecf2", wing_b="#9fadbc",
    accent="#16c1d6", nose="#2b3440", line="#4a5868",
)

ENEMY = dict(
    body_l="#5a5f6b", body_m="#3a3f4a", body_r="#1f232b",
    wing_a="#d8343c", wing_b="#7a1218",
    accent="#ffcf33", nose="#d8343c", line="#14161b",
)


def player_svg():
    d, b = jet(PLAYER, "p")
    return svg(128, 144, b, d)


def enemy_svg():
    d, b = jet(ENEMY, "e")
    return svg(128, 144, f'<g transform="rotate(180 64 72)">{b}</g>', d)


def missile_svg():
    defs = (
        lin("mb", [(0, "#f3f5f7"), (0.5, "#b9c2cc"), (1, "#6b7682")])
        + lin("mn", [(0, "#ff6b5a"), (1, "#a8121a")])
        + lin("mfl", [(0, "#ff5a1f"), (0.6, "#ffb02e"), (1, "#fff6c2")], 1, 0, 0, 0)
        + rad("mg", [(0, "#ffd36b", 0.8), (1, "#ff7a1f", 0)])
    )
    body = """
  <ellipse cx="146" cy="28" rx="22" ry="14" fill="url(#mg)"/>
  <path d="M124 22 C140 22 152 25 166 28 C152 31 140 34 124 34 Z" fill="url(#mfl)"/>
  <path d="M106 18 L124 4 L130 4 L122 20 Z" fill="#3c444e"/>
  <path d="M106 38 L124 52 L130 52 L122 36 Z" fill="#3c444e"/>
  <rect x="34" y="18" width="92" height="20" rx="6" fill="url(#mb)" stroke="#47515c" stroke-width="1.2"/>
  <rect x="58" y="18" width="7" height="20" fill="#ffcf33"/>
  <rect x="66" y="18" width="4" height="20" fill="#2b2f36"/>
  <path d="M36 18 C20 19 10 23 4 28 C10 33 20 37 36 38 Z" fill="url(#mn)" stroke="#5e0b10" stroke-width="1.2"/>
  <path d="M74 18 L84 10 L90 10 L86 18 Z" fill="#3c444e"/>
  <path d="M74 38 L84 46 L90 46 L86 38 Z" fill="#3c444e"/>
  <rect x="40" y="21" width="80" height="4" rx="2" fill="#ffffff" fill-opacity="0.55"/>
"""
    return svg(170, 56, body, defs)


def bullet_svg():
    defs = (
        rad("bg", [(0, "#fff3a6", 0.9), (0.5, "#ffc93c", 0.45), (1, "#ff9a1f", 0)])
        + lin("bc", [(0, "#ffffff"), (0.6, "#fff1a0"), (1, "#ffb52e")])
    )
    body = """
  <ellipse cx="12" cy="32" rx="12" ry="32" fill="url(#bg)"/>
  <rect x="7" y="6" width="10" height="50" rx="5" fill="url(#bc)"/>
  <rect x="9.5" y="9" width="3" height="30" rx="1.5" fill="#ffffff"/>
"""
    return svg(24, 64, body, defs)


def cloud_shape(fill="#ffffff"):
    puffs = [
        (128, 150, 70), (78, 158, 50), (180, 160, 52),
        (100, 118, 52), (156, 112, 58), (128, 96, 44),
        (52, 176, 32), (206, 178, 34),
    ]
    return "".join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}"/>' for x, y, r in puffs)


def cloud_svg():
    defs = (
        '<filter id="soft" x="-20%" y="-20%" width="140%" height="140%">'
        '<feGaussianBlur stdDeviation="5"/></filter>'
        + lin("cs", [(0, "#ffffff"), (0.7, "#f2f6fb"), (1, "#cdd9e6")])
    )
    body = f"""
  <g filter="url(#soft)">
    <g fill="url(#cs)">{cloud_shape('url(#cs)')}</g>
  </g>
"""
    return svg(256, 256, body, defs)


def bank_x(y, base, phase):
    return (
        base
        + 26 * math.sin(2 * math.pi * y / H + phase)
        + 10 * math.sin(2 * math.pi * y / (H / 3) + phase * 1.7)
    )


def bank_path(left_base, right_base, pad, step=10):
    left = [(bank_x(y, left_base, 0.0) - pad, y) for y in range(-step, H + 2 * step, step)]
    right = [(bank_x(y, right_base, 2.1) + pad, y) for y in range(H + step, -2 * step, -step)]
    pts = left + right
    return "M" + " L".join(f"{x:.1f} {y:.1f}" for x, y in pts) + " Z"


def wrapped(items, margin):
    out = []
    for it in items:
        out.append(it)
        y = it[1]
        if y < margin:
            out.append((it[0], y + H) + tuple(it[2:]))
        if y > H - margin:
            out.append((it[0], y - H) + tuple(it[2:]))
    return out


def background_svg():
    rnd = random.Random(7)
    defs = (
        lin("water", [(0, "#2a8fd0"), (0.5, "#1a64a8"), (1, "#2a8fd0")], 0, 0, 1, 0)
        + lin("grass", [(0, "#4f9a3c"), (0.5, "#5aa845"), (1, "#4a9238")], 0, 0, 1, 0)
        + rad("tree", [(0, "#7cc35a", 1), (0.6, "#3f8a2e", 1), (1, "#2a6420", 1)], 0.38, 0.35, 0.7)
        + '<filter id="noise" x="0" y="0" width="100%" height="100%">'
          '<feTurbulence type="fractalNoise" baseFrequency="0.035" numOctaves="3" stitchTiles="stitch" seed="3"/>'
          '<feColorMatrix type="matrix" values="0 0 0 0 0  0 0 0 0 0.08  0 0 0 0 0  0 0 0 0.5 -0.12"/>'
          '</filter>'
        + '<filter id="blur2"><feGaussianBlur stdDeviation="2"/></filter>'
    )

    left, right = 262, 538
    parts = [f'<rect width="{W}" height="{H}" fill="url(#grass)"/>']
    parts.append(f'<rect width="{W}" height="{H}" filter="url(#noise)"/>')

    parts.append(f'<path d="{bank_path(left, right, 16)}" fill="#d8c48e"/>')
    parts.append(f'<path d="{bank_path(left, right, 6)}" fill="#3fa3d6"/>')
    parts.append(f'<path d="{bank_path(left, right, 0)}" fill="url(#water)"/>')

    waves = []
    for _ in range(34):
        y = rnd.uniform(0, H)
        lx = bank_x(y, left, 0.0) + 24
        rx = bank_x(y, right, 2.1) - 24
        x = rnd.uniform(lx, rx - 40)
        waves.append((x, y, rnd.uniform(18, 46), rnd.uniform(0.12, 0.3)))
    for x, y, length, alpha in wrapped(waves, 10):
        parts.append(
            f'<rect x="{x:.1f}" y="{y:.1f}" width="{length:.1f}" height="3" rx="1.5" '
            f'fill="#ffffff" fill-opacity="{alpha:.2f}"/>'
        )

    trees = []
    for _ in range(70):
        y = rnd.uniform(0, H)
        side = rnd.choice((-1, 1))
        if side < 0:
            x = rnd.uniform(6, bank_x(y, left, 0.0) - 40)
        else:
            x = rnd.uniform(bank_x(y, right, 2.1) + 40, W - 6)
        trees.append((x, y, rnd.uniform(12, 24)))
    trees.sort(key=lambda t: t[1])
    for x, y, r in wrapped(trees, 30):
        parts.append(
            f'<circle cx="{x + r * 0.35:.1f}" cy="{y + r * 0.45:.1f}" r="{r:.1f}" '
            f'fill="#14310f" fill-opacity="0.35" filter="url(#blur2)"/>'
        )
        parts.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="url(#tree)"/>')

    rocks = []
    for _ in range(10):
        y = rnd.uniform(0, H)
        side = rnd.choice((-1, 1))
        x = bank_x(y, left, 0.0) + rnd.uniform(6, 20) if side < 0 else bank_x(y, right, 2.1) - rnd.uniform(6, 20)
        rocks.append((x, y, rnd.uniform(4, 8)))
    for x, y, r in wrapped(rocks, 10):
        parts.append(f'<ellipse cx="{x:.1f}" cy="{y:.1f}" rx="{r * 1.3:.1f}" ry="{r:.1f}" fill="#8a8f96"/>')
        parts.append(f'<ellipse cx="{x - r * 0.3:.1f}" cy="{y - r * 0.3:.1f}" rx="{r * 0.6:.1f}" ry="{r * 0.4:.1f}" fill="#c3c8ce"/>')

    return svg(W, H, "\n".join(parts), defs)


def menu_svg():
    defs = (
        lin("sky", [(0, "#0d2a4a"), (0.55, "#1d5f9e"), (1, "#5fb0e6")])
        + lin("title", [(0, "#ffffff"), (0.55, "#e8f4ff"), (1, "#9fd3ff")])
        + '<filter id="tshadow" x="-10%" y="-30%" width="120%" height="160%">'
          '<feDropShadow dx="0" dy="6" stdDeviation="5" flood-color="#04101f" flood-opacity="0.7"/></filter>'
        + '<filter id="cblur" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="6"/></filter>'
        + '<filter id="jshadow" x="-20%" y="-20%" width="140%" height="140%">'
          '<feColorMatrix type="matrix" values="0 0 0 0 0.02  0 0 0 0 0.06  0 0 0 0 0.12  0 0 0 0.35 0"/>'
          '<feGaussianBlur stdDeviation="4"/></filter>'
    )
    pd, pb = jet(PLAYER, "p")
    defs += pd

    parts = [f'<rect width="{W}" height="{H}" fill="url(#sky)"/>']

    for cx, cy, s, a in [(120, 470, 1.6, 0.55), (650, 500, 1.9, 0.5), (420, 560, 1.4, 0.45), (700, 210, 0.9, 0.35), (90, 250, 0.8, 0.3)]:
        parts.append(
            f'<g transform="translate({cx - 128 * s:.0f} {cy - 140 * s:.0f}) scale({s})" '
            f'opacity="{a}" filter="url(#cblur)">{cloud_shape()}</g>'
        )

    for x, y, s, ang in [(115, 320, 0.95, 18), (685, 340, 0.95, -18), (95, 515, 0.6, 10), (710, 520, 0.6, -10)]:
        parts.append(
            f'<g transform="translate({x + 22 * s:.0f} {y + 30 * s:.0f}) rotate({ang}) scale({s}) translate(-64 -72)" '
            f'filter="url(#jshadow)">{pb}</g>'
        )
        parts.append(
            f'<g transform="translate({x} {y}) rotate({ang}) scale({s}) translate(-64 -72)">{pb}</g>'
        )

    parts.append(
        f'<g filter="url(#tshadow)">'
        f'<text x="400" y="150" text-anchor="middle" font-family="{FONT}" font-size="92" '
        f'font-weight="800" font-style="italic" letter-spacing="4" fill="url(#title)" '
        f'stroke="#0b2c52" stroke-width="3" paint-order="stroke">RIVER RIDER</text></g>'
    )
    parts.append(
        f'<rect x="250" y="172" width="300" height="4" rx="2" fill="#16c1d6"/>'
    )
    return svg(W, H, "\n".join(parts), defs)


BTN_W, BTN_H = 260, 72


def button_svg(label, hover):
    top, bottom = ("#ffb066", "#f0622d") if hover else ("#ff9147", "#d9481e")
    border = "#ffe2c4" if hover else "#ffbf8f"
    defs = (
        lin("bf", [(0, top), (1, bottom)])
        + lin("shine", [(0, "#ffffff"), (1, "#ffffff")])
        + '<filter id="ts"><feDropShadow dx="0" dy="2" stdDeviation="1.2" flood-color="#5a1a05" flood-opacity="0.75"/></filter>'
    )
    body = f"""
  <rect x="3" y="7" width="{BTN_W - 6}" height="{BTN_H - 8}" rx="16" fill="#5a1a05" fill-opacity="0.45"/>
  <rect x="3" y="3" width="{BTN_W - 6}" height="{BTN_H - 10}" rx="16" fill="url(#bf)" stroke="{border}" stroke-width="{3 if hover else 2}"/>
  <rect x="12" y="8" width="{BTN_W - 24}" height="{(BTN_H - 10) * 0.38:.0f}" rx="10" fill="url(#shine)" fill-opacity="{0.28 if hover else 0.2}"/>
  <text x="{BTN_W / 2}" y="{BTN_H / 2 + 8}" text-anchor="middle" font-family="{FONT}" font-size="28" font-weight="800"
        letter-spacing="2" fill="#ffffff" filter="url(#ts)">{label}</text>
"""
    return svg(BTN_W, BTN_H, body, defs)


def helicopter_svg():
    defs = (
        lin("hb", [(0, "#8a9a4a"), (0.5, "#6b7a34"), (1, "#3f4a1c")], 0, 0, 1, 0)
        + lin("hg", [(0, "#c9f1ff"), (0.5, "#3aa7e0"), (1, "#0b3d66")])
    )
    body = """
  <g transform="rotate(180 48 56)">
    <rect x="16" y="34" width="5" height="44" rx="2.5" fill="#2b2f24"/>
    <rect x="75" y="34" width="5" height="44" rx="2.5" fill="#2b2f24"/>
    <rect x="20" y="44" width="56" height="4" fill="#2b2f24"/>
    <rect x="20" y="66" width="56" height="4" fill="#2b2f24"/>
    <rect x="44.5" y="74" width="7" height="32" rx="3" fill="url(#hb)" stroke="#2b3215" stroke-width="1.2"/>
    <rect x="32" y="96" width="32" height="7" rx="3.5" fill="#55632a" stroke="#2b3215" stroke-width="1.2"/>
    <ellipse cx="57" cy="103" rx="2.5" ry="9" fill="#2b2f24" fill-opacity="0.6"/>
    <ellipse cx="48" cy="54" rx="22" ry="29" fill="url(#hb)" stroke="#2b3215" stroke-width="1.5"/>
    <ellipse cx="48" cy="36" rx="15" ry="13" fill="url(#hg)" stroke="#2b3215" stroke-width="1.2"/>
    <ellipse cx="44" cy="32" rx="4" ry="5" fill="#ffffff" fill-opacity="0.6"/>
    <rect x="40" y="60" width="16" height="12" rx="3" fill="#3f4a1c"/>
    <circle cx="48" cy="56" r="5" fill="#2b2f24"/>
  </g>
"""
    return svg(96, 112, body, defs)


def rotor_svg():
    body = """
  <circle cx="64" cy="64" r="60" fill="#1c1f24" fill-opacity="0.12"/>
  <g fill="#23272e" fill-opacity="0.9">
    <rect x="60" y="4" width="8" height="120" rx="4"/>
    <rect x="4" y="60" width="120" height="8" rx="4"/>
  </g>
  <circle cx="64" cy="64" r="7" fill="#3a3f47"/>
"""
    return svg(128, 128, body)


def interceptor_svg():
    defs = (
        lin("ib", [(0, "#8a4fc0"), (0.5, "#5b2a86"), (1, "#2d1245")], 0, 0, 1, 0)
        + lin("iw", [(0, "#6d36a0"), (1, "#2a0f40")])
        + lin("ig", [(0, "#ffd0f0"), (0.5, "#ff5fb8"), (1, "#7a0f4e")])
        + rad("if", [(0, "#e9ddff", 1), (0.45, "#a46bff", 0.9), (1, "#5b2aff", 0)])
    )
    body = """
  <g transform="rotate(180 48 56)">
    <ellipse cx="48" cy="106" rx="7" ry="6" fill="url(#if)"/>
    <path d="M48 46 L92 94 L88 102 L48 96 L8 102 L4 94 Z" fill="url(#iw)" stroke="#1a0828" stroke-width="1.5" stroke-linejoin="round"/>
    <path d="M80 86 L92 94 L88 102 L78 100 Z" fill="#ff3fa4"/>
    <path d="M16 86 L4 94 L8 102 L18 100 Z" fill="#ff3fa4"/>
    <path d="M48 28 L66 42 L64 47 L48 43 L32 47 L30 42 Z" fill="url(#iw)" stroke="#1a0828" stroke-width="1.2" stroke-linejoin="round"/>
    <path d="M48 4 C53 16 55 32 55 50 L54 100 Q48 108 42 100 L41 50 C41 32 43 16 48 4 Z" fill="url(#ib)" stroke="#1a0828" stroke-width="1.5" stroke-linejoin="round"/>
    <ellipse cx="48" cy="32" rx="5" ry="11" fill="url(#ig)" stroke="#1a0828" stroke-width="1"/>
    <rect x="46" y="56" width="4" height="34" rx="2" fill="#ff3fa4" fill-opacity="0.85"/>
  </g>
"""
    return svg(96, 112, body, defs)


def gunboat_svg():
    defs = (
        lin("gh", [(0, "#b3bcc6"), (0.5, "#8d97a3"), (1, "#4e5862")], 0, 0, 1, 0)
        + lin("gw", [(0, "#ffffff"), (1, "#ffffff")])
        + '<filter id="gwb" x="-30%" y="-10%" width="160%" height="120%"><feGaussianBlur stdDeviation="2.5"/></filter>'
    )
    body = """
  <g filter="url(#gwb)" fill="#ffffff">
    <path d="M14 116 L2 158 L12 158 L22 118 Z" fill-opacity="0.55"/>
    <path d="M50 116 L62 158 L52 158 L42 118 Z" fill-opacity="0.55"/>
    <ellipse cx="32" cy="124" rx="16" ry="10" fill-opacity="0.65"/>
  </g>
  <path d="M32 4 C46 18 54 40 54 70 L52 116 Q32 124 12 116 L10 70 C10 40 18 18 32 4 Z" fill="url(#gh)" stroke="#2f363d" stroke-width="1.6"/>
  <path d="M32 14 C41 26 46 42 46 66 L45 108 Q32 113 19 108 L18 66 C18 42 23 26 32 14 Z" fill="#c9b58a"/>
  <path d="M24 20 L40 20" stroke="#ffffff" stroke-opacity="0.4" stroke-width="2"/>
  <rect x="20" y="72" width="24" height="26" rx="4" fill="#4e5862" stroke="#2f363d" stroke-width="1.2"/>
  <rect x="23" y="75" width="18" height="6" rx="2" fill="#8fd3ff"/>
  <rect x="14" y="100" width="36" height="5" fill="#c0392b"/>
  <circle cx="32" cy="48" r="13" fill="#59636e" stroke="#2f363d" stroke-width="1.2"/>
"""
    return svg(64, 160, body, defs)


def turret_svg():
    defs = lin("tt", [(0, "#7a848f"), (1, "#3a4249")], 0, 0, 1, 1)
    body = """
  <rect x="20.5" y="1" width="7" height="24" rx="2" fill="#2a3036" stroke="#15191d" stroke-width="1"/>
  <circle cx="24" cy="24" r="11" fill="url(#tt)" stroke="#15191d" stroke-width="1.5"/>
  <circle cx="21" cy="21" r="3" fill="#ffffff" fill-opacity="0.35"/>
"""
    return svg(48, 48, body, defs)


def bomber_svg():
    defs = (
        lin("bb", [(0, "#7d8775"), (0.5, "#5d6658"), (1, "#363c33")], 0, 0, 1, 0)
        + lin("bw", [(0, "#6e7867"), (1, "#3c4238")])
        + lin("bg2", [(0, "#c9f1ff"), (0.5, "#3aa7e0"), (1, "#0b3d66")])
    )
    engines = ""
    for x in (58, 92, 164, 198):
        engines += (
            f'<ellipse cx="{x}" cy="86" rx="9" ry="20" fill="#2f342c" stroke="#1b1f19" stroke-width="1.2"/>'
            f'<circle cx="{x}" cy="68" r="15" fill="#1b1f19" fill-opacity="0.18"/>'
            f'<rect x="{x - 15}" y="66.5" width="30" height="3" rx="1.5" fill="#1b1f19" fill-opacity="0.7"/>'
        )
    body = f"""
  <g transform="rotate(180 128 96)">
    <path d="M128 152 L178 170 L178 180 L128 174 L78 180 L78 170 Z" fill="url(#bw)" stroke="#1b1f19" stroke-width="1.5" stroke-linejoin="round"/>
    <path d="M128 70 L250 90 L250 108 L128 106 L6 108 L6 90 Z" fill="url(#bw)" stroke="#1b1f19" stroke-width="1.5" stroke-linejoin="round"/>
    <path d="M236 90 L250 90 L250 108 L236 108 Z" fill="#c0392b"/>
    <path d="M20 90 L6 90 L6 108 L20 108 Z" fill="#c0392b"/>
    {engines}
    <path d="M128 6 C142 16 146 40 146 70 L144 168 Q128 184 112 168 L110 70 C110 40 114 16 128 6 Z" fill="url(#bb)" stroke="#1b1f19" stroke-width="1.6"/>
    <ellipse cx="128" cy="30" rx="11" ry="16" fill="url(#bg2)" stroke="#1b1f19" stroke-width="1.2"/>
    <ellipse cx="125" cy="25" rx="3" ry="6" fill="#ffffff" fill-opacity="0.55"/>
    <circle cx="128" cy="96" r="9" fill="#c0392b" stroke="#1b1f19" stroke-width="1"/>
    <rect x="122" y="120" width="12" height="36" rx="3" fill="#2f342c"/>
  </g>
"""
    return svg(256, 192, body, defs)


def enemy_bullet_svg():
    defs = rad("eb", [(0, "#ffffff", 1), (0.25, "#ffe3a0", 1), (0.55, "#ff5a2a", 0.85), (1, "#ff2a2a", 0)])
    return svg(24, 24, '<circle cx="12" cy="12" r="12" fill="url(#eb)"/>', defs)


def laser_svg():
    defs = (
        '<linearGradient id="lz" x1="0" y1="0" x2="1" y2="0">'
        '<stop offset="0" stop-color="#1ec8ff" stop-opacity="0"/>'
        '<stop offset="0.3" stop-color="#1ec8ff" stop-opacity="0.95"/>'
        '<stop offset="0.5" stop-color="#ffffff" stop-opacity="1"/>'
        '<stop offset="0.7" stop-color="#1ec8ff" stop-opacity="0.95"/>'
        '<stop offset="1" stop-color="#1ec8ff" stop-opacity="0"/>'
        '</linearGradient>'
    )
    return svg(16, 96, '<rect x="0" y="0" width="16" height="96" rx="8" fill="url(#lz)"/>', defs)


def rocket_svg():
    defs = (
        lin("rk", [(0, "#ffffff"), (0.5, "#dfe4ea"), (1, "#8c97a4")], 0, 0, 1, 0)
        + rad("rf", [(0, "#fff6c2", 1), (0.5, "#ffb02e", 0.95), (1, "#ff5a1f", 0)], 0.5, 0.3, 0.6)
    )
    body = (
        '<ellipse cx="12" cy="57" rx="4.5" ry="6.5" fill="url(#rf)"/>'
        '<path d="M6 36 L1 50 L6 48 Z" fill="#e8402f" stroke="#3a4450" stroke-width="1"/>'
        '<path d="M18 36 L23 50 L18 48 Z" fill="#e8402f" stroke="#3a4450" stroke-width="1"/>'
        '<path d="M12 2 C17 8 18 14 18 20 L18 48 L6 48 L6 20 C6 14 7 8 12 2 Z" fill="url(#rk)" stroke="#3a4450" stroke-width="1.2"/>'
        '<path d="M12 2 C15 6 16.5 9 17.2 13 L6.8 13 C7.5 9 9 6 12 2 Z" fill="#e8402f"/>'
        '<rect x="8" y="47" width="8" height="4" rx="1" fill="#2b2f36"/>'
    )
    return svg(24, 64, body, defs)


def powerup_svg():
    defs = rad("pu", [(0, "#ffffff", 1), (0.6, "#e6e6e6", 1), (1, "#a8a8a8", 1)], 0.4, 0.35, 0.7)
    body = (
        '<circle cx="32" cy="32" r="29" fill="url(#pu)" stroke="#ffffff" stroke-width="3"/>'
        '<circle cx="32" cy="32" r="22" fill="none" stroke="#5a5a5a" stroke-opacity="0.45" stroke-width="2"/>'
        '<ellipse cx="24" cy="19" rx="9" ry="5" fill="#ffffff" fill-opacity="0.8"/>'
    )
    return svg(64, 64, body, defs)


def shield_svg():
    defs = rad("sh", [(0, "#78b4ff", 0), (0.7, "#78b4ff", 0.12), (0.92, "#a8d4ff", 0.55), (1, "#ffffff", 0)])
    body = (
        '<circle cx="80" cy="80" r="78" fill="url(#sh)"/>'
        '<circle cx="80" cy="80" r="70" fill="none" stroke="#d8ecff" stroke-opacity="0.85" stroke-width="3"/>'
        '<path d="M38 46 A52 52 0 0 1 80 26" fill="none" stroke="#ffffff" stroke-opacity="0.9" stroke-width="4" stroke-linecap="round"/>'
    )
    return svg(160, 160, body, defs)


SPRITES = {
    "player": (player_svg, 128, 144),
    "enemy_plane": (enemy_svg, 128, 144),
    "missile": (missile_svg, 170, 56),
    "bullet": (bullet_svg, 24, 64),
    "cloud": (cloud_svg, 256, 256),
    "background": (background_svg, W, H),
    "menu": (menu_svg, W, H),
    "btn_play": (lambda: button_svg("JOGAR", False), BTN_W, BTN_H),
    "btn_play_hover": (lambda: button_svg("JOGAR", True), BTN_W, BTN_H),
    "btn_help": (lambda: button_svg("COMO JOGAR", False), BTN_W, BTN_H),
    "btn_help_hover": (lambda: button_svg("COMO JOGAR", True), BTN_W, BTN_H),
    "btn_exit": (lambda: button_svg("SAIR", False), BTN_W, BTN_H),
    "btn_exit_hover": (lambda: button_svg("SAIR", True), BTN_W, BTN_H),
    "helicopter": (helicopter_svg, 96, 112),
    "rotor": (rotor_svg, 128, 128),
    "interceptor": (interceptor_svg, 96, 112),
    "gunboat": (gunboat_svg, 64, 160),
    "turret": (turret_svg, 48, 48),
    "bomber": (bomber_svg, 256, 192),
    "enemy_bullet": (enemy_bullet_svg, 24, 24),
    "laser": (laser_svg, 16, 96),
    "rocket": (rocket_svg, 24, 64),
    "powerup": (powerup_svg, 64, 64),
    "shield": (shield_svg, 160, 160),
}


def render(svg_path, png_path, width, height):
    subprocess.run(
        [
            CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars",
            "--default-background-color=00000000", "--force-device-scale-factor=1",
            f"--window-size={width},{height}", f"--screenshot={png_path}", "file://" + svg_path,
        ],
        check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
    )


def main():
    svg_only = "--svg-only" in sys.argv
    os.makedirs(SVG_DIR, exist_ok=True)
    os.makedirs(PNG_DIR, exist_ok=True)
    for name, (fn, width, height) in SPRITES.items():
        svg_path = os.path.join(SVG_DIR, name + ".svg")
        with open(svg_path, "w", encoding="utf-8") as f:
            f.write(fn())
        if not svg_only:
            render(svg_path, os.path.join(PNG_DIR, name + ".png"), width, height)
        print(name)


if __name__ == "__main__":
    main()

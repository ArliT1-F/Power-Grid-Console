"""RimWorld-style Power Management Console sprites.
Vanilla rules followed: 64 px per cell, top-down view, darker front-depth band along the bottom edge
(never rotated), neutral steel greys with brass accents, dark screens with amber glyphs, crisp black
outline, panel seams (dark line + light line), small rivets. Drawn at 4x and downsampled."""
import cairocffi as cairo, math, os, sys
import numpy as np
from PIL import Image

import pathlib
OUT = str(pathlib.Path(__file__).resolve().parents[2])
SS = 4                      # geometry units per base pixel (all coordinates below assume this)
RES = 4                     # output resolution multiplier: 4 -> 256 px per cell (base art is 64 px per cell)
CANVAS = 136                # final px: body plus a thin margin for the outline (drawSize 2.125)
BODY = 128                  # 2x2 footprint at 64 px/cell
C = CANVAS * SS
B = BODY * SS
M = (C - B) / 2             # margin

def rgb(h, a=1.0): return (((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255, a)
def src(c, h, a=1.0): c.set_source_rgba(*rgb(h, a))
def rr(c, x, y, w, h, r):
    r = min(r, w / 2, h / 2)
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
def vgrad(c, y0, y1, top, bot):
    g = cairo.LinearGradient(0, y0, 0, y1); g.add_color_stop_rgba(0, *rgb(top)); g.add_color_stop_rgba(1, *rgb(bot)); c.set_source(g)

OUTLINE = 0x0B0B0B
STEEL_L, STEEL, STEEL_D, STEEL_DD = 0xA3A3A3, 0x8A8A8A, 0x6B6B6B, 0x4C4C4C
BRASS_L, BRASS, BRASS_D = 0xB8925A, 0x8F6B3A, 0x5E4423
SCREEN, GLYPH, GLYPH_D = 0x1C2120, 0xC9A23F, 0x7D6526
LAMP_G, LAMP_A = 0x86A05E, 0xC99A3C

def seam(c, x0, y0, x1, y1, w=3):
    """Vanilla-style panel seam: dark groove with a light lip beside it."""
    c.set_line_width(w); src(c, STEEL_DD, 0.9); c.move_to(x0, y0); c.line_to(x1, y1); c.stroke()
    dx, dy = (0, w) if y0 == y1 else (w, 0)
    c.set_line_width(w * 0.7); src(c, STEEL_L, 0.7); c.move_to(x0 + dx, y0 + dy); c.line_to(x1 + dx, y1 + dy); c.stroke()

def rivet(c, x, y, r=5):
    c.arc(x, y, r, 0, 2 * math.pi); src(c, STEEL_DD); c.fill()
    c.arc(x - r * 0.3, y - r * 0.3, r * 0.55, 0, 2 * math.pi); src(c, STEEL_L); c.fill()

def bevel_box(c, x, y, w, h, r, fill_top, fill_bot, line=4):
    rr(c, x, y, w, h, r); vgrad(c, y, y + h, fill_top, fill_bot); c.fill_preserve()
    c.set_line_width(line); src(c, OUTLINE, 0.85); c.stroke()
    # top highlight / bottom shade inside the box
    c.set_line_width(line * 0.8)
    src(c, 0xFFFFFF, 0.22); c.move_to(x + r, y + line); c.line_to(x + w - r, y + line); c.stroke()
    src(c, 0x000000, 0.25); c.move_to(x + r, y + h - line); c.line_to(x + w - r, y + h - line); c.stroke()

def housing(c):
    x, y, w, h = M, M, B, B
    band = B * 0.10
    # body
    rr(c, x, y, w, h, 22); vgrad(c, y, y + h, 0x959595, 0x7E7E7E); c.fill()
    # front depth band (always at the bottom of the image, like vanilla)
    c.save(); rr(c, x, y, w, h, 22); c.clip()
    vgrad(c, y + h - band, y + h, 0x6A6A6A, 0x555555); c.rectangle(x, y + h - band, w, band); c.fill()
    src(c, STEEL_L, 0.55); c.set_line_width(3); c.move_to(x, y + h - band); c.line_to(x + w, y + h - band); c.stroke()
    # feet notches in the band
    for fx in (x + w * 0.12, x + w * 0.80):
        src(c, 0x3C3C3C); c.rectangle(fx, y + h - band * 0.55, w * 0.08, band * 0.55); c.fill()
    # soft top-left light
    g = cairo.RadialGradient(x + w * 0.25, y + h * 0.15, 0, x + w * 0.25, y + h * 0.15, w * 0.9)
    g.add_color_stop_rgba(0, 1, 1, 1, 0.10); g.add_color_stop_rgba(1, 1, 1, 1, 0.0); c.set_source(g); c.paint()
    c.restore()
    # outline
    rr(c, x, y, w, h, 22); c.set_line_width(18); src(c, OUTLINE); c.stroke()
    for (rx, ry) in [(x + 22, y + 22), (x + w - 22, y + 22), (x + 22, y + h - band - 16), (x + w - 22, y + h - band - 16)]:
        rivet(c, rx, ry)
    return band

def gauge(c, cx, cy, r, needle):
    c.arc(cx, cy, r, 0, 2 * math.pi); src(c, BRASS_D); c.fill()
    c.arc(cx, cy, r * 0.84, 0, 2 * math.pi); src(c, BRASS_L); c.fill()
    c.arc(cx, cy, r * 0.70, 0, 2 * math.pi); src(c, 0xD8CFB4); c.fill()
    for i in range(7):
        a = math.pi * (0.8 + 1.4 * i / 6)
        c.set_line_width(2.5); src(c, 0x3A3328)
        c.move_to(cx + math.cos(a) * r * 0.52, cy + math.sin(a) * r * 0.52); c.line_to(cx + math.cos(a) * r * 0.64, cy + math.sin(a) * r * 0.64); c.stroke()
    a = math.pi * (0.8 + 1.4 * needle)
    c.set_line_width(4); src(c, 0x1A1A1A); c.move_to(cx, cy); c.line_to(cx + math.cos(a) * r * 0.58, cy + math.sin(a) * r * 0.58); c.stroke()
    c.arc(cx, cy, r * 0.12, 0, 2 * math.pi); src(c, 0x1A1A1A); c.fill()
    c.arc(cx, cy, r, 0, 2 * math.pi); c.set_line_width(4); src(c, OUTLINE, 0.9); c.stroke()

def screen(c, x, y, w, h, rows, seed):
    rr(c, x, y, w, h, 6); src(c, SCREEN); c.fill_preserve(); c.set_line_width(5); src(c, 0x2E3331); c.stroke()
    rng = np.random.default_rng(seed)
    lh = h / (rows + 1)
    for i in range(rows):
        yy = y + lh * (i + 0.7); xx = x + w * 0.08
        while xx < x + w * 0.88:
            seg = w * rng.uniform(0.06, 0.20)
            seg = min(seg, x + w * 0.9 - xx)
            src(c, GLYPH if rng.random() > 0.25 else GLYPH_D, 0.95)
            c.rectangle(xx, yy, seg, max(3, lh * 0.32)); c.fill()
            xx += seg + w * rng.uniform(0.03, 0.06)

def details(c):
    """Everything that turns with the building. Drawn facing south in a square around the centre."""
    S = B * 0.84
    x0 = C / 2 - S / 2; y0 = C / 2 - S / 2 - B * 0.06
    # back: brass bus bar along the rear edge feeding a junction box (no external cable: wiring is up to the player)
    py = y0 + S * 0.06
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    for (lw, col) in [(26, OUTLINE), (18, BRASS_D), (10, BRASS)]:
        c.set_line_width(lw); src(c, col); c.move_to(x0 + S * 0.10, py); c.line_to(x0 + S * 0.92, py); c.stroke()
    c.set_line_cap(cairo.LINE_CAP_BUTT)
    bevel_box(c, x0 + S * 0.40, py - S * 0.07, S * 0.20, S * 0.14, 6, 0x7A7A7A, 0x5E5E5E)
    for i in range(3):
        c.arc(x0 + S * 0.445 + i * S * 0.055, py, 5, 0, 2 * math.pi); src(c, [BRASS_L, GLYPH, BRASS_L][i]); c.fill()

    # middle: three breaker cabinets with analogue meters
    cw, ch = S * 0.27, S * 0.30
    cy = y0 + S * 0.18
    for i in range(3):
        cx = x0 + S * 0.05 + i * (cw + S * 0.045)
        bevel_box(c, cx, cy, cw, ch, 8, 0x9C9C9C, 0x7C7C7C)
        gauge(c, cx + cw / 2, cy + ch * 0.42, cw * 0.30, [0.35, 0.62, 0.82][i])
        # breaker lever row
        for k in range(3):
            lx = cx + cw * (0.22 + k * 0.28); ly = cy + ch * 0.80
            src(c, 0x2E2E2E); c.rectangle(lx - 6, ly - 8, 12, 16); c.fill()
            src(c, 0xC9C9C9 if (i + k) % 3 else BRASS_L); c.rectangle(lx - 4, ly - 8 + (0 if (i + k) % 2 else 7), 8, 7); c.fill()

    # front: angled control desk, like vanilla consoles
    dy = y0 + S * 0.56; dh = S * 0.36
    c.move_to(x0 + S * 0.02, dy + dh); c.line_to(x0 + S * 0.10, dy); c.line_to(x0 + S * 0.90, dy); c.line_to(x0 + S * 0.98, dy + dh); c.close_path()
    vgrad(c, dy, dy + dh, 0xB4B4B4, 0x929292); c.fill_preserve(); c.set_line_width(8); src(c, OUTLINE); c.stroke()
    # recessed inner panel: the raised rim reads as the desk's bevel, as on vanilla consoles
    i = S * 0.035
    c.move_to(x0 + S * 0.02 + i * 1.6, dy + dh - i); c.line_to(x0 + S * 0.10 + i, dy + i); c.line_to(x0 + S * 0.90 - i, dy + i); c.line_to(x0 + S * 0.98 - i * 1.6, dy + dh - i); c.close_path()
    vgrad(c, dy, dy + dh, 0x7C7C7C, 0x6A6A6A); c.fill_preserve(); c.set_line_width(4); src(c, 0x3A3A3A, 0.9); c.stroke()
    src(c, 0xFFFFFF, 0.25); c.set_line_width(3); c.move_to(x0 + S * 0.10 + 2, dy + 5); c.line_to(x0 + S * 0.90 - 2, dy + 5); c.stroke()
    # recessed main screen and two side screens (angled panels)
    screen(c, x0 + S * 0.27, dy + S * 0.05, S * 0.46, S * 0.17, 3, 3)
    c.move_to(x0 + S * 0.10, dy + S * 0.06); c.line_to(x0 + S * 0.24, dy + S * 0.05); c.line_to(x0 + S * 0.24, dy + S * 0.22); c.line_to(x0 + S * 0.06, dy + S * 0.24); c.close_path()
    src(c, SCREEN); c.fill_preserve(); c.set_line_width(5); src(c, 0x2E3331); c.stroke()
    c.move_to(x0 + S * 0.90, dy + S * 0.06); c.line_to(x0 + S * 0.76, dy + S * 0.05); c.line_to(x0 + S * 0.76, dy + S * 0.22); c.line_to(x0 + S * 0.94, dy + S * 0.24); c.close_path()
    src(c, SCREEN); c.fill_preserve(); c.stroke()
    for (sx, k) in [(0.12, 0), (0.79, 1)]:
        for j in range(3):
            src(c, GLYPH if (j + k) % 2 == 0 else GLYPH_D)
            c.rectangle(x0 + S * (sx + 0.015), dy + S * (0.09 + j * 0.045), S * 0.08, 5); c.fill()
    # small amber load bars on the main screen
    for j, v in enumerate([0.5, 0.8, 0.35, 0.65, 0.9, 0.45]):
        bx = x0 + S * (0.53 + j * 0.032); bh = S * 0.10 * v
        src(c, GLYPH if v < 0.85 else 0xD27A3A); c.rectangle(bx, dy + S * 0.20 - bh, S * 0.02, bh); c.fill()
    # switch row and indicator lamps along the desk lip
    ly = dy + S * 0.29
    for j in range(8):
        lx = x0 + S * (0.18 + j * 0.065)
        src(c, 0x2A2A2A); c.rectangle(lx - 7, ly - 9, 14, 18); c.fill()
        src(c, 0xD0D0D0); c.rectangle(lx - 5, ly - 9 + (0 if j % 3 else 9), 10, 9); c.fill()
    for (lx, col) in [(0.10, LAMP_G), (0.90, LAMP_A)]:
        c.arc(x0 + S * lx, ly, 9, 0, 2 * math.pi); src(c, OUTLINE); c.fill()
        c.arc(x0 + S * lx, ly, 6.5, 0, 2 * math.pi); src(c, col); c.fill()
        c.arc(x0 + S * lx - 2, ly - 2, 2.5, 0, 2 * math.pi); src(c, 0xFFFFFF, 0.6); c.fill()

def render(angle_deg):
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, C * RES, C * RES)
    c = cairo.Context(surf); c.set_antialias(cairo.ANTIALIAS_BEST); c.scale(RES, RES)
    housing(c)
    c.save(); c.translate(C / 2, C / 2 - B * 0.05); c.rotate(math.radians(angle_deg)); c.translate(-C / 2, -(C / 2 - B * 0.05))
    details(c)
    c.restore()
    # re-stroke the housing outline so rotated details never sit on top of it
    rr(c, M, M, B, B, 22); c.set_line_width(18); src(c, OUTLINE); c.stroke()
    buf = np.frombuffer(surf.get_data(), np.uint8).reshape(C * RES, C * RES, 4)
    img = Image.fromarray(buf[..., [2, 1, 0, 3]].copy(), 'RGBA')
    # un-premultiply
    a = np.array(img).astype(np.float32); al = a[..., 3:4] / 255.0
    a[..., :3] = np.where(al > 0, a[..., :3] / np.maximum(al, 1e-6), 0)
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA').resize((CANVAS * RES, CANVAS * RES), Image.LANCZOS)
    # faint surface grain, as in vanilla's painted metal
    arr = np.array(img).astype(np.int16); rng = np.random.default_rng(int(angle_deg) + 370)
    noise = rng.normal(0, 1.6, arr.shape[:2]).astype(np.int16)
    for ch in range(3): arr[..., ch] = np.clip(arr[..., ch] + noise, 0, 255)
    return Image.fromarray(arr.astype(np.uint8), 'RGBA')

if __name__ == '__main__':
    base = OUT + '/Textures/Things/Building/EnergeticsApplied/PowerManagementConsole'
    # Facing direction -> rotation of the detail layer (front desk turns toward the facing side).
    for name, ang in [('south', 0), ('east', -90), ('north', 180), ('west', 90)]:
        render(ang).save(base + '_' + name + '.png')
    print('ok')

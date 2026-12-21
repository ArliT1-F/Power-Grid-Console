"""Control-room furniture sprites in the same vanilla-matched style as the console (64 px/cell,
top-down, fixed front-depth band, steel greys, brass accents, amber-glyph screens, black outline)."""
import math, pathlib
import cairocffi as cairo
import numpy as np
from PIL import Image
import draw_console as dc
from draw_console import RES
from draw_console import rr, src, vgrad, bevel_box, gauge, screen, rivet, OUTLINE, STEEL_L, STEEL_DD, BRASS, BRASS_D, BRASS_L, SCREEN, GLYPH, GLYPH_D, LAMP_G, LAMP_A

ROOT = pathlib.Path(__file__).resolve().parents[2]
TEX = ROOT / 'Textures/Things/Building/EnergeticsApplied'
SS = 4
CELL = 64
PAD = 4  # px margin around the body so the outline is not clipped

def finish(surf, w, h, seed):
    W, H = surf.get_width(), surf.get_height()
    buf = np.frombuffer(surf.get_data(), np.uint8).reshape(H, W, 4)[..., [2, 1, 0, 3]].astype(np.float32)
    al = buf[..., 3:4] / 255.0
    buf[..., :3] = np.where(al > 0, buf[..., :3] / np.maximum(al, 1e-6), 0)
    img = Image.fromarray(np.clip(buf, 0, 255).astype(np.uint8), 'RGBA').resize((w, h), Image.LANCZOS)
    arr = np.array(img).astype(np.int16)
    noise = np.random.default_rng(seed).normal(0, 1.6, arr.shape[:2]).astype(np.int16)
    for ch in range(3): arr[..., ch] = np.clip(arr[..., ch] + noise, 0, 255)
    return Image.fromarray(arr.astype(np.uint8), 'RGBA')

def piece(cells_w, cells_h, rot, body_fn, detail_fn, seed, radius=16, band_frac=0.10):
    """cells_w/h: footprint facing south. rot: 0 S, 90 W, 180 N, -90 E (detail rotation).
    The housing (with its bottom depth band) is drawn in screen space; details rotate with facing."""
    sw, sh = (cells_h, cells_w) if rot in (90, -90) else (cells_w, cells_h)
    W, H = sw * CELL + 2 * PAD, sh * CELL + 2 * PAD
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W * SS * RES, H * SS * RES)
    c = cairo.Context(surf); c.set_antialias(cairo.ANTIALIAS_BEST); c.scale(SS * RES, SS * RES)
    bx, by, bw, bh = PAD, PAD, sw * CELL, sh * CELL
    band = body_fn(c, bx, by, bw, bh, radius, band_frac) if body_fn else 0
    lw, lh = cells_w * CELL, cells_h * CELL
    c.save()
    c.translate(bx + bw / 2, by + (bh - band) / 2); c.rotate(math.radians(rot)); c.translate(-lw / 2, -(lh - (band if rot == 0 else 0)) / 2)
    detail_fn(c, lw, lh - (band if rot in (0, 180) else 0) if rot in (0, 180) else lh)
    c.restore()
    if body_fn:
        rr(c, bx, by, bw, bh, radius); c.set_line_width(4.5); src(c, OUTLINE); c.stroke()
    return finish(surf, W * RES, H * RES, seed)

def steel_body(c, x, y, w, h, r, band_frac, top=0x959595, bot=0x7E7E7E):
    band = max(6, h * band_frac) if h < w else max(6, w * band_frac * 0.9)
    band = min(band, 10)
    rr(c, x, y, w, h, r); vgrad(c, y, y + h, top, bot); c.fill()
    c.save(); rr(c, x, y, w, h, r); c.clip()
    vgrad(c, y + h - band, y + h, 0x6A6A6A, 0x555555); c.rectangle(x, y + h - band, w, band); c.fill()
    src(c, STEEL_L, 0.55); c.set_line_width(0.8); c.move_to(x, y + h - band); c.line_to(x + w, y + h - band); c.stroke()
    g = cairo.RadialGradient(x + w * 0.25, y + h * 0.15, 0, x + w * 0.25, y + h * 0.15, max(w, h) * 0.9)
    g.add_color_stop_rgba(0, 1, 1, 1, 0.10); g.add_color_stop_rgba(1, 1, 1, 1, 0); c.set_source(g); c.paint()
    c.restore()
    return band

def leds(c, x, y, n, step, seed, r=1.6):
    rng = np.random.default_rng(seed)
    for i in range(n):
        col = [LAMP_G, LAMP_G, LAMP_A, LAMP_G, 0x5E7FA0][rng.integers(0, 5)]
        c.arc(x + i * step, y, r, 0, 2 * math.pi); src(c, col); c.fill()

# ---------- pieces (detail functions draw facing south in a w x h local frame) ----------

def desk_details(c, w, h):
    # monitors along the back edge, keyboard deck at the front, as on a real operator desk
    mw = (w - 20) / 3
    for i in range(3):
        x = 8 + i * (mw + 2)
        bevel_box(c, x, 4, mw, h * 0.42, 3, 0x6E6E6E, 0x575757, line=1.2)
        screen(c, x + 3, 6.5, mw - 6, h * 0.42 - 6, 2, 10 + i)
    # desk surface strip with keyboards and a brass phone
    for i in range(3):
        kx = 14 + i * (mw + 2) + mw * 0.12
        rr(c, kx, h * 0.58, mw * 0.55, h * 0.16, 1.5); src(c, 0x3A3A3A); c.fill_preserve(); c.set_line_width(0.8); src(c, OUTLINE, 0.9); c.stroke()
        for k in range(6):
            src(c, 0x9A9A9A); c.rectangle(kx + 2 + k * mw * 0.085, h * 0.61, mw * 0.06, h * 0.04); c.fill()
            src(c, 0x9A9A9A); c.rectangle(kx + 2 + k * mw * 0.085, h * 0.67, mw * 0.06, h * 0.04); c.fill()
    rr(c, w - 22, h * 0.56, 12, 8, 2); src(c, BRASS); c.fill_preserve(); c.set_line_width(0.8); src(c, OUTLINE); c.stroke()
    leds(c, 10, h * 0.85, 5, 3.5, 3)

def chair_body(c, x, y, w, h, r, band_frac):
    return 0

def chair_details(c, w, h):
    cx = w / 2
    # castors
    for a in range(5):
        ang = math.radians(90 + a * 72)
        ex, ey = cx + math.cos(ang) * w * 0.27, h * 0.52 + math.sin(ang) * h * 0.25
        c.set_line_width(3.2); src(c, OUTLINE); c.move_to(cx, h * 0.52); c.line_to(ex, ey); c.stroke()
        c.set_line_width(1.8); src(c, 0x5A5A5A); c.move_to(cx, h * 0.52); c.line_to(ex, ey); c.stroke()
        c.arc(ex, ey, 2.2, 0, 2 * math.pi); src(c, 0x2A2A2A); c.fill()
    # seat
    rr(c, w * 0.22, h * 0.30, w * 0.56, h * 0.50, 7); vgrad(c, h * 0.3, h * 0.8, 0x4F5A63, 0x3C454D); c.fill_preserve(); c.set_line_width(1.8); src(c, OUTLINE); c.stroke()
    src(c, 0xFFFFFF, 0.12); c.set_line_width(1); c.move_to(w * 0.30, h * 0.36); c.line_to(w * 0.70, h * 0.36); c.stroke()
    # armrests
    for ax in (w * 0.17, w * 0.77):
        rr(c, ax, h * 0.38, w * 0.06, h * 0.30, 2); src(c, 0x2E2E2E); c.fill_preserve(); c.set_line_width(1); src(c, OUTLINE); c.stroke()
    # backrest (behind the sitter: at the top when facing south)
    rr(c, w * 0.20, h * 0.12, w * 0.60, h * 0.17, 5); vgrad(c, h * 0.12, h * 0.29, 0x5A6670, 0x434D56); c.fill_preserve(); c.set_line_width(1.8); src(c, OUTLINE); c.stroke()

def rack_details(c, w, h):
    # vented doors with LED rows and a brass handle
    bevel_box(c, 6, 5, w - 12, h - 10, 3, 0x5C5C5C, 0x4A4A4A, line=1.2)
    for i in range(6):
        y = 9 + i * (h - 20) / 6
        src(c, 0x2A2A2A); c.rectangle(10, y, w - 20, 5); c.fill()
        leds(c, 13, y + 2.5, 6, 4.2, 20 + i, r=1.2)
        src(c, 0x9A9A9A, 0.5); c.rectangle(w - 22, y + 1.5, 9, 2); c.fill()
    rr(c, w - 12, h * 0.4, 3, 10, 1); src(c, BRASS); c.fill()

def cabinet_details(c, w, h):
    bevel_box(c, 6, 5, w - 12, h - 10, 3, 0x9A9A9A, 0x7C7C7C, line=1.2)
    # breaker rows
    for row in range(3):
        y = 10 + row * 13
        src(c, 0x2E2E2E); c.rectangle(10, y, w - 20, 9); c.fill()
        for k in range(6):
            on = (row * 6 + k) % 5 != 2
            src(c, 0xC9C9C9 if on else BRASS_L); c.rectangle(12 + k * ((w - 24) / 6), y + (1 if on else 4.5), (w - 24) / 6 - 1.5, 3.5); c.fill()
    # warning plate with a lightning mark
    rr(c, w / 2 - 9, h - 18, 18, 9, 1.5); src(c, 0xC9A23F); c.fill_preserve(); c.set_line_width(0.8); src(c, OUTLINE); c.stroke()
    c.move_to(w / 2 + 1.5, h - 17); c.line_to(w / 2 - 2.5, h - 13); c.line_to(w / 2, h - 13); c.line_to(w / 2 - 1.5, h - 10); c.line_to(w / 2 + 2.5, h - 14); c.line_to(w / 2, h - 14); c.close_path(); src(c, 0x1A1A1A); c.fill()

def transformer_details(c, w, h):
    # oil tank with cooling fins, three brass bushings on top
    rr(c, w * 0.16, h * 0.12, w * 0.68, h * 0.70, 8); vgrad(c, h * 0.12, h * 0.82, 0x7E8A7E, 0x5E6A5E); c.fill_preserve(); c.set_line_width(2); src(c, OUTLINE); c.stroke()
    for side in (0, 1):
        for i in range(7):
            x = (w * 0.04 if side == 0 else w * 0.84) ; y = h * 0.18 + i * h * 0.085
            rr(c, x, y, w * 0.12, h * 0.05, 1.5); src(c, 0x5A665A); c.fill_preserve(); c.set_line_width(1); src(c, OUTLINE, 0.9); c.stroke()
    for i in range(3):
        bx = w * (0.32 + i * 0.18); by = h * 0.32
        c.arc(bx, by, w * 0.07, 0, 2 * math.pi); src(c, 0x3E3E3E); c.fill()
        for k, rad in enumerate([0.055, 0.04, 0.025]):
            c.arc(bx, by, w * rad, 0, 2 * math.pi); src(c, [0xD8D2C4, 0xB8B0A0, BRASS_L][k]); c.fill()
        c.arc(bx, by, w * 0.07, 0, 2 * math.pi); c.set_line_width(1.2); src(c, OUTLINE); c.stroke()
    # nameplate and gauge
    rr(c, w * 0.30, h * 0.56, w * 0.40, h * 0.12, 2); src(c, BRASS); c.fill_preserve(); c.set_line_width(1); src(c, OUTLINE); c.stroke()
    for k in range(3):
        src(c, BRASS_D); c.rectangle(w * 0.34, h * 0.585 + k * h * 0.025, w * (0.32 - k * 0.07), h * 0.012); c.fill()
    gauge(c, w * 0.74, h * 0.68, w * 0.07, 0.55)

def board_details(c, w, h):
    # mimic diagram: busbars, breakers and feeders on a dark panel
    rr(c, 5, 5, w - 10, h - 9, 3); src(c, 0x1F2524); c.fill_preserve(); c.set_line_width(1.5); src(c, 0x3A403E); c.stroke()
    c.set_line_width(1.6); src(c, GLYPH)
    c.move_to(12, h * 0.30); c.line_to(w - 12, h * 0.30); c.stroke()
    for i in range(6):
        x = 18 + i * (w - 36) / 5
        src(c, GLYPH if i != 3 else 0xD27A3A); c.set_line_width(1.2)
        c.move_to(x, h * 0.30); c.line_to(x, h * 0.70); c.stroke()
        rr(c, x - 3, h * 0.44, 6, 6, 1); src(c, LAMP_G if i != 3 else 0xB5523F); c.fill()
        c.arc(x, h * 0.76, 2.4, 0, 2 * math.pi); src(c, GLYPH_D); c.fill()
    for (x, col) in [(14, LAMP_A), (w - 14, LAMP_G)]:
        c.arc(x, h * 0.18, 2.2, 0, 2 * math.pi); src(c, col); c.fill()

def build():
    TEX.mkdir(parents=True, exist_ok=True)
    rots = [('south', 0), ('east', -90), ('north', 180), ('west', 90)]
    out = {}
    for name, ang in rots:
        out[f'ControlDesk_{name}'] = piece(3, 1, ang, steel_body, desk_details, 11, radius=9)
        out[f'OperatorChair_{name}'] = piece(1, 1, ang, None, chair_details, 12)
        out[f'GridBoard_{name}'] = piece(2, 1, ang, steel_body, board_details, 13, radius=9)
    out['ServerRack'] = piece(1, 1, 0, lambda *a: steel_body(*a, top=0x6E6E6E, bot=0x5A5A5A), rack_details, 14, radius=8)
    out['BreakerCabinet'] = piece(1, 1, 0, steel_body, cabinet_details, 15, radius=8)
    out['Transformer'] = piece(2, 2, 0, steel_body, transformer_details, 16, radius=14)
    for k, im in out.items():
        im.save(TEX / f'{k}.png')
    return out

if __name__ == '__main__':
    build(); print('ok')

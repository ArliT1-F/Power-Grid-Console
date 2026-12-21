"""Circuit breaker (normal / tripped), status beacon (off + one per room status) and breaker gizmo icons."""
import math, pathlib
import cairocffi as cairo
import numpy as np
from PIL import Image
from draw_console import rr, src, vgrad, bevel_box, OUTLINE, STEEL_L, STEEL_DD, BRASS, BRASS_D, BRASS_L, LAMP_G, LAMP_A
from draw_furniture import piece, steel_body, finish, SS
from draw_console import RES

ROOT = pathlib.Path(__file__).resolve().parents[2]
TEX = ROOT / 'Textures/Things/Building/EnergeticsApplied'
UI = ROOT / 'Textures/UI/EnergeticsApplied'
RED, AMBER, GREEN, PALE = 0xD2513F, 0xE0A23A, 0x6EBF6E, 0xD8D6C8

def breaker_details(tripped):
    def d(c, w, h):
        # panel door with a large rotary-handle breaker and an indicator lamp
        bevel_box(c, 7, 6, w - 14, h - 12, 3, 0x9C9C9C, 0x7C7C7C, line=1.2)
        # handle slot
        rr(c, w / 2 - 5, 12, 10, h - 30, 3); src(c, 0x2A2A2A); c.fill()
        ly = h - 26 if tripped else 14
        rr(c, w / 2 - 9, ly, 18, 10, 3); src(c, BRASS if not tripped else 0xB5523F); c.fill_preserve(); c.set_line_width(1.2); src(c, OUTLINE); c.stroke()
        src(c, 0xFFFFFF, 0.25); c.rectangle(w / 2 - 7, ly + 1.5, 14, 2); c.fill()
        # lamp
        c.arc(w - 15, h - 15, 3.4, 0, 2 * math.pi); src(c, OUTLINE); c.fill()
        c.arc(w - 15, h - 15, 2.4, 0, 2 * math.pi); src(c, RED if tripped else GREEN); c.fill()
        # label plate
        rr(c, 11, h - 18, 14, 6, 1); src(c, 0xC9A23F); c.fill()
    return d

def beacon_img(lens, glow, rot='north', size=64):
    """Wall-mounted beacon in vanilla's wall-lamp layout: a 64 px sprite drawn over the wall cell,
    with the fixture on the room-facing edge (north: bottom, east: left, south: top, west: right).
    Drawn for 'north' and rotated, so the lens always projects into the room."""
    S = size
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S * SS * RES, S * SS * RES)
    c = cairo.Context(surf); c.set_antialias(cairo.ANTIALIAS_BEST); c.scale(SS * RES, SS * RES)
    angle = {'north': 0, 'east': 90, 'south': 180, 'west': -90}[rot]
    c.translate(S / 2, S / 2); c.rotate(math.radians(angle)); c.translate(-S / 2, -S / 2)
    r, gg, b = ((lens >> 16) & 255) / 255, ((lens >> 8) & 255) / 255, (lens & 255) / 255
    cx, base = S / 2, S - 12         # bottom edge of the backplate = face of the wall
    if glow:
        g = cairo.RadialGradient(cx, base, 2, cx, base, S * 0.45)
        g.add_color_stop_rgba(0, r, gg, b, 0.55); g.add_color_stop_rgba(1, r, gg, b, 0.0)
        c.set_source(g); c.new_path(); c.arc(cx, base, S * 0.45, 0, math.pi); c.close_path(); c.fill()
    # steel backplate fixed to the wall
    rr(c, cx - 15, base - 10, 30, 10, 3); vgrad(c, base - 10, base, 0x9A9A9A, 0x6E6E6E); c.fill_preserve(); c.set_line_width(2); src(c, OUTLINE); c.stroke()
    for bx in (-11, 11):
        c.arc(cx + bx, base - 5, 1.3, 0, 2 * math.pi); src(c, STEEL_DD); c.fill()
    # half-dome lens projecting out from the wall into the room, with a guard bar
    gr = cairo.RadialGradient(cx - 2, base + 3, 1, cx, base, 10)
    gr.add_color_stop_rgba(0, min(1, r + 0.35), min(1, gg + 0.35), min(1, b + 0.35), 1); gr.add_color_stop_rgba(1, r * 0.72, gg * 0.72, b * 0.72, 1)
    c.new_path(); c.arc(cx, base, 8, 0, math.pi); c.close_path()
    c.set_source(gr); c.fill_preserve(); c.set_line_width(1.8); src(c, OUTLINE); c.stroke()
    c.set_line_width(1.2); src(c, 0x2A2A2A, 0.9); c.move_to(cx, base); c.line_to(cx, base + 7.5); c.stroke()
    c.arc(cx - 3, base + 3.5, 1.6, 0, 2 * math.pi); src(c, 0xFFFFFF, 0.7 if glow else 0.3); c.fill()
    return finish(surf, S * RES, S * RES, 31)

def beacon_menu_icon(lens):
    """Bigger, front-on view for the architect menu and minified item."""
    S = 64
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S * SS * RES, S * SS * RES)
    c = cairo.Context(surf); c.set_antialias(cairo.ANTIALIAS_BEST); c.scale(SS * RES, SS * RES)
    rr(c, 14, 10, 36, 44, 6); vgrad(c, 10, 54, 0x9A9A9A, 0x6E6E6E); c.fill_preserve(); c.set_line_width(2.5); src(c, OUTLINE); c.stroke()
    r, gg, b = ((lens >> 16) & 255) / 255, ((lens >> 8) & 255) / 255, (lens & 255) / 255
    gr = cairo.RadialGradient(29, 27, 1, 32, 31, 13)
    gr.add_color_stop_rgba(0, min(1, r + 0.35), min(1, gg + 0.35), min(1, b + 0.35), 1); gr.add_color_stop_rgba(1, r * 0.72, gg * 0.72, b * 0.72, 1)
    c.arc(32, 31, 12, 0, 2 * math.pi); c.set_source(gr); c.fill_preserve(); c.set_line_width(2); src(c, OUTLINE); c.stroke()
    c.set_line_width(1.5); src(c, 0x2A2A2A, 0.9)
    for a in range(4):
        ang = math.radians(45 + a * 90)
        c.move_to(32 + math.cos(ang) * 4, 31 + math.sin(ang) * 4); c.line_to(32 + math.cos(ang) * 12, 31 + math.sin(ang) * 12); c.stroke()
    for (bx, by) in [(18, 14), (46, 14), (18, 50), (46, 50)]:
        c.arc(bx, by, 1.5, 0, 2 * math.pi); src(c, STEEL_DD); c.fill()
    return finish(surf, S * RES, S * RES, 32)

def icon(draw):
    S = 128
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S * SS, S * SS)
    c = cairo.Context(surf); c.set_antialias(cairo.ANTIALIAS_BEST); c.scale(SS, SS)
    draw(c, S)
    buf = np.frombuffer(surf.get_data(), np.uint8).reshape(S * SS, S * SS, 4)[..., [2, 1, 0, 3]].astype(np.float32)
    al = buf[..., 3:4] / 255.0
    buf[..., :3] = np.where(al > 0, buf[..., :3] / np.maximum(al, 1e-6), 0)
    return Image.fromarray(np.clip(buf, 0, 255).astype(np.uint8), 'RGBA').resize((S, S), Image.LANCZOS)

def panel(c, S, tripped):
    bevel_box(c, S * 0.22, S * 0.10, S * 0.56, S * 0.80, 8, 0x9C9C9C, 0x767676, line=4)
    rr(c, S * 0.44, S * 0.18, S * 0.12, S * 0.62, 4); src(c, 0x2A2A2A); c.fill()
    ly = S * 0.62 if tripped else S * 0.20
    rr(c, S * 0.36, ly, S * 0.28, S * 0.16, 5); src(c, 0xB5523F if tripped else BRASS); c.fill_preserve(); c.set_line_width(3.5); src(c, OUTLINE); c.stroke()

def arrow(c, x, y, size, down, col):
    d = 1 if down else -1
    c.move_to(x - size * 0.5, y); c.line_to(x + size * 0.5, y); c.line_to(x, y + d * size * 0.6); c.close_path()
    src(c, col); c.fill_preserve(); c.set_line_width(3); src(c, OUTLINE); c.stroke()

def bolt(c, cx, cy, s, col):
    c.move_to(cx + 0.10 * s, cy - 0.5 * s); c.line_to(cx - 0.28 * s, cy + 0.06 * s); c.line_to(cx - 0.02 * s, cy + 0.06 * s)
    c.line_to(cx - 0.12 * s, cy + 0.5 * s); c.line_to(cx + 0.30 * s, cy - 0.08 * s); c.line_to(cx + 0.04 * s, cy - 0.08 * s); c.close_path()
    src(c, col); c.fill_preserve(); c.set_line_width(3.5); src(c, OUTLINE); c.stroke()

def icon_cut(c, S):
    panel(c, S, True); arrow(c, S * 0.82, S * 0.40, S * 0.26, True, RED)

def icon_restore(c, S):
    panel(c, S, False); arrow(c, S * 0.82, S * 0.62, S * 0.26, False, GREEN)

def icon_biggest(c, S):
    for i, hgt in enumerate([0.30, 0.55, 0.80]):
        x = S * (0.14 + i * 0.22); y = S * (0.90 - hgt)
        rr(c, x, y, S * 0.17, S * hgt, 4); src(c, [0x8A8A8A, 0x8A8A8A, AMBER][i]); c.fill_preserve(); c.set_line_width(3.5); src(c, OUTLINE); c.stroke()
    arrow(c, S * 0.84, S * 0.18, S * 0.24, True, RED)

def icon_list(c, S):
    bevel_box(c, S * 0.14, S * 0.12, S * 0.72, S * 0.76, 8, 0x3A3F3E, 0x2C302F, line=4)
    for i in range(4):
        y = S * (0.24 + i * 0.16)
        c.arc(S * 0.27, y + S * 0.03, S * 0.035, 0, 2 * math.pi); src(c, [GREEN, GREEN, RED, AMBER][i]); c.fill()
        rr(c, S * 0.36, y, S * (0.42 - i * 0.07), S * 0.06, 2); src(c, 0xC9A23F); c.fill()

def build():
    TEX.mkdir(parents=True, exist_ok=True); UI.mkdir(parents=True, exist_ok=True)
    piece(1, 1, 0, steel_body, breaker_details(False), 21, radius=8).save(TEX / 'CircuitBreaker.png')
    piece(1, 1, 0, steel_body, breaker_details(True), 22, radius=8).save(TEX / 'CircuitBreaker_Tripped.png')
    states = {'': (PALE, True), '_Off': (0x6A6A66, False), '_Unknown': (PALE, True),
              '_Normal': (GREEN, True), '_Warning': (AMBER, True), '_Critical': (RED, True)}
    for suffix, (lens, glow) in states.items():
        for rot in ('north', 'east', 'south', 'west'):
            beacon_img(lens, glow, rot).save(TEX / f'StatusBeacon{suffix}_{rot}.png')
    for old in TEX.glob('StatusBeacon*.png'):
        if not any(old.name.endswith(f'_{r}.png') for r in ('north', 'east', 'south', 'west')): old.unlink()
    beacon_menu_icon(GREEN).save(TEX / 'StatusBeacon_MenuIcon.png')
    icon(icon_cut).save(UI / 'BreakerCut.png')
    icon(icon_restore).save(UI / 'BreakerRestore.png')
    icon(icon_biggest).save(UI / 'BreakerBiggest.png')
    icon(icon_list).save(UI / 'BreakerList.png')

if __name__ == '__main__':
    build(); print('ok')

"""
What's printed on the film, flat: print.png, and paint.png, which is white where there's ink on top of the foil.
The pointers on it are from the packs in packs/, so the result is under the GPL-3.0 like most of them.
"""
import math
import os
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

from pointers import pointer

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
WORK = os.path.join(ROOT, "obj", "packet")
WIDTH, HEIGHT = 2000, 2800

SUNSET = [0xFFE866, 0xFFDD4F, 0xFFD03F, 0xFFC136, 0xFFB031, 0xFF9D30, 0xFF8936, 0xFF7540,
          0xFF624D, 0xFA525E, 0xF04670, 0xE23E82, 0xD03A92, 0xB93BA0, 0x9F3FAB, 0x8644B2]
RINGS = SUNSET + SUNSET[-2:0:-1]
SHADOW, WORD_SHADOW, CAPTION = 0x060832, 0x0B0D45, 0x5C1654

#          pack                   x     y     size  turned  drawn        edge
STICKERS = [("fuchsia",             1480, 1130, 380, 14, "clean", 1.0),
            ("neon-lime",           505, 1190, 405, -22, "neon", 0.7),
            ("banana-blue",         1012, 1030, 415, -14, "clean", 0.9),
            ("bibata-modern-ice",   412, 1560, 390, -30, "tinted", 0.8),
            ("retrosmart-win",      1600, 1500, 400, 12, "pixels", 1.0),
            ("bibata-modern-ice",   1480, 1860, 390, 8, "striped", 0.8),
            ("kenney-adventure",    555, 1868, 430, -8, "clean", 0.9),
            ("bibata-modern-amber", 1310, 1400, 475, 20, "clean", 0.7),
            ("neon-magenta",        665, 1475, 510, -10, "neon", 0.7),
            ("banana",              1085, 1865, 460, 8, "clean", 0.9),
            ("macos",               988, 1488, 740, -4, "clean", 0.62)]


def rgb(ink):
    return np.array([ink >> 16 & 255, ink >> 8 & 255, ink & 255], np.float32)


def rings(cx, cy, wide):
    y, x = np.mgrid[0:HEIGHT, 0:WIDTH].astype(np.float32)
    away = np.hypot(x + .5 - cx, y + .5 - cy) / wide
    ring = np.floor(away).astype(int)
    share = np.clip((away - ring) * wide, 0, 1)[..., None]
    inks = np.stack([rgb(ink) for ink in RINGS])
    return inks[(ring - 1) % len(inks)] * (1 - share) + inks[ring % len(inks)] * share


# ---- Enlarging ---------------------------------------------------------------------------------
# Pointers are small, and on the packet they are large. All of these return premultiplied colors with alpha, 0 to 1.

def premultiplied(picture):
    a = np.asarray(picture, np.float32) / 255
    a[..., :3] *= a[..., 3:]
    return a


def with_room(a):
    return np.pad(a, ((3, 3), (3, 3), (0, 0)))


def zoom(layer, times, order=3):
    return ndimage.zoom(layer, times, order=order, mode="grid-constant", grid_mode=True)


def clean(picture, times, most=9):
    """As flat areas of color with smooth edges: every pixel at an edge says how much of it each side covers."""
    a = with_room(premultiplied(picture))
    h, w = a.shape[:2]

    # The colors are the ones of the pixels that look like all their neighbors.
    calm = np.zeros((h, w), bool)
    calm[1:-1, 1:-1] = np.max([np.abs(a[1:-1, 1:-1] - a[1 + dy:h - 1 + dy, 1 + dx:w - 1 + dx]).max(-1)
                               for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0))], 0) < .05
    calm &= (a[..., 3] > .97) | (a[..., 3] < .02)
    inks, left = [np.zeros(4, np.float32)], a[calm]
    while len(inks) < most and len(left):
        left = left[np.min([np.abs(left - ink).max(-1) for ink in inks], 0) > .10]
        if len(left) < 5:
            break
        some = left[::max(1, len(left) // 300)]
        alike = (np.abs(left[:, None] - some[None]).max(-1) < .06).sum(0)
        inks.append(left[np.abs(left - some[alike.argmax()]).max(-1) < .06].mean(0))
    inks = np.stack(inks)

    # Every pixel is a mix of two of them.
    best = np.full((h, w), 9e9, np.float32)
    share = np.zeros((h, w, len(inks)), np.float32)
    for i in range(len(inks)):
        for j in range(i + 1, len(inks)):
            way = inks[i] - inks[j]
            t = np.clip(((a - inks[j]) @ way) / (way @ way), 0, 1)
            mix = t[..., None] * inks[i] + (1 - t[..., None]) * inks[j]
            off = ((a - mix) ** 2).sum(-1) + 1e-4 * np.minimum(t, 1 - t)
            better = off < best
            best[better] = off[better]
            share[better] = 0
            share[better, i] = t[better]
            share[better, j] = 1 - t[better]
    large = np.stack([ndimage.gaussian_filter(zoom(share[..., n], 2 * times), .42 * times) for n in range(len(inks))])
    return inks[large.argmax(0)].reshape(h * times, 2, w * times, 2, 4).mean((1, 3))


def pixels(picture, size, block=4):
    """For pixel art: every pixel stays a square."""
    full = Image.new("RGBA", (-(-picture.width // block) * block, -(-picture.height // block) * block))
    full.paste(picture, (0, 0))
    a = np.asarray(full)[block // 2::block, block // 2::block].astype(np.float32) / 255
    a[..., 3] = a[..., 3] > .75
    a[..., :3] *= a[..., 3:]
    side = max(1, round(size / max(picture.size) * block))
    return np.kron(a, np.ones((side, side, 1), np.float32))


def neon(picture, times):
    """The glow as it is, and the dark middle and its line drawn again with smooth edges."""
    a = with_room(premultiplied(picture))
    a = np.clip(np.stack([zoom(a[..., c], times) for c in range(4)], -1), 0, 1)
    a = a * np.clip(a[..., 3:], 1e-3, 1) ** -.38
    small = with_room(np.asarray(picture, np.float32) / 255)
    bright, alpha = small[..., :3].max(-1), small[..., 3]
    dark = ((bright < .3) & (alpha > .9)).astype(np.float32)
    middle = ndimage.gaussian_filter(zoom(ndimage.gaussian_filter(dark, .8), times), .9 * times)
    line = np.append(small[..., :3][(alpha > .97) & (bright > .85)].mean(0), 1)
    ink = np.append(small[dark > 0][:, :3].mean(0), 1)
    for color, at, sharp in ((line, .10, 14), (ink, .5, 9)):
        cover = np.clip((middle - at) * sharp + .5, 0, 1)[..., None]
        a = a * (1 - cover) + color * cover
    return a


def tinted(a, ink=0x00E6B0):
    """The dark pointer with a white line, in a color of its own."""
    white = a[..., :1].copy()
    return np.dstack([a[..., 3:] * ((1 - white) + white * rgb(ink) / 255), a[..., 3]])


def striped(a, size):
    """The same with the stripes of a bee."""
    y, x = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    along = ((x * .82 + y * .57) / size * 5.1 + .30) % 1
    yellow = np.clip((np.abs(along - .5) - .25) * size / 5.1 + .5, 0, 1)[..., None]
    fill = np.array([1, .80, .02]) * yellow + np.array([.03, .03, .05]) * (1 - yellow)
    white = a[..., :1] * a[..., 3:]
    return np.dstack([a[..., :3] * (1 - white) + fill * white, a[..., 3]])


# ---- Stickers ----------------------------------------------------------------------------------

def sticker(pack, size, turned, drawn, edge):
    """The pointer cut out of white paper, about as high as size says."""
    picture = pointer(pack)
    if drawn == "pixels":
        a = pixels(picture, size)
    else:
        want = size / max(picture.size)
        times = max(2, math.ceil(want))
        a = neon(picture, times) if drawn == "neon" else clean(picture, times)
        a = np.stack([zoom(a[..., c], want / times, order=1) for c in range(4)], -1)
        if drawn == "tinted":
            a = tinted(a)
        if drawn == "striped":
            a = striped(a, size)
    a = np.clip(a, 0, 1)

    # The paper goes on for a bit all round, and its corners are soft.
    unit = size / 79
    paper, soft = 7 * unit * edge, 8 * unit
    room = int(paper + soft + 6)
    a = np.pad(a, ((room, room), (room, room), (0, 0)))
    away = ndimage.distance_transform_edt(~(a[..., 3] > .5))
    inside = ndimage.distance_transform_edt(~(away > paper + soft)) - soft
    there = np.clip(inside + .5, 0, 1)
    rim = np.clip(1.2 * unit - inside, 0, 1.2 * unit) / (1.2 * unit)
    white = np.stack([1 - .10 * rim, 1 - .12 * rim, 1 - .06 * rim], -1) * there[..., None]
    a = a * there[..., None]
    a = np.dstack([a[..., :3] + white * (1 - a[..., 3:]), there])
    return np.clip(np.stack([ndimage.rotate(a[..., c], -turned, order=1, reshape=True) for c in range(4)], -1), 0, 1)


def stick(page, paint, a, x, y, unit):
    """Puts a sticker on the page with its middle at x, y, and its shadow under it."""
    room = int(26 * unit)
    a = np.pad(a, ((room, room), (room, room), (0, 0)))
    shadow = np.roll(ndimage.gaussian_filter(a[..., 3], 5.5 * unit), int(5 * unit), 0) * .55
    left, top = int(x - (a.shape[1] - 2 * room) / 2 - room), int(y - (a.shape[0] - 2 * room) / 2 - room)
    here = (slice(max(0, top), min(HEIGHT, top + a.shape[0])), slice(max(0, left), min(WIDTH, left + a.shape[1])))
    part = (slice(here[0].start - top, here[0].stop - top), slice(here[1].start - left, here[1].stop - left))
    a, shadow = a[part], shadow[part][..., None]
    page[here] = page[here] * (1 - shadow) + rgb(SHADOW) * shadow
    page[here] = page[here] * (1 - a[..., 3:]) + a[..., :3] * 255
    paint[here] = np.maximum(paint[here], a[..., 3])


# ---- Words -------------------------------------------------------------------------------------

def words(text, font, size, tight):
    letters = ImageFont.truetype(os.path.join(ROOT, "fonts", font), size)
    steps = [letters.getlength(letter) - tight * size for letter in text]
    picture = Image.new("L", (int(sum(steps) + size), int(size * 1.6)))
    draw, x = ImageDraw.Draw(picture), size * .3
    for letter, step in zip(text, steps):
        draw.text((x, size * .15), letter, font=letters, fill=255)
        x += step
    return np.asarray(picture.crop(picture.getbbox()), np.float32) / 255


def write(page, paint, mask, y, ink, strength=1.0, glow=0):
    h, w = mask.shape
    x = (WIDTH - w) // 2
    if glow:
        room = int(glow * 3)
        soft = ndimage.gaussian_filter(np.pad(mask, room), glow)
        soft = (np.roll(soft, int(glow * .5), 0) * .55)[..., None]
        area = (slice(y - room, y + h + room), slice(x - room, x + w + room))
        page[area] = page[area] * (1 - soft) + rgb(WORD_SHADOW) * soft
    here, cover = (slice(y, y + h), slice(x, x + w)), mask[..., None] * strength
    page[here] = page[here] * (1 - cover) + rgb(ink) * cover
    paint[here] = np.maximum(paint[here], mask * strength)


def main():
    os.makedirs(WORK, exist_ok=True)
    page, paint = rings(0.035 * WIDTH, 1.01 * HEIGHT, 206.0), np.zeros((HEIGHT, WIDTH), np.float32)
    write(page, paint, words("cursors", "Satoshi-Black.ttf", 432, .025), 400, 0xFFFFFF, glow=16)
    with ProcessPoolExecutor(6) as pool:
        cut = [pool.submit(sticker, pack, *how) for pack, _, _, *how in STICKERS]
        for (_, x, y, size, *_), one in zip(STICKERS, cut):
            stick(page, paint, one.result(), x, y, size / 79)
    write(page, paint, words("60 pointers inside", "Satoshi-Bold.ttf", 88, .005), 2205, CAPTION, strength=.94)
    Image.fromarray(np.clip(page, 0, 255).astype(np.uint8)).save(os.path.join(WORK, "print.png"))
    Image.fromarray((paint * 255).astype(np.uint8)).save(os.path.join(WORK, "paint.png"))
    print("printed")


if __name__ == "__main__":
    main()

"""From the blown-up pouch to the whole packet: finer, and with its welded ends, which have ribs and a zigzag cut."""
import os

import numpy as np
from scipy import ndimage

WORK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "obj", "packet")
WIDTH, HEIGHT, END, STEP = 2.0, 2.8, .19, .004


def finer(grid, times):
    """A grid of points with more of them, smooth in between."""
    rows, columns = grid.shape[:2]
    at = np.meshgrid(np.linspace(0, rows - 1, (rows - 1) * times + 1), np.linspace(0, columns - 1, (columns - 1) * times + 1), indexing="ij")
    return np.dstack([ndimage.map_coordinates(grid[..., i], at, order=3, mode="nearest") for i in range(3)])


def end(line, way, waves):
    """The welded end that goes on from the first row of the pouch (way -1) or its last one (way 1), row by row outwards."""
    u = np.linspace(0, WIDTH, line.shape[0])
    t = np.linspace(0, 1, round(END / STEP) + 1)[1:, None]
    zigzag = .026 * (np.abs(((u / .064) % 1) - .5) * 2)
    y = line[None, :, 1] + way * t * (END - .012 + zigzag[None])
    pressed = np.clip((t * END - .022) / .012, 0, 1) * np.clip((.150 - t * END) / .012, 0, 1)
    ribs = .0052 * np.sin(2 * np.pi * u / .032)[None] * pressed
    a, b, c, d, lift = waves
    wave = t ** 1.5 * (a * np.sin(u * 2.3 + b)[None] + c * np.sin(u * 5.1 + d)[None] + lift)
    return np.dstack([np.broadcast_to(line[None, :, 0], y.shape), y, np.broadcast_to(line[None, :, 2], y.shape) + ribs + wave])


def packet():
    """The front and the back as grids of points, and where on the print each column and each row is."""
    pouch = np.load(os.path.join(WORK, "pouch.npz"))
    sheets = []
    for name, lift in (("front", .0012), ("back", -.0012)):
        sheet = finer(pouch[name].astype(float), round(.02 / STEP))
        top = end(sheet[-1], 1, (.030, .4, .010, 1.0, .02))
        bottom = end(sheet[0], -1, (.026, 2.2, .010, .2, .025))
        top[..., 2] += lift
        bottom[..., 2] += lift
        sheets.append(np.concatenate([bottom[::-1], sheet, top]))
    rows = round(END / STEP)
    v = np.concatenate([np.linspace(0, END, rows + 1)[:-1],
                        np.linspace(END, HEIGHT - END, sheets[0].shape[0] - 2 * rows),
                        np.linspace(HEIGHT - END, HEIGHT, rows + 1)[1:]]) / HEIGHT
    return sheets[0], sheets[1], np.linspace(0, 1, sheets[0].shape[1]), v

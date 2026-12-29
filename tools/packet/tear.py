"""
Tears the top of the packet off from left to right: tear-0000.npz is whole, and in tear-1000.npz the strip has just come
off. Each of them has four sheets, the front and the back of the packet and of the strip.
"""
import os

import numpy as np
from scipy import ndimage

from shape import HEIGHT, WORK, packet

STEPS = [0, 12, 24, 36, 50, 64, 80, 100, 130, 165, *range(200, 1001, 40)]
CUT = 1 - .268 / HEIGHT  # where it tears, as a share of the height


def ease(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def ragged(x, often, seed):
    return np.interp(x * often, np.arange(int(often) + 3), np.random.default_rng(seed).uniform(-1, 1, int(often) + 3))


class Sheet:
    """A grid of points that knows every place in between."""

    def __init__(self, grid, v):
        self.layers = [ndimage.spline_filter(grid[..., i], order=3) for i in range(3)]
        self.v, self.columns = v, grid.shape[1]

    def __call__(self, u, v):
        at = [np.interp(v, self.v, np.arange(len(self.v))), u * (self.columns - 1)]
        return np.dstack([ndimage.map_coordinates(layer, at, order=3, mode="nearest", prefilter=False) for layer in self.layers])


def peeled(points, torn, line):
    """The strip: whatever is left of the place where it tears bends up and over to the right."""
    behind = np.maximum(0, torn - points[..., 0])
    s = np.linspace(0, 2.6, 1301)
    up = np.radians(118) * (1 - np.exp(-(s / .80) ** 2))
    aside = np.radians(30) * (1 - np.exp(-(s / .95) ** 2))
    along = np.stack([-np.cos(up) * np.cos(aside), np.cos(up) * np.sin(aside), np.sin(up)], -1)
    curve = np.concatenate([np.zeros((1, 3)), np.cumsum((along[1:] + along[:-1]) / 2 * (s[1] - s[0]), 0)])
    across = np.stack([np.sin(aside), np.cos(aside), 0 * aside], -1)
    normal = -np.cross(along, across)

    def there(a):
        return np.stack([np.interp(behind, s, a[:, i]) for i in range(3)], -1)

    start = np.stack([np.maximum(points[..., 0], torn), np.full_like(behind, line), np.zeros_like(behind)], -1)
    flatter = 1 - .55 * ease(behind / .5)
    return start + there(curve) + there(across) * (points[..., 1] - line)[..., None] + there(normal) * (points[..., 2] * flatter)[..., None]


def main():
    front, back, u, v = packet()
    front, back, x = Sheet(front, v), Sheet(back, v), u * 2
    cut = CUT + (.011 * ragged(x, 9, 1) + .0045 * ragged(x, 34, 2) + .0022 * ragged(x, 90, 3)) / HEIGHT
    cut_behind = cut + (.030 + .010 * ragged(x, 7, 5) + .005 * ragged(x, 40, 6)) / HEIGHT

    def rows(start, stop, count):  # closer together at the cut
        t = np.linspace(0, 1, count)[:, None]
        return start + (stop - start) * (1 - (1 - t) ** 1.7)

    def wide(rows):
        return np.broadcast_to(rows[:, None], (len(rows), len(u)))

    below, above = v[v < CUT - .10 / HEIGHT], v[v > CUT + .085 / HEIGHT]
    places = {
        "front": np.concatenate([wide(below), rows(below[-1], cut[None], 44)[1:]]),
        "back": np.concatenate([wide(below), rows(below[-1], cut_behind[None], 44)[1:]]),
        "strip": np.concatenate([rows(above[0], cut[None], 40)[::-1][:-1], wide(above)]),
        "backstrip": np.concatenate([rows(above[0], cut_behind[None], 40)[::-1][:-1], wide(above)]),
    }
    columns = {name: np.broadcast_to(u[None], place.shape) for name, place in places.items()}
    points = {name: (back if name.startswith("back") else front)(columns[name], place) for name, place in places.items()}
    line = float(front(np.array([[.5]]), np.array([[CUT]]))[0, 0, 1])

    for step in STEPS:
        torn, sheets = -1.02 + step / 1000 * 2.10, {}
        for name, place in places.items():
            its_cut, p = cut_behind if name.startswith("back") else cut, points[name].copy()
            # Along the cut the film shows its white inside.
            edge = np.clip(1 - np.abs(place - its_cut[None]) * HEIGHT / .0085, 0, 1) * np.clip((torn - p[..., 0]) / .02, 0, 1)
            if name.endswith("strip"):
                p = peeled(p, torn, line)
            else:
                # Behind the tear the front and the back come apart.
                apart = ease((torn - p[..., 0]) / .62) * np.clip(1 - np.abs(p[..., 0] / .93) ** 3.2, 0, 1)
                apart = apart * ease(1 - (its_cut[None] - place) * HEIGHT / .80) ** 1.25
                p[..., 2] += (.115 if name == "front" else -.085) * apart
                p[..., 1] += (-.070 if name == "front" else .012) * apart
            sheets[name] = p.astype(np.float32)
            sheets[name + "_uv"] = np.dstack([columns[name], place]).astype(np.float32)
            sheets[name + "_edge"] = edge.astype(np.float32)
        np.savez(os.path.join(WORK, f"tear-{step:04d}.npz"), **sheets)
    print("torn")


if __name__ == "__main__":
    main()

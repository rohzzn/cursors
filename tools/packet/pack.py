"""
Makes the pictures that go into the app out of the photographs: the colors above and what's see-through below, as one
JPEG, because it takes a tenth of the space of a PNG. Only the part that changes while it's torn is in the steps.
"""
import glob
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
WORK, OUT = os.path.join(ROOT, "obj", "packet"), os.path.join(ROOT, "packet")

# x, y, width and height. Packet.cs has the same numbers.
UPPER, STRIP = (128, 32, 720, 408), (600, 96, 240, 208)


def load(name):
    picture = np.asarray(Image.open(os.path.join(WORK, name + ".png")).convert("RGBA")).astype(np.float32)
    return np.pad(picture, ((0, 0), (0, 2), (0, 0)))


def part(picture, box):
    x, y, wide, tall = box
    return picture[y:y + tall, x:x + wide]


def spread(picture):
    """Carries the colors on beyond the edge, so that nothing dark gets into it."""
    away, (rows, columns) = ndimage.distance_transform_edt(picture[..., 3] <= 200, return_indices=True)
    near = picture[..., :3][rows, columns]
    soft = np.stack([ndimage.gaussian_filter(near[..., c], 12) for c in range(3)], -1)
    share = np.clip((away - 6) / 10, 0, 1)[..., None]
    return near * (1 - share) + soft * share


def save(name, picture):
    both = np.vstack([spread(picture), np.repeat(picture[..., 3:], 3, -1)])
    file = os.path.join(OUT, name + ".jpg")
    Image.fromarray(np.clip(both + .5, 0, 255).astype(np.uint8)).save(file, quality=86, subsampling=0, optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    whole = load("tear-0000")
    save("whole", whole)

    # At the bottom the steps go over into the whole packet, whose lower part is always the one that's shown.
    x, y, wide, tall = UPPER
    share = np.clip((np.arange(tall) - (tall - 34)) / 30, 0, 1)[:, None, None]
    steps = sorted(os.path.splitext(os.path.basename(file))[0] for file in glob.glob(os.path.join(WORK, "tear-*.png")))
    for name in [*steps[1:], "open", "front"]:
        save(name, part(load(name), UPPER) * (1 - share) + part(whole, UPPER) * share)
    save("strip", part(load("strip"), STRIP))
    print("packed")


if __name__ == "__main__":
    main()

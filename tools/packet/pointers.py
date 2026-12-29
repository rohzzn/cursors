"""Reads the arrow of a pack, in the largest size it has."""
import io
import os
import struct

import numpy as np
from PIL import Image

PACKS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "packs")


def pointer(pack):
    """The arrow of a pack as an RGBA picture, without the empty space round it."""
    folder = os.path.join(PACKS, pack)
    with open(os.path.join(folder, "pack.ini"), encoding="utf-8-sig") as ini:
        name = next(line.split("=", 1)[1].strip() for line in ini if line.lower().startswith("arrow="))
    with open(os.path.join(folder, name), "rb") as file:
        picture = largest(file.read())
    return picture.crop(picture.getchannel("A").point(lambda alpha: 255 * (alpha > 20)).getbbox())


def largest(cursor):
    if cursor[:4] == b"RIFF":  # an animation: its first frame
        start = cursor.find(b"icon")
        size, = struct.unpack("<I", cursor[start + 4:start + 8])
        cursor = cursor[start + 8:start + 8 + size]
    count, = struct.unpack("<H", cursor[4:6])
    entries = [struct.unpack("<BBBBHHII", cursor[6 + 16 * i:22 + 16 * i]) for i in range(count)]
    *_, size, start = max(entries, key=lambda entry: entry[0] or 256)
    data = cursor[start:start + size]
    if data[:4] == b"\x89PNG":
        return Image.open(io.BytesIO(data)).convert("RGBA")

    header, width, height, _, bits = struct.unpack("<IiiHH", data[:16])
    if bits != 32:
        raise ValueError(f"{bits} bits aren't read here")
    pixels = np.frombuffer(data, np.uint8, width * height // 2 * 4, header).reshape(height // 2, width, 4)
    return Image.fromarray(pixels[::-1][..., [2, 1, 0, 3]].copy(), "RGBA")

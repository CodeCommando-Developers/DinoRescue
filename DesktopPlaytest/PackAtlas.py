"""Repack the shared Unity sprite atlas for the SDL2 desktop player."""

import gzip
import struct
from pathlib import Path

from PIL import Image


def pack_atlas():
    here = Path(__file__).resolve().parent
    source = here.parent / "Assets" / "Resources" / "Art" / "valley.png"
    with Image.open(source) as image:
        if image.size != (2048, 2048):
            raise ValueError("The desktop atlas is expected to be 2048 x 2048.")
        data = struct.pack("<II", *image.size) + image.convert("RGBA").tobytes()
    (here / "valley.rgba.gz").write_bytes(gzip.compress(data, compresslevel=9, mtime=0))


if __name__ == "__main__":
    pack_atlas()

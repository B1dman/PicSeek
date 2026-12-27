"""Encode test fixtures from the existing synthetic screenshots."""
from pathlib import Path
from PIL import Image

root = Path("build/fixtures")
with Image.open(root / "IMG_1020.png") as note:
    note.resize((2128, 1072)).save(root / "lossy.webp", quality=88)
    transparent = note.convert("RGBA")
    transparent.paste((0, 0, 0, 0), (0, 0, 50, 50))
    transparent.save(root / "alpha.webp", lossless=True)
    with Image.open(root / "IMG_1021.png") as pickup:
        pickup.save(root / "animated.webp", save_all=True, append_images=[note],
                    lossless=True, duration=800, loop=0)

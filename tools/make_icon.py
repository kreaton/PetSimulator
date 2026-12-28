"""Draws the PET Simulator icon: a cream PET-style frame round a dark screen with a green pi in PET pixels.
Writes PetSimulator/Assets/app.ico (every Windows size), app-256.png, app.icns (for the Mac, with the wider margin
icons have there) and tools/app-512.png. Needs Python with Pillow:  python tools/make_icon.py"""
from pathlib import Path
from PIL import Image, ImageDraw

S = 1024  # master canvas; each size is resampled from it
ROOT = Path(__file__).resolve().parent.parent
FRAME, SCREEN, GREEN = (222, 212, 184), (8, 18, 10), (92, 255, 122)
PI = ["........", ".######.", "..#..#..", "..#..#..", "..#..#..", "..#..#..", ".##..##.", "........"]


def draw():
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((32, 32, S - 32, S - 32), radius=170, fill=FRAME)
    d.rounded_rectangle((120, 120, S - 120, S - 120), radius=110, fill=SCREEN)
    cell = 88
    left = (S - 8 * cell) // 2
    for y, row in enumerate(PI):
        for x, c in enumerate(row):
            if c == "#":
                d.rectangle((left + x * cell, left + y * cell, left + (x + 1) * cell - 1, left + (y + 1) * cell - 1), fill=GREEN)
    return img


if __name__ == "__main__":
    master = draw()
    assets = ROOT / "PetSimulator" / "Assets"
    master.resize((512, 512), Image.LANCZOS).save(ROOT / "tools" / "app-512.png")
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = [master.resize((n, n), Image.LANCZOS) for n in sizes]
    frames[-1].save(assets / "app.ico", sizes=[(n, n) for n in sizes], append_images=frames[:-1])
    frames[-1].save(assets / "app-256.png")
    mac = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    mac.paste(master.resize((880, 880), Image.LANCZOS), (72, 72))
    mac.save(assets / "app.icns")
    print("Wrote app.ico, app-256.png, app.icns and tools/app-512.png")

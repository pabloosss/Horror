"""Pictures of the main menu: neon title, round lift buttons and a door leaf.

    python3 menu.py       writes Horror/Assets/Resources/Menu
"""
import shutil
import bpy
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import kabina, scena
from klocki import Mesh, turn
from obrazy import FONTS, SANS

OUT = scena.HERE.parents[1] / "Horror/Assets/Resources/Menu"
TITLE = "ZMIENNIK"
W, H, CELL = 1400, 328, 328


def blur(a, s):
    return cv2.GaussianBlur(a, (0, 0), s)


def over(rgb, a):
    return np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])


def png(name, img):
    Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype(np.uint8)).save(OUT / name, optimize=True)
    print(name, img.shape[1], "x", img.shape[0], (OUT / name).stat().st_size // 1024, "KB")


def title():
    """Glass tubes bent into letters. Lit letters are separate, each with its own glow."""
    S = 3
    size, gap = int(212 * S), 30 * S
    f = ImageFont.truetype(SANS, size)
    widths = [f.getlength(c) for c in TITLE]
    x = (W * S - sum(widths) - gap * (len(TITLE) - 1)) / 2
    whole, letters, middle = np.zeros((H, W), np.float32), [], []
    for c, w in zip(TITLE, widths):
        im = Image.new("L", (W * S, H * S), 0)
        ImageDraw.Draw(im).text((x, H * S / 2), c, font=f, fill=255, anchor="lm")
        box = im.getbbox()
        a = np.asarray(im.resize((W, H), Image.LANCZOS), np.float32) / 255
        letters.append(a); whole = np.maximum(whole, a)
        middle.append((box[0] + box[2]) / 2 / S)
        x += w + gap
    # Dead tubes: brownish glass with a thin highlight, and a shadow on the wall.
    light = np.clip(blur(whole, 1.2) - np.roll(blur(whole, 2.2), (3, 2), (0, 1)), 0, 1)
    glass = np.array([.30, .215, .15]) * (.62 + .9 * light[..., None])
    shadow = np.roll(blur(whole, 5), (9, 6), (0, 1)) * .8
    alpha = whole + (1 - whole) * shadow
    png("Tytul.png", over(glass * (whole / np.maximum(alpha, 1e-4))[..., None], alpha))
    # Burning tubes: almost white core, orange edge, wide warm glow.
    sheet = np.zeros((CELL * 2, CELL * 4, 4), np.float32)
    for i, (a, m) in enumerate(zip(letters, middle)):
        pad = CELL
        big = np.pad(a, ((0, 0), (pad, pad)))
        x0 = int(round(m)) + pad - CELL // 2
        a = big[:, x0:x0 + CELL]
        core = np.clip(blur(a, 1.6) * 1.9 - .95, 0, 1) ** .8
        halo = .85 * blur(a, 7) + .75 * blur(a, 19) + .62 * blur(a, 40)
        yy, xx = np.mgrid[0:CELL, 0:CELL] / (CELL - 1) * 2 - 1
        halo *= np.clip(1.25 - np.maximum(np.abs(xx), np.abs(yy)) ** 4 * 1.25, 0, 1)     # fades out before the edge of the cell
        rgb = np.array([1., .50, .16]) * np.ones((CELL, CELL, 1))
        rgb = rgb * (1 - a[..., None]) + np.array([1., .70, .33]) * a[..., None]
        rgb = rgb * (1 - core[..., None]) + np.array([1., .955, .85]) * core[..., None]
        sheet[i // 4 * CELL:i // 4 * CELL + CELL, i % 4 * CELL:i % 4 * CELL + CELL] = over(rgb, np.maximum(a, np.clip(halo * .72, 0, .92)))
    png("Tytul_Swiatlo.png", sheet)
    print("srodki liter:", ", ".join(f"{m / W:.4f}f" for m in middle), " komorka:", round(CELL / W, 4))


def render(mesh, w, h, width, lamps, film):
    """Straight front view, `width` metres across. The mesh faces -z."""
    sc = scena.reset()
    a = mesh.arrays(); a["part"] = np.zeros(len(a["pos"]), int)
    scena.add_objects(a, "K")
    for d in lamps: scena.add_light(d)
    ob = scena.camera((0, 0, -3), (0, 0, 1), (0, 1, 0))
    ob.data.type = "ORTHO"; ob.data.ortho_scale = width * max(1, h / w)
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.film_transparent = film
    sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    sc.cycles.samples = 96; sc.cycles.use_denoising = True
    sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = .55
    path = str(scena.CACHE / "menu.png"); sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return np.asarray(Image.open(path).convert("RGBA"), np.float32) / 255


LAMPS = [dict(kind="area", pos=(-.35, .55, -.75), look=(.4, -.55, .75), size=(.5, .4), power=5.5, color=(1., .86, .68), group="near"),
         dict(kind="area", pos=(.55, -.10, -.6), look=(-.6, .1, .6), size=(.2, .6), power=1.3, color=(1., .72, .45), group="near")]


def buttons():
    ring = Mesh(seed=1)
    R, C = kabina.RING, kabina.CAP
    ring.lathe([(R + .004, 0), (R + .004, .004), (R, .011), (R - .006, .015), (C + .003, .015), (C + .001, .009)], "mosiadz", 72, (0, 0, 0), turn(-90, "x"))
    ring.add(kabina.cap(0))
    base = render(ring, 512, 512, .132, LAMPS, True)
    digits = np.asarray(Image.open(scena.HERE.parents[1] / "Horror/Assets/Korytarze/Tekstury/Cyfry.jpg"), np.float32) / 255
    n = 256
    size = int(round(2 * C / .132 * n))
    yy, xx = np.mgrid[0:n, 0:n]; r = np.hypot(xx - n / 2 + .5, yy - n / 2 + .5) / (size / 2)
    base = cv2.resize(base, (n, n), interpolation=cv2.INTER_AREA)
    shade = np.clip(1.06 - r, 0, 1)[..., None]
    sheet = np.zeros((2 * n, 4 * n, 4), np.float32)
    for k in range(4):
        cell = digits[k // 4 * 256:k // 4 * 256 + 256, k % 4 * 256:k % 4 * 256 + 256]
        cell = cv2.resize(cell, (size, size), interpolation=cv2.INTER_AREA)
        mark = np.zeros((n, n, 3), np.float32); o = (n - size) // 2; mark[o:o + size, o:o + size] = cell
        dark = base.copy()
        dark[..., :3] = dark[..., :3] * (1 - mark[..., :1]) + np.array([.84, .79, .68]) * mark[..., :1]
        sheet[:n, k * n:k * n + n] = dark
        # The lamp under the cap: numeral, glow around it and a thin bright rim.
        rim = np.exp(-((r - .955) / .035) ** 2)
        glow = np.array([1., .62, .24]) * (.40 * mark[..., 1:2] + .30 * mark[..., 2:] + .85 * rim[..., None] + .10 * shade)
        lit = base.copy(); lit[..., :3] = lit[..., :3] + glow * (r < 1.25)[..., None]
        lit[..., :3] = lit[..., :3] * (1 - mark[..., :1]) + np.array([1., .93, .72]) * mark[..., :1]
        sheet[n:, k * n:k * n + n] = lit
    png("Przyciski.png", sheet)


def leaf():
    """Part of a door leaf, 0.73 x 1.157 m. The menu closes two of them over a page."""
    m = Mesh().add(kabina.door_leaf(-1), (0, -1.48, 0))
    lamps = [dict(kind="area", pos=(-.5, 1.6, -1.5), look=(.3, -.8, .9), size=(1.2, .8), power=30, color=(1., .84, .64), group="near")]
    img = render(m, 512, 812, .73, lamps, False)[..., :3]
    cv2.imwrite(str(OUT / "Skrzydlo.jpg"), (img[..., ::-1] * 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92])


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    title(); buttons(); leaf()
    shutil.copy(SANS, OUT / "Jost.ttf"); shutil.copy(FONTS / "Jost-LICENSE.txt", OUT / "Jost-LICENSE.txt")

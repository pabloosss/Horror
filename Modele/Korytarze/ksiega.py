"""Pictures of the guest book: document photographs, the one nobody has developed and a loose page.

    python3 ksiega.py       writes Horror/Assets/Resources/Ksiega

Modele/Ksiega holds the portraits of the guests rendered from the models used in the game,
960 x 1200 with a transparent background. Replace one of them after changing a model.
"""
import math
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Modele/Ksiega"
OUT = ROOT / "Horror/Assets/Resources/Ksiega"
SANS = str(ROOT / "Archiwum/Hotel/Browser/fonts/Jost_400Regular.ttf")
W, H = 480, 600
LIGHT = np.array([.965, .900, .790])
# Name, seed of the scratches and the stamp, softness of the lens.
GUESTS = (("Marian", 7, 1.5), ("Helena", 21, 2.1), ("Biznesmen", 40, 2.3))


def blur(a, s):
    return cv2.GaussianBlur(a, (0, 0), s)


def noise(rng, h, w, s):
    return blur(rng.normal(size=(h, w)).astype(np.float32), s)


def jpg(name, rgb, quality=93):
    Image.fromarray((np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8)).save(OUT / name, quality=quality, subsampling=0)
    print(name, rgb.shape[1], "x", rgb.shape[0], (OUT / name).stat().st_size // 1024, "KB")


def source(name):
    return np.asarray(Image.open(SOURCE / (name + ".png")).resize((W * 2, H * 2), Image.LANCZOS), np.float32) / 255


def stamp(n, angle):
    """Round ink stamp of the hotel, n pixels wide, as coverage 0..1."""
    N = n * 4
    im = Image.new("L", (N, N), 0)
    d, c = ImageDraw.Draw(im), N / 2
    for r, w in ((.485, .016), (.33, .009)):
        d.ellipse([c - r * N, c - r * N, c + r * N, c + r * N], outline=255, width=int(w * N))
    f = ImageFont.truetype(SANS, int(.118 * N))

    def ring(text, start, step, r, flip):
        for i, ch in enumerate(text):
            a = math.radians(start + step * i)
            g = Image.new("L", (int(.2 * N),) * 2, 0)
            ImageDraw.Draw(g).text((g.width / 2, g.height / 2), ch, font=f, fill=255, anchor="mm")
            g = g.rotate(-math.degrees(a) + (180 if flip else 0), resample=Image.BICUBIC)
            x, y = c + r * N * math.sin(a), c - r * N * math.cos(a)
            im.paste(255, (int(x - g.width / 2), int(y - g.height / 2)), g)
    ring("HOTEL POLONEZ", -78, 13, .408, False)
    ring("RECEPCJA", 137, -12.3, .408, True)
    d.text((c, c), "P", font=ImageFont.truetype(SANS, int(.30 * N)), fill=255, anchor="mm")
    d.line([c - .2 * N, c + .17 * N, c + .2 * N, c + .17 * N], fill=255, width=int(.012 * N))
    return np.asarray(im.rotate(angle, resample=Image.BICUBIC).resize((n, n), Image.LANCZOS), np.float32) / 255


def portrait(name, seed, soft):
    """A cheap photograph for documents: hard film, soft lens, warm paper, stamp in the corner."""
    a, rng = source(name), np.random.default_rng(seed)
    h, w = H * 2, W * 2
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    back = .66 + .16 * np.exp(-(((x - w * .36) / (w * .55)) ** 2 + ((y - h * .34) / (h * .5)) ** 2)) - .20 * (y / h) ** 2
    back += .035 * (noise(rng, h, w, 60) * 60)          # uneven cloth behind the sitter
    g = np.clip(a[..., 0] * .26 + a[..., 1] * .52 + a[..., 2] * .22, 0, 1)
    g = 1 / (1 + np.exp(-(g - .40) * 6.6))
    g = (g - .045) / (.955 - .045) * .90 + .045
    im = blur(g * a[..., 3] + back * (1 - a[..., 3]), soft)
    im = im * .86 + .14 * blur(im, 13)
    im = im + .040 * noise(rng, h, w, 1.25) * 2.2 * (1.1 - np.abs(im - .5))
    r = np.hypot((x - w / 2) / (w * .62), (y - h / 2) / (h * .62))
    im *= 1 - .34 * np.clip(r - .55, 0, 1) ** 1.6
    im = cv2.resize(np.clip(im, 0, 1), (W, H), interpolation=cv2.INTER_AREA)
    dark = np.array([.092, .068, .054])
    rgb = dark + (LIGHT - dark) * im[..., None] ** 1.03

    dust = np.zeros((H, W), np.uint8)
    for _ in range(26):
        cv2.circle(dust, (int(rng.integers(W)), int(rng.integers(H))), int(rng.integers(0, 2)), int(rng.integers(60, 190)), -1)
    for _ in range(3):
        p, q = np.array([rng.integers(W), rng.integers(H)], float), rng.normal(size=2)
        for _ in range(int(rng.integers(20, 60))):
            q += rng.normal(size=2) * .16
            q /= np.linalg.norm(q)
            end = p + 2 * q
            cv2.line(dust, tuple(p.astype(int).tolist()), tuple(end.astype(int).tolist()), 120, 1, cv2.LINE_AA)
            p = end
    dust = blur(dust.astype(np.float32) / 255, .7)[..., None]
    rgb = rgb + (np.array([.96, .92, .83]) - rgb) * dust * .55

    n = int(W * .52)
    ink = np.zeros((H + n, W + n), np.float32)
    left, top = int(W * .63), int(H * .665)
    ink[top:top + n, left:left + n] = stamp(n, 14 + seed % 9)
    ink = ink[:H, :W] * np.clip(.80 + .30 * (noise(rng, H, W, 2.2) * 4 + noise(rng, H, W, 14) * 22), .12, 1)
    jpg(name + ".jpg", rgb * (1 - (1 - np.array([.36, .27, .56])) * ink[..., None] * .92))


def unknown():
    """A photograph that never developed: somebody stands there, but nobody can say who."""
    rng = np.random.default_rng(31)
    h, w = H * 2, W * 2
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    head = np.clip(1.15 - np.hypot((x - w * .50) / (w * .165), (y - h * .40) / (h * .185)) ** 3, 0, 1)
    body = source("Biznesmen")[..., 3] * np.clip((y - h * .60) / (h * .06), 0, 1)
    neck = ((np.abs(x - w * .50) < w * .075) & (y > h * .5) & (y < h * .7)).astype(np.float32)
    s = blur(np.maximum(np.maximum(head, body), neck), 17)
    back = .30 + .10 * np.exp(-(((x - w * .44) / (w * .5)) ** 2 + ((y - h * .36) / (h * .46)) ** 2)) + .05 * noise(rng, h, w, 50) * 50
    im = back * (1 - s) + .055 * s
    im += .035 * np.exp(-(((x - w * .475) / (w * .06)) ** 2 + ((y - h * .40) / (h * .09)) ** 2))
    edge = np.clip(np.hypot((x - w / 2) / (w * .5), (y - h / 2) / (h * .5)) - .45, 0, 1)
    im += .16 * np.clip(noise(rng, h, w, 38) * 38 - .35, 0, 1) * edge * 2          # stains of the developer
    im += .05 * noise(rng, h, w, 1.3) * 2.4
    im *= 1 - .42 * np.clip(np.hypot((x - w / 2) / (w * .62), (y - h / 2) / (h * .62)) - .5, 0, 1) ** 1.4
    im = cv2.resize(np.clip(im, 0, 1), (W, H), interpolation=cv2.INTER_AREA)
    dark = np.array([.070, .050, .042])
    jpg("Nieznany.jpg", dark + (LIGHT - dark) * im[..., None])


def sheet(w=600, h=801):
    """One loose page of the reception's paper: fibres, a fold, a ring left by a glass."""
    rng = np.random.default_rng(1994)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    grain = lambda s, k: noise(rng, h, w, s) * s * k
    tone = 1 + grain(.8, .016) + grain(9, .028) + grain(70, .05)
    fold = h * .5 + 2 * np.sin(x / 90)
    tone -= .055 * np.exp(-np.abs(y - fold) / 1.3) - .030 * np.exp(-np.abs(y - fold - 3) / 3)
    edge = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y))
    tone -= .11 * np.clip(1 - edge / 26, 0, 1) ** 2
    r = np.hypot(x - w * .845, y - h * .905)
    ring = np.exp(-((r - 66) / 3.2) ** 2) * .55 + np.exp(-((r - 61) / 7) ** 2) * .22
    ring *= np.clip(.55 + grain(16, .9), .05, 1)
    rgb = np.array([.905, .845, .705]) * tone[..., None]
    jpg("Kartka.jpg", rgb * (1 - ring[..., None] * (1 - np.array([.55, .38, .20]))), 92)


if __name__ == "__main__":
    for guest in GUESTS:
        portrait(*guest)
    unknown()
    sheet()

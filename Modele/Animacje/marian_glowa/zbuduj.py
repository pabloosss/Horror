"""Marian's head from the portrait and the scanned skull: geometry, 21 facial shapes and five textures.

pip install numpy scipy opencv-python numba
python Modele/Animacje/marian_glowa/zbuduj.py

Textures go straight to the game, geometry to Modele/Meshy/MarianV2/Glowa.npz.
Then run marian_v2.py in Blender, which joins the head with the scanned body.
"""

import sys

sys.dont_write_bytecode = True
from ksztalty import *
from negatyw import dark
from relief import relief
from uszy import paint_ears
from wlosy_tekstura import sheet as hair_sheet
from wstawki import sheet as insert_sheet
import skora
import uklad


def textures(out):
    uklad.build()
    skora.build()
    at = np.load(WORK / "uklad.npz")["r"][..., 6:8]
    z = np.load(WORK / "skora.npz")
    col = np.clip(paint_ears(z["col"].copy(), np.load(WORK / "skora_wzor.npy")), 0, 255).astype(np.uint8)
    normal, gloss = relief(col.astype(np.float32), z["w"], z["hm"], at)
    face = np.dstack([col, gloss])
    other = cv2.resize(dark(face, at, z["hm"]), (1024, 1024), interpolation=cv2.INTER_AREA)
    photo = cv2.imread(SRC).astype(np.float32)
    for name, image in (
        ("Twarz", face),
        ("Relief", normal[..., ::-1]),
        ("Negatyw", other),
        ("Wstawki", insert_sheet()),
        ("Wlosy", hair_sheet(photo)),
    ):
        cv2.imwrite(str(out / f"MarianV2_{name}.png"), image, [cv2.IMWRITE_PNG_COMPRESSION, 9])


def geometry(path):
    parts, _ = build_all()
    data = {"czesci": np.array([p["name"] for p in parts]), "ksztalty": np.array(NAMES)}
    for i, p in enumerate(parts):
        data[f"X{i}"] = p["X"].astype(np.float32)
        data[f"F{i}"] = p["F"].astype(np.int32)
        data[f"UV{i}"] = p["UV"].astype(np.float32)
        data[f"C{i}"] = p["C"].astype(np.float32)
        data[f"D{i}"] = np.stack([p["D"][k] for k in NAMES]).astype(np.float32)
        data[f"M{i}"] = np.array(p["mat"])
        if p["N"] is not None:
            data[f"N{i}"] = p["N"].astype(np.float32)
    np.savez_compressed(path, **data)
    print(sum(len(p["X"]) for p in parts), "vertices", sum(len(p["F"]) for p in parts), "triangles")


if __name__ == "__main__":
    WORK.mkdir(exist_ok=True)
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else None
    if out:
        out.mkdir(exist_ok=True)
    textures(out or OUT)
    geometry((out or SOURCE) / "Glowa.npz")

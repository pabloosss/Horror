"""Surfaces shared by the Blender preview, the light bake and the Unity materials.

tile  metres covered by one texture repeat (u, v); None for pictures and atlases
mask  texture carries patterns, colours come from c0 (base), c1 (R), c2 (G)
"""


def rgb(*v):
    return tuple(round(x / 255, 4) for x in v)


def solid(tex, tile=None, color=(255, 255, 255), smooth=.2, metal=0., **k):
    return dict(tex=tex, tile=tile, color=rgb(*color), smooth=smooth, metal=metal, mask=False, **k)


def mask(tex, tile, c0, c1, c2=(0, 0, 0), smooth=.12, **k):
    return dict(tex=tex, tile=tile, color=rgb(*c0), color2=rgb(*c1), color3=rgb(*c2), smooth=smooth, metal=0., mask=True, **k)


MATERIALS = {
    # shared joinery and shells
    "Drewno": solid("Drewno", (.8, 1.6), smooth=.50),
    "Jesion": solid("Jesion", (.8, 1.6), (255, 246, 232), smooth=.44),
    "Biel": solid("Tynk", (1.3, 1.3), (250, 246, 236), smooth=.52),
    "Krem": solid("Tynk", (1.3, 1.3), (214, 206, 184), smooth=.52),
    "Sztukateria": solid("Tynk", (2, 2), (255, 252, 244), smooth=.12),
    "Tynk": solid("Tynk", (2, 2), (240, 234, 222), smooth=.08),
    "Parkiet": solid("Parkiet", (.7, .7), smooth=.62, normal="Parkiet_Normal"),
    "Kafle": solid("Kafle", (1.2, 1.2), smooth=.74, normal="Kafle_Normal"),
    "Mosiadz": solid("Mosiadz", (.5, .5), smooth=.70, metal=1.),
    "Fornir": solid("Fornir", (1, 1), smooth=.60),
    "Stal": solid("Stal", (.5, .5), (228, 192, 146), smooth=.68, metal=.82),
    "Pryzmat": solid("Pryzmat", (.12, .12), (255, 219, 168), smooth=.82, emission=1.35),
    "PanelWindy": solid("PanelWindy", smooth=.66, metal=.80),
    "WykladzinaWindy": mask("Wykladzina", (.64, .64), (92, 24, 28), (150, 106, 60), (48, 14, 20), smooth=.04),
    "Przycisk": solid("Tynk", (1, 1), (30, 26, 24), smooth=.6),          # Unity draws it with Hotel/Przycisk
    "Rama": solid("Mosiadz", (.35, .35), (214, 196, 168), smooth=.52, metal=.85),
    "Czern": solid("Tynk", (1, 1), (34, 30, 28), smooth=.50),
    # pictures and plates
    "Obrazy": solid("Obrazy", smooth=.42),
    **{"Obraz_" + k: solid("Zywy_" + k, smooth=.42) for k in ("portret", "brzozy", "jelen_pion", "kwiaty", "hotel", "jelen", "jezioro", "morze", "miasto", "tramwaj")},
    "Tablice": solid("Tablice", smooth=.55),
    "Dywan": solid("Dywan", smooth=.05),
    "Drobiazgi": solid("Drobiazgi", smooth=.38),
    "Lisc": solid("Drobiazgi", smooth=.34, two_sided=True),
    # light sources and glass
    "Klosz": solid("Tynk", (1, 1), (255, 244, 226), smooth=.80, emission=2.6),
    "Szklo": solid("SzkloPrazki", (.3, .3), (255, 206, 138), smooth=.62, emission=.95),
    "Abazur": solid("Tkanina", (.3, .3), (255, 214, 158), smooth=.05, emission=1.15),
    "Firana": solid("Tkanina", (.4, .4), (112, 150, 206), smooth=.02, emission=.62, two_sided=True),
    "Firanka": solid("Firanka", smooth=.10, emission=1.35),
    "Miasto": solid("Miasto", smooth=.86, emission=1.5),
    # carpets
    "ChodnikBurgund": mask("Chodnik", (1.5, 1.5), (112, 26, 32), (38, 22, 30), (184, 138, 78), smooth=.04),
    "ChodnikGranat": mask("Chodnik", (1.5, 1.5), (42, 54, 82), (28, 24, 34), (178, 150, 100), smooth=.04),
    "WykladzinaBurgund": mask("Wykladzina", (.64, .64), (110, 26, 32), (184, 134, 76), (56, 16, 22), smooth=.04),
    "WykladzinaRdza": mask("Wykladzina", (.64, .64), (98, 70, 44), (190, 128, 58), (58, 40, 28), smooth=.04),
    # one wallpaper per floor
    "Tapeta0": mask("Tapeta_Adamaszek", (.53, .72), (196, 166, 116), (206, 178, 130), smooth=.10),
    "Tapeta1": mask("Tapeta_Adamaszek", (.53, .72), (78, 102, 84), (112, 134, 108), smooth=.16),
    "Tapeta2": mask("Tapeta_Pasy", (1.06, 1.06), (146, 84, 64), (116, 58, 46), (196, 154, 98), smooth=.14),
    "Tapeta3": mask("Tapeta_Kwiaty", (1.06, 1.06), (108, 128, 146), (178, 152, 146), (74, 92, 88), smooth=.12),
    "Tapeta4": mask("Tapeta_Adamaszek", (.53, .72), (96, 100, 58), (128, 128, 78), smooth=.16),
    "Tapeta5": mask("Tapeta_Kwiaty", (1.06, 1.06), (206, 170, 112), (156, 92, 62), (122, 112, 70), smooth=.12),
    "Tapeta6": mask("Tapeta_Owale", (.80, .80), (196, 186, 150), (138, 122, 80), (196, 120, 50), smooth=.14),
    "Tapeta7": mask("Tapeta_Pasy", (1.06, 1.06), (150, 132, 118), (128, 106, 94), (112, 86, 72), smooth=.10),
    "Lamperia7": solid("Tynk", (2, 2), (120, 66, 52), smooth=.60),
    "Zaslona1": solid("Tkanina", (.5, .5), (74, 28, 30), smooth=.03, two_sided=True),
    "Zaslona7": solid("Tkanina", (.5, .5), (78, 66, 54), smooth=.03, two_sided=True),
}

# Names used while modelling -> material on each landing.
COMMON = dict(drewno="Drewno", jesion="Jesion", biel="Biel", krem="Krem", sztukateria="Sztukateria", tynk="Tynk", parkiet="Parkiet",
              kafle="Kafle", mosiadz="Mosiadz", rama="Rama", czern="Czern", obrazy="Obrazy", tablice="Tablice", dywan="Dywan",
              drobiazgi="Drobiazgi", lisc="Lisc", klosz="Klosz", klosz_mrozony="Szklo", abazur="Abazur", firana="Firana", firanka="Firanka", miasto="Miasto",
              przycisk="Przycisk", fornir="Fornir", stal="Stal", pryzmat="Pryzmat", panel_windy="PanelWindy", chodnik="ChodnikBurgund", wykladzina="WykladzinaBurgund", zaslona="Zaslona1", lamperia="Lamperia7")


def names(floor):
    n = dict(COMMON, tapeta=f"Tapeta{floor}")
    n.update({m.lower(): m for m in MATERIALS if m.startswith("Obraz_")})
    if floor == "K":
        n.update(wykladzina="WykladzinaWindy", tapeta="Tapeta0")
    if floor == 3:
        n.update(chodnik="ChodnikGranat")
    if floor == 6:
        n.update(wykladzina="WykladzinaRdza")
    if floor == 7:
        n.update(zaslona="Zaslona7")
    return n

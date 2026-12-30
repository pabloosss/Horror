"""Computes the light of every landing and of the cabin once, in Cycles.

    python3 wypiek.py 0 1 2 3 4 5 6 7 K [--rozmiar 2048] [--probki 24]

Results land in /tmp/korytarze/wypiek and are turned into Unity textures by eksport.py:
    <n>_uv.npy       lightmap coordinates, one pair per triangle corner
    <n>_lampy.npy    light of the lamps, linear RGB
    <n>_reszta.npy   windows, open rooms and the cabin
    <n>_odbicie_*    what the shiny parts reflect, a small panorama
"""
import argparse
import math
import time
import bpy
import cv2
import numpy as np
import xatlas
from mathutils.bvhtree import BVHTree
from pyoidn import denoise
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import kabina, pietra, scena

OUT = scena.CACHE / "wypiek"; OUT.mkdir(exist_ok=True)
# Seat, zoomed mirror view and both of them behind the glass. The landing starts at x = -0.22.
SEATS = np.array([(0, 1.545, -.82), (.12, 1.548, -.52), (2.65, 1.545, -.82), (2.53, 1.548, -.52)])


def load(n):
    """Geometry, lights and the reflection centre of one bake."""
    if n == "K":
        a = kabina.arrays(kabina.build())
        return a, [kabina.LAMP], [], (0., 1.45, -.15), SEATS
    l = pietra.build(n)
    return pietra.arrays(l), l.lamps, l.rest, l.probe, SEATS + (.22, 0, 0)


def density(a, eyes):
    """Relative texel density: near and visible surfaces get most of the map."""
    p, normal = a["pos"], np.cross(a["pos"][:, 1] - a["pos"][:, 0], a["pos"][:, 2] - a["pos"][:, 0])
    area = np.linalg.norm(normal, axis=1) / 2
    normal = normal / (2 * area[:, None])
    tree = BVHTree.FromPolygons(p.reshape(-1, 3).tolist(), np.arange(p.size // 3).reshape(-1, 3).tolist())
    middle = p.mean(1)
    near = np.full(len(p), 99.)
    for eye in eyes:
        d = eye - middle
        dist = np.linalg.norm(d, axis=1)
        front = (d * normal).sum(1) > 0
        for i in np.nonzero(front & (dist < near))[0]:
            for w in ((.34, .33, .33), (.8, .1, .1), (.1, .8, .1), (.1, .1, .8)):
                s = w[0] * p[i, 0] + w[1] * p[i, 1] + w[2] * p[i, 2] + normal[i] * .002
                r = eye - s; ln = float(np.linalg.norm(r))
                if tree.ray_cast(s.tolist(), (r / ln).tolist(), ln - .01)[0] is None:
                    near[i] = ln
                    break
    seen = near < 98
    big = (area > .05) & ~seen
    want = np.where(seen, np.clip(2.6 / near, .34, 1.5), np.where(big, .30, .20))
    want = want * np.clip(a["dens"], .15, 1.5)
    # Knobs, leaves and beads are lit almost evenly. A few texels are enough for them.
    key = np.unique(np.round(p.reshape(-1, 3), 4), axis=0, return_inverse=True)[1].reshape(-1, 3)
    n = key.max() + 1
    link = coo_matrix((np.ones(len(key) * 2), (np.r_[key[:, 0], key[:, 0]], np.r_[key[:, 1], key[:, 2]])), (n, n))
    body = connected_components(link, directed=False)[1][key[:, 0]]
    size = np.bincount(body, area)[body]
    want *= np.interp(np.sqrt(size), (.03, .30), (.45, 1.))
    return np.maximum(want, .08), area


def unwrap(a, dens, area, size):
    """Lightmap coordinates from xatlas. Density classes become differently scaled meshes."""
    step = np.round(np.log2(dens) * 2).astype(int)
    p = np.round(a["pos"], 5)
    total = float((area * 4. ** (step / 2)).sum())
    tpu = math.sqrt(size * size * .70 / total)
    for _ in range(6):
        atlas, parts = xatlas.Atlas(), []
        for k in np.unique(step):
            idx = np.nonzero(step == k)[0]
            v = (p[idx] * 2. ** (k / 2)).reshape(-1, 3).astype(np.float32)
            atlas.add_mesh(v, np.arange(len(v), dtype=np.uint32).reshape(-1, 3), a["normal"][idx].reshape(-1, 3).astype(np.float32))
            parts.append(idx)
        chart, pack = xatlas.ChartOptions(), xatlas.PackOptions()
        chart.max_iterations = 2
        pack.padding = 3; pack.texels_per_unit = tpu; pack.bilinear = True; pack.rotate_charts = True
        atlas.generate(chart, pack)
        side = max(atlas.width, atlas.height)
        if atlas.atlas_count == 1 and side <= size:
            break
        tpu *= size / side * .985
    uv = np.zeros(a["uv"].shape)
    for i, idx in enumerate(parts):
        source, _, t = atlas[i]
        uv[idx[source // 3], source % 3] = t * (atlas.width, atlas.height) / size
    e = (uv[:, 1:] - uv[:, :1]); fill = np.abs(e[:, 0, 0] * e[:, 1, 1] - e[:, 0, 1] * e[:, 1, 0]).sum() / 2
    print(f"   mapa {atlas.width}x{atlas.height}, {atlas.chart_count} kawalkow, {tpu:.0f} teksli/m, wypelnienie {fill:.2f}", flush=True)
    return uv


def spread(img, mask):
    """Fill empty texels with the nearest baked one."""
    _, label = cv2.distanceTransformWithLabels((~mask).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(mask)
    table = np.zeros((label.max() + 1, 2), int)
    table[label[ys, xs]] = np.stack([ys, xs], 1)
    s = table[label]
    return img[s[..., 0], s[..., 1]]


def bake(a, n, uv, lights, size, samples, seed=0):
    sc = scena.reset()
    objects = scena.add_objects(a, n, preview=False, uv1=uv)
    for d in lights:
        scena.add_light(d)
    im = bpy.data.images.new("wynik", size, size, alpha=True, float_buffer=True)
    im.generated_color = (0, 0, 0, 0)
    for m in bpy.data.materials:
        if m.use_nodes and m.users:
            t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = im
            m.node_tree.nodes.active = t
    sc.cycles.samples = samples; sc.cycles.seed = seed
    sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 5
    sc.cycles.sample_clamp_indirect = 6
    sc.cycles.use_adaptive_sampling = False
    out, mask = np.zeros((size, size, 3), np.float32), np.zeros((size, size), bool)
    for ob in objects:
        im.pixels.foreach_set(np.zeros(size * size * 4, np.float32))
        ob.data.uv_layers.active = ob.data.uv_layers["UV1"]
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.object.bake(type="DIFFUSE", pass_filter={"DIRECT", "INDIRECT"}, margin=0, use_clear=False)
        px = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(px)
        px = px.reshape(size, size, 4)[::-1]            # row 0 on top
        hit = px[..., 3] > 0
        out[hit] = px[hit, :3]; mask |= hit
    full = spread(out, mask)
    return np.ascontiguousarray(denoise(np.ascontiguousarray(full), hdr=True, filter_type="RTLightmap")), mask


def panorama(a, n, lights, at, channels, width=512, samples=64):
    """Equirectangular view from `at`; u = 0.5 looks along +z of the landing."""
    sc = scena.reset()
    a = dict(a, glow=a["glow"] * np.array(channels, float))
    scena.add_objects(a, n, preview=True)
    for d in lights:
        scena.add_light(d)
    ob = scena.camera(at, (0, 0, 1), (0, 1, 0))
    ob.data.type = "PANO"; ob.data.panorama_type = "EQUIRECTANGULAR"
    sc.render.resolution_x, sc.render.resolution_y = width, width // 2
    sc.cycles.samples = samples; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 5
    sc.cycles.sample_clamp_indirect = 4
    sc.render.image_settings.file_format = "OPEN_EXR"; sc.render.image_settings.color_depth = "32"
    path = str(OUT / f"tmp_{n}.exr"); sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    px = np.empty(width * (width // 2) * 4, np.float32); img.pixels.foreach_get(px)
    rgb = np.ascontiguousarray(px.reshape(width // 2, width, 4)[::-1, :, :3])
    return np.ascontiguousarray(denoise(rgb, hdr=True))


def run(n, size, samples, only=()):
    t = time.time()
    a, lamps, rest, at, eyes = load(n)
    print(f"{n}: {len(a['pos'])} trojkatow", flush=True)
    dens, area = density(a, eyes)
    uv = unwrap(a, dens, area, size)
    np.save(OUT / f"{n}_uv.npy", uv)
    print(f"   rozwiniecie {time.time() - t:.0f}s", flush=True)
    img, mask = bake(a, n, uv, lamps, size, samples)
    np.save(OUT / f"{n}_lampy.npy", img.astype(np.float16)); np.save(OUT / f"{n}_maska.npy", mask)
    print(f"   lampy {time.time() - t:.0f}s, pokrycie {mask.mean():.2f}", flush=True)
    if rest:
        img, _ = bake(a, n, uv, rest, size // 2, samples, 1)
        np.save(OUT / f"{n}_reszta.npy", img.astype(np.float16))
        print(f"   reszta {time.time() - t:.0f}s", flush=True)
    np.save(OUT / f"{n}_odbicie_lampy.npy", panorama(a, n, lamps, at, (1, 1, 0)).astype(np.float16))
    if rest:
        np.save(OUT / f"{n}_odbicie_reszta.npy", panorama(a, n, rest, at, (0, 0, 1)).astype(np.float16))
    print(f"   razem {time.time() - t:.0f}s", flush=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser(); p.add_argument("pietra", nargs="+")
    p.add_argument("--rozmiar", type=int, default=2048); p.add_argument("--probki", type=int, default=24)
    q = p.parse_args()
    for n in q.pietra:
        run(n if n == "K" else int(n), q.rozmiar, q.probki)

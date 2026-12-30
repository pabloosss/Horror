"""Quick Cycles preview from the player's seat: python3 podglad.py 1 4 out_dir"""
import sys, time
import bpy
import scena, pietra


def shot(n, out, spp=20, height=900, border=(.07, .47), exposure=0., mirror=False):
    sc = scena.reset()
    l = pietra.build(n)
    scena.add_objects(pietra.arrays(l), n)
    scena.add_lights(l)
    if mirror:     # the eye behind the glass, see CabinMirror.VirtualEye
        scena.camera((2.75, 1.548, -.52), (-2.75, -.24, 2.35), (0, 1, 0), 40.)
        border = (.28, .78)
    else:
        scena.player_camera()
    sc.render.resolution_y = height; sc.render.resolution_x = int(height * 16 / 9)
    sc.render.use_border = sc.render.use_crop_to_border = True
    sc.render.border_min_x, sc.render.border_max_x = border
    sc.render.border_min_y, sc.render.border_max_y = 0, 1
    sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 4
    sc.cycles.glossy_bounces = 2; sc.cycles.sample_clamp_indirect = 4
    sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = exposure
    sc.render.image_settings.file_format = "PNG"; sc.render.filepath = out
    t = time.time(); bpy.ops.render.render(write_still=True)
    print("->", out, f"{time.time() - t:.0f}s", flush=True)


if __name__ == "__main__":
    out, mirror = sys.argv[-1], "lustro" in sys.argv
    for n in (int(a) for a in sys.argv[1:-1] if a != "lustro"):
        shot(n, f"{out}/{'m' if mirror else 'p'}{n}.png", mirror=mirror)

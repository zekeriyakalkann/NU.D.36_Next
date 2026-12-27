"""Sky for Hafta 1-3: crops an equirectangular Poly Haven "puresky" HDR to the part above the horizon (plus a few degrees
below), clamps the sun disc (the directional light draws it), and prints the sun direction and the average colours that the
fog and the ambient light use. Never opens or saves a .blend.
blender --background --factory-startup --python gokyuzu.py -- <in 8k.hdr> <out.exr> <out width>"""
import json
import sys

import bpy
import numpy as np

src, dst, width = sys.argv[sys.argv.index("--") + 1:][:3]
width = int(width)
img = bpy.data.images.load(src)
img.colorspace_settings.name = "Non-Color"
w, h = img.size
px = np.empty(w * h * 4, dtype=np.float32)
img.pixels.foreach_get(px)
px = px.reshape(h, w, 4)[:, :, :3]          # row 0 = bottom
lum = px @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
sy, sx = np.unravel_index(np.argmax(lum), lum.shape)
bright = lum > lum.max() * 0.25
ys, xs = np.nonzero(bright)
report = {
    "size": [w, h],
    "sun_u": float(xs.mean() / w), "sun_elevation_deg": float((ys.mean() + 0.5) / h * 180 - 90),
    "sun_peak": float(lum.max()),
}
el = (np.arange(h) + 0.5) / h * 180 - 90


def avg(lo, hi):
    band = px[(el >= lo) & (el < hi)]
    clip = np.minimum(band, 4.0)
    return [round(float(v), 4) for v in clip.reshape(-1, 3).mean(axis=0)]


report.update(horizon=avg(0.5, 4), low=avg(4, 15), mid=avg(15, 45), top=avg(45, 90), upper_half=avg(0, 90))

# Box filter to the output width, keep elevation -5.625 .. 90 (a multiple of 4 rows).
f = w // width
sm = px[: h // f * f, : w // f * f].reshape(h // f, f, w // f, f, 3).mean(axis=(1, 3))
oh = sm.shape[0]
first = int(oh * (90 - 5.625) / 180)
first -= (oh - first) % 4
crop = np.minimum(sm[first:], 12.0)
report["out"] = [crop.shape[1], crop.shape[0]]
report["out_min_elevation_deg"] = first / oh * 180 - 90
out = bpy.data.images.new("gok", crop.shape[1], crop.shape[0], alpha=False, float_buffer=True)
out.colorspace_settings.name = "Non-Color"
buf = np.ones((crop.shape[0], crop.shape[1], 4), dtype=np.float32)
buf[:, :, :3] = crop
out.pixels.foreach_set(buf.ravel())
s = bpy.context.scene.render.image_settings
s.file_format, s.color_mode, s.color_depth, s.exr_codec = "OPEN_EXR", "RGB", "16", "ZIP"
bpy.context.scene.view_settings.view_transform = "Raw"
out.save_render(dst)
print("GOK " + json.dumps(report))

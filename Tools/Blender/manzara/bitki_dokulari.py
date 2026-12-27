"""Vegetation cards for Hafta 1-3, made here (no ready-made asset): models a spruce branch, a leaf cluster and a grass tuft
with real needles, leaves and blades, and renders each from the front with a transparent background under even light, so the
picture holds colour and self-shading but no sun direction. Never opens or saves a .blend.
blender --background --factory-startup --python bitki_dokulari.py -- <out folder> [size]"""
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index("--") + 1:]
OUT, SIZE = args[0], int(args[1]) if len(args) > 1 else 1024
os.makedirs(OUT, exist_ok=True)


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)


def material():
    m = bpy.data.materials.new("renk")
    m.use_nodes = True
    n = m.node_tree
    n.nodes.clear()
    a = n.nodes.new("ShaderNodeVertexColor")
    a.layer_name = "Col"
    d = n.nodes.new("ShaderNodeBsdfDiffuse")
    t = n.nodes.new("ShaderNodeBsdfTranslucent")
    mix = n.nodes.new("ShaderNodeMixShader")
    mix.inputs[0].default_value = 0.3
    o = n.nodes.new("ShaderNodeOutputMaterial")
    for b in (d, t):
        n.links.new(a.outputs[0], b.inputs[0])
    n.links.new(d.outputs[0], mix.inputs[1])
    n.links.new(t.outputs[0], mix.inputs[2])
    n.links.new(mix.outputs[0], o.inputs[0])
    return m


class Mesh:
    def __init__(self):
        self.v, self.f, self.c = [], [], []

    def poly(self, pts, col):
        i = len(self.v)
        self.v += [tuple(p) for p in pts]
        self.f.append(tuple(range(i, i + len(pts))))
        self.c.append(col)

    def tube(self, a, b, ra, rb, col, n=5):
        d = (b - a).normalized()
        s = d.orthogonal().normalized()
        t = d.cross(s)
        ring = lambda p, r: [p + (s * math.cos(k * 2 * math.pi / n) + t * math.sin(k * 2 * math.pi / n)) * r for k in range(n)]
        A, B = ring(a, ra), ring(b, rb)
        for k in range(n):
            self.poly([A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]], col)

    def build(self, mat):
        me = bpy.data.meshes.new("m")
        me.from_pydata(self.v, [], self.f)
        ca = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        cols = np.empty((len(me.loops), 4), dtype=np.float32)
        k = 0
        for f, c in zip(self.f, self.c):
            cols[k:k + len(f)] = (*c, 1)
            k += len(f)
        ca.data.foreach_set("color", cols.ravel())
        me.materials.append(mat)
        ob = bpy.data.objects.new("m", me)
        bpy.context.collection.objects.link(ob)


def jitter(c, a):
    k = 1 + random.uniform(-a, a)
    return tuple(max(0.0, x * k * (1 + random.uniform(-a, a) * 0.35)) for x in c)


def needles(m, a, b, length, count, col):
    d = (b - a).normalized()
    s = d.orthogonal().normalized()
    for i in range(count):
        p = a.lerp(b, (i + random.random()) / count)
        r = Matrix.Rotation(random.uniform(0, 2 * math.pi), 3, d) @ s
        n = (d * random.uniform(0.55, 1.0) + r).normalized() * length * random.uniform(0.75, 1.15)
        w = d.cross(r).normalized() * 0.0042
        tip = p + n + Vector((0, 0, -0.012))
        c = jitter(col, 0.28)
        m.poly([p - w, p + w, tip + w * 0.3, tip - w * 0.3], c)


def spruce_branch(m):
    """Branch along +X, 1 m long; side twigs in the XZ... picture plane is X (length) and Y (width)."""
    bark, green, young = (0.13, 0.085, 0.05), (0.045, 0.105, 0.032), (0.10, 0.19, 0.05)
    main = [Vector((t, 0.03 * math.sin(t * 5), 0.05 * t * (1 - t))) for t in np.linspace(0, 1, 12)]
    for a, b in zip(main, main[1:]):
        m.tube(a, b, 0.012 * (1.1 - a.x), 0.012 * (1.1 - b.x), bark)
        if a.x > 0.05:
            needles(m, a, b, 0.055, 90, green)
    for side in (-1, 1):
        x = 0.10
        while x < 0.97:
            L = (0.44 * (1 - x) ** 0.75 + 0.05) * random.uniform(0.85, 1.12) * min(1, 0.45 + x * 2.2)
            ang = math.radians(random.uniform(46, 60)) * side
            a = Vector((x, 0.03 * math.sin(x * 5), 0.05 * x * (1 - x)))
            prev, dirv = a, Vector((math.cos(ang), math.sin(ang), random.uniform(-0.12, 0.05)))
            seg = 5
            for k in range(seg):
                q = prev + dirv * (L / seg)
                m.tube(prev, q, 0.005, 0.004, bark, 4)
                t = k / (seg - 1)
                needles(m, prev, q, 0.046, int(max(14, L / seg * 1500)), tuple(g * (1 - t) + y * t for g, y in zip(green, young)))
                if k in (1, 2) and L > 0.16:
                    for s2 in (-1, 1):
                        r = Matrix.Rotation(math.radians(42) * s2, 3, "Z") @ dirv
                        needles(m, prev, prev + r * L * 0.34, 0.038, int(max(12, L * 480)), jitter(green, 0.2))
                dirv = (dirv + Vector((0.09, 0, -0.03))).normalized()
                prev = q
            x += random.uniform(0.045, 0.062)


def leaf(m, base, direction, up, size, col):
    d = direction.normalized()
    s = d.cross(up).normalized()
    n = s.cross(d)
    prof = [(0, 0.0), (0.22, 0.26), (0.5, 0.36), (0.78, 0.24), (1.0, 0.0)]
    left = [base + d * (t * size) + s * (w * size) + n * (abs(w) * size * 0.28 - t * t * size * 0.18) for t, w in prof]
    right = [base + d * (t * size) - s * (w * size) + n * (abs(w) * size * 0.28 - t * t * size * 0.18) for t, w in prof]
    mid = [base + d * (t * size) - n * (t * t * size * 0.18) for t, _ in prof]
    for k in range(4):
        m.poly([mid[k], mid[k + 1], left[k + 1], left[k]], col)
        m.poly([mid[k], right[k], right[k + 1], mid[k + 1]], tuple(c * 0.9 for c in col))


def leaf_cluster(m):
    """Roundish spray of twigs and leaves, 1 m across, centred on the origin, seen along -Z."""
    bark, dark, light = (0.12, 0.08, 0.05), (0.055, 0.115, 0.022), (0.17, 0.26, 0.055)
    for _ in range(46):
        a = random.uniform(0, 2 * math.pi)
        r = 0.44 * math.sqrt(random.uniform(0.05, 1))
        end = Vector((math.cos(a) * r, math.sin(a) * r, random.uniform(-0.22, 0.22)))
        start = end * random.uniform(0.1, 0.35)
        m.tube(start, end, 0.006, 0.003, bark, 4)
        for k in range(13):
            p = start.lerp(end, 0.25 + 0.75 * k / 12)
            d = (end - start).normalized() * 0.6 + Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-0.5, 0.6)))
            depth = min(1, max(0, (p.z + 0.25) / 0.5))
            t = min(1, max(0, depth * 0.6 + random.uniform(0, 0.5)))
            leaf(m, p, d, Vector((random.uniform(-0.6, 0.6), random.uniform(-0.6, 0.6), 1)), random.uniform(0.075, 0.115),
                 jitter(tuple(x * (1 - t) + y * t for x, y in zip(dark, light)), 0.16))


def grass(m):
    """Tuft standing on the lower edge (X width, Y up), seen along -Z."""
    for _ in range(210):
        x = random.gauss(0, 0.17)
        x = max(-0.40, min(0.40, x))
        h = random.uniform(0.4, 0.94) * (1 - abs(x) * 0.9)
        lean = random.gauss(x * 0.6, 0.16)
        z = random.uniform(-0.15, 0.15)
        w = random.uniform(0.006, 0.011)
        dry = random.random() < 0.16
        root, tip = ((0.10, 0.11, 0.035), (0.33, 0.30, 0.13)) if dry else ((0.045, 0.085, 0.018), (0.17, 0.26, 0.055))
        prev = None
        for k in range(8):
            t = k / 7
            p = Vector((x + lean * t * t, -0.5 + h * t * (1 - 0.12 * t * abs(lean) * 4), z))
            ww = w * (1 - t) ** 0.6
            if prev:
                c = jitter(tuple(a * (1 - t) + b * t for a, b in zip(root, tip)), 0.05)
                m.poly([prev[0] - Vector((prev[1], 0, 0)), prev[0] + Vector((prev[1], 0, 0)), p + Vector((ww, 0, 0)), p - Vector((ww, 0, 0))], c)
            prev = (p, ww)


def render(name, w, h, centre, ortho):
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = 24
    s.cycles.use_denoising = False
    s.cycles.max_bounces = 3
    s.render.film_transparent = True
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    s.view_settings.view_transform = "Standard"
    s.world = s.world or bpy.data.worlds.new("w")
    s.world.use_nodes = True
    bg = s.world.node_tree.nodes.get("Background") or s.world.node_tree.nodes.new("ShaderNodeBackground")
    bg.inputs[0].default_value, bg.inputs[1].default_value = (1, 1, 1, 1), 1.25
    cam = bpy.data.cameras.new("c")
    cam.type, cam.ortho_scale = "ORTHO", ortho
    co = bpy.data.objects.new("c", cam)
    co.location = centre + Vector((0, 0, 5))
    bpy.context.collection.objects.link(co)
    s.camera = co
    s.render.image_settings.file_format, s.render.image_settings.color_mode = "PNG", "RGBA"
    path = os.path.join(OUT, name + ".png")
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
    dilate(path)


def dilate(path):
    """Fills the colour of transparent pixels from their neighbours, so mipmaps get no dark fringe."""
    img = bpy.data.images.load(path)
    w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    a = a.reshape(h, w, 4)
    alpha = a[:, :, 3:4]
    col, wt = a[:, :, :3] * alpha, alpha.copy()
    out, have = np.where(alpha > 0.5, a[:, :, :3], 0), (alpha > 0.5).astype(np.float32)
    c, k = col, wt
    lv = 0
    while min(c.shape[:2]) > 1:                     # push-pull pyramid
        c = (c[0::2, 0::2] + c[1::2, 0::2] + c[0::2, 1::2] + c[1::2, 1::2])
        k = (k[0::2, 0::2] + k[1::2, 0::2] + k[0::2, 1::2] + k[1::2, 1::2])
        lv += 1
        up = np.repeat(np.repeat(np.where(k > 1e-4, c / np.maximum(k, 1e-4), 0), 2 ** lv, 0), 2 ** lv, 1)[:h, :w]
        uk = np.repeat(np.repeat((k > 1e-4).astype(np.float32), 2 ** lv, 0), 2 ** lv, 1)[:h, :w]
        out = np.where(have > 0, out, up * uk)
        have = np.maximum(have, uk)
    a[:, :, :3] = out
    img.pixels.foreach_set(a.ravel())
    img.filepath_raw, img.file_format = path, "PNG"
    img.save()
    print("BITKI", os.path.basename(path), w, h, "alpha", round(float(alpha.mean()), 3))


for name, make, w, h, centre, ortho in (
    ("Ladin_Dal", spruce_branch, SIZE, SIZE, Vector((0.5, 0, 0)), 1.04),
    ("Yaprak_Kumesi", leaf_cluster, SIZE, SIZE, Vector((0, 0, 0)), 1.12),
    ("Ot_Obegi", grass, SIZE // 2, SIZE // 2, Vector((0, 0, 0)), 1.0),
):
    random.seed(36)
    clear()
    m = Mesh()
    make(m)
    m.build(material())
    render(name, w, h, centre, ortho)

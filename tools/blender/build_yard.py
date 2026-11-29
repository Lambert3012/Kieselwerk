"""Builds the yard assets of the vertical slice (stylized "cozy construction site").

blender -b --factory-startup -P tools/blender/build_yard.py -- <repo_root> [--preview <dir>] [--only textures|models]

Output (all pivots at the bottom centre, metres, Blender Z up -> Unity Y up via FBX):
  Assets/_Game/Textures/Generated/T_Gravel_Albedo.png, T_Gravel_Normal.png   (tileable, 2 m per tile)
  Assets/_Game/Textures/Generated/T_Yard_Albedo.png,   T_Yard_Normal.png     (packed sand with grit)
  Assets/_Game/Models/Yard/*.fbx    Silo, SiteContainer, SortingTable, FloodMast, Fence, RustyTruck, WarnSign
  Assets/_Game/Models/Pebbles.fbx   16 pebble shapes (objects Pebble_00..15, ~0.25 m)
Material names are the contract with Unity (KW.EditorTools.Palette maps them to URP materials):
  Paint_Yellow, Paint_Orange, Metal_Grey, Metal_Dark, Concrete, Wood, Glass, Rust, Rubber, Light_Emissive,
  Container_Wall, Sign_Yellow, Sign_Black, Stone
"""
import math
import os
import random
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
ONLY = ARGS[ARGS.index("--only") + 1] if "--only" in ARGS else None
TEX = os.path.join(ROOT, "Assets", "_Game", "Textures", "Generated")
MOD = os.path.join(ROOT, "Assets", "_Game", "Models")
os.makedirs(TEX, exist_ok=True)
os.makedirs(os.path.join(MOD, "Yard"), exist_ok=True)


# ----------------------------------------------------------------------------------------------- textures
def save_png(path, rgb, linear=False):
    h, w = rgb.shape[:2]
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[..., :3] = np.clip(rgb, 0, 1)
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=False)
    img.colorspace_settings.name = "Non-Color" if linear else "sRGB"
    img.pixels = rgba[::-1].reshape(-1)          # Blender images start bottom-left
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    print("wrote", path)


def pebble_layer(size, cells, seed, palette, rmin=0.42, rmax=0.62, squash=0.35):
    """Tileable layer of round/elliptical pebbles (domes). Returns height (0..1, 0 = no pebble) and albedo.
    Each pebble is only evaluated in a small window around it (fast, wraps around the tile edges)."""
    rng = np.random.default_rng(seed)
    height = np.zeros((size, size), np.float32)
    second = np.zeros((size, size), np.float32)
    albedo = np.zeros((size, size, 3), np.float32)
    cols = np.array(palette, dtype=np.float32)
    cell_px = size / cells
    for gy in range(cells):
        for gx in range(cells):
            cx = (gx + 0.5 + rng.uniform(-0.45, 0.45)) * cell_px
            cy = (gy + 0.5 + rng.uniform(-0.45, 0.45)) * cell_px
            r = rng.uniform(rmin, rmax) * cell_px
            ang = rng.uniform(0, math.pi)
            sq = 1 + rng.uniform(0, squash)
            col = cols[rng.integers(0, len(cols))] * rng.uniform(0.86, 1.12)
            lift = rng.uniform(0.55, 1.0) * (0.75 + 0.25 * r / (rmax * cell_px))
            ext = int(r * sq) + 2
            xs = np.arange(int(cx) - ext, int(cx) + ext + 1)
            ys = np.arange(int(cy) - ext, int(cy) + ext + 1)
            X, Y = np.meshgrid(xs + 0.5 - cx, ys + 0.5 - cy)
            ca, sa = math.cos(ang), math.sin(ang)
            rx = (X * ca + Y * sa) / r
            ry = (-X * sa + Y * ca) * sq / r
            d2 = rx * rx + ry * ry
            dome = np.sqrt(np.clip(1 - d2, 0, 1)) * lift
            iy, ix = np.ix_(ys % size, xs % size)
            cur = height[iy, ix]
            sec = second[iy, ix]
            win = dome > cur
            height[iy, ix] = np.where(win, dome, cur)
            second[iy, ix] = np.where(win, cur, np.maximum(sec, dome))
            # subtle top highlight / rim darkening baked into the colour
            shade = (0.78 + 0.22 * np.clip(dome * 1.3, 0, 1))[..., None]
            albedo[iy, ix] = np.where(win[..., None], col * shade, albedo[iy, ix])
    # contact shadow where two pebbles meet (top and second dome nearly equal)
    contact = np.exp(-np.clip(height - second, 0, 1) * 9.0) * (second > 0)
    albedo *= (1 - 0.45 * contact)[..., None]
    return height, albedo


def voronoi_pebbles(size, cells, seed, palette, jitter=0.42, squash=0.18):
    """Compatibility wrapper used by the yard texture: pebble layer + crevice mask."""
    h, a = pebble_layer(size, cells, seed, palette, rmin=0.35, rmax=0.5)
    return h, a, (h <= 0).astype(np.float32)


def value_noise(size, freq, seed):
    rng = np.random.default_rng(seed)
    g = rng.random((freq, freq)).astype(np.float32)
    u = np.arange(size) / size * freq
    i0 = np.floor(u).astype(int)
    f = u - i0
    f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % freq
    a = g[np.ix_(i0, i0)]
    b = g[np.ix_(i0, i1)]
    c = g[np.ix_(i1, i0)]
    d = g[np.ix_(i1, i1)]
    fx = f[None, :]
    fy = f[:, None]
    return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy


def normal_from_height(h, strength):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5
    n = np.dstack([-dx * strength, dy * strength, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def build_textures():
    size = 1024
    # warm grey / beige / ochre gravel (Art Direction palette, linear-ish sRGB values)
    palette = [(0.62, 0.58, 0.52), (0.70, 0.66, 0.58), (0.55, 0.50, 0.45), (0.76, 0.70, 0.60),
               (0.66, 0.56, 0.44), (0.48, 0.45, 0.42), (0.80, 0.76, 0.68), (0.60, 0.52, 0.40)]
    # three stacked layers: grit at the bottom, small stones, big pebbles on top
    grit = np.array([0.42, 0.38, 0.33], np.float32)
    h3, a3 = pebble_layer(size, 46, 13, palette, rmin=0.45, rmax=0.7)
    h2, a2 = pebble_layer(size, 21, 12, palette, rmin=0.45, rmax=0.68)
    h1, a1 = pebble_layer(size, 9, 11, palette, rmin=0.5, rmax=0.72)
    height = np.zeros((size, size), np.float32)
    albedo = np.broadcast_to(grit, (size, size, 3)).copy()
    for h, a, base, amp, dark in ((h3, a3, 0.0, 0.25, 0.62), (h2, a2, 0.15, 0.4, 0.8), (h1, a1, 0.35, 0.65, 1.0)):
        lay = base + amp * h
        win = (h > 0) & (lay > height)
        height = np.where(win, lay, height)
        albedo = np.where(win[..., None], a * dark, albedo)
    grain = value_noise(size, 128, 3) * 0.5 + value_noise(size, 256, 4) * 0.5
    # ambient occlusion from height: low spots between pebbles get darker
    ao = 0.55 + 0.45 * np.clip(height / 0.85, 0, 1)
    albedo = albedo * (ao * (0.93 + 0.14 * grain))[..., None]
    save_png(os.path.join(TEX, "T_Gravel_Albedo.png"), albedo)
    save_png(os.path.join(TEX, "T_Gravel_Normal.png"), normal_from_height(height, 45.0), linear=True)

    # yard ground: packed sand with sparse grit
    sand = np.array([0.78, 0.69, 0.53], np.float32)
    n1 = value_noise(size, 8, 21) * 0.5 + value_noise(size, 32, 22) * 0.3 + value_noise(size, 128, 23) * 0.2
    hg, ag, cg = voronoi_pebbles(size, 40, 31, palette, jitter=0.45)
    grit_mask = (value_noise(size, 64, 33) > 0.62).astype(np.float32) * (cg < 0.5)
    yard_h = n1 * 0.4 + grit_mask * hg * 0.6
    yard_a = sand[None, None, :] * (0.86 + 0.22 * n1)[..., None]
    yard_a = yard_a * (1 - grit_mask[..., None]) + ag * 0.9 * grit_mask[..., None]
    save_png(os.path.join(TEX, "T_Yard_Albedo.png"), yard_a)
    save_png(os.path.join(TEX, "T_Yard_Normal.png"), normal_from_height(yard_h, 18.0), linear=True)


# ----------------------------------------------------------------------------------------------- modelling helpers
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return m


def finish(obj, bevel=0.02, segs=2):
    if bevel > 0:
        b = obj.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = segs
        b.limit_method = "ANGLE"
        b.angle_limit = math.radians(35)
        b.harden_normals = False
    w = obj.modifiers.new("WN", "WEIGHTED_NORMAL")
    w.keep_sharp = True
    return obj


def box(name, size, loc, material, bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.data.transform(Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
    o.data.materials.append(mat(material))
    return finish(o, bevel)


def cyl(name, r, depth, loc, material, verts=32, rot=None, bevel=0.015, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name
    if rot:
        o.data.transform(Euler(rot).to_matrix().to_4x4())
    o.data.materials.append(mat(material))
    for p in o.data.polygons:
        p.use_smooth = True
    return finish(o, bevel)


def beam(name, a, b, thick, material):
    a, b = Vector(a), Vector(b)
    d = b - a
    o = box(name, (thick, thick, d.length), (0, 0, 0), material, bevel=0.006)
    # rotate the mesh data itself, then place it (transform_apply moved the location in Blender 5.2)
    q = Vector((0, 0, 1)).rotation_difference(d.normalized())
    o.data.transform(q.to_matrix().to_4x4())
    o.location = (a + b) / 2
    return o


def join_all(name):
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.convert(target="MESH")   # applies modifiers
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    # pivot = world origin (bottom centre): the joined object inherits the first part's origin otherwise
    o.data.transform(Matrix.Translation(o.location))
    o.location = (0, 0, 0)
    return o


def export(name, sub="Yard"):
    path = os.path.join(MOD, sub, name + ".fbx") if sub else os.path.join(MOD, name + ".fbx")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if PREVIEW:
        render_preview(name)


def render_preview(name):
    scn = bpy.context.scene
    objs = [o for o in scn.objects if o.type == "MESH"]
    mn = Vector((1e9,) * 3)
    mx = Vector((-1e9,) * 3)
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w))
            mx = Vector(map(max, mx, w))
    ctr = (mn + mx) / 2
    rad = (mx - mn).length / 2
    cam = bpy.data.objects.new("PCam", bpy.data.cameras.new("PCam"))
    scn.collection.objects.link(cam)
    cam.location = ctr + Vector((1.0, -1.35, 0.75)).normalized() * rad * 2.4
    cam.rotation_euler = (ctr - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    sun = bpy.data.objects.new("PSun", bpy.data.lights.new("PSun", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    scn.collection.objects.link(sun)
    palette = {"Paint_Yellow": (0.95, 0.70, 0.05), "Paint_Orange": (0.85, 0.35, 0.08), "Metal_Grey": (0.6, 0.6, 0.6),
               "Metal_Dark": (0.18, 0.18, 0.2), "Concrete": (0.7, 0.68, 0.64), "Wood": (0.55, 0.38, 0.22),
               "Glass": (0.4, 0.55, 0.6), "Rust": (0.55, 0.28, 0.14), "Rubber": (0.08, 0.08, 0.08),
               "Light_Emissive": (1, 0.95, 0.8), "Container_Wall": (0.93, 0.74, 0.18), "Sign_Yellow": (1, 0.8, 0.1),
               "Sign_Black": (0.05, 0.05, 0.05), "Stone": (0.6, 0.56, 0.5), "Silo_White": (0.88, 0.87, 0.84)}
    for m in bpy.data.materials:
        m.use_nodes = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        c = palette.get(m.name, (0.8, 0.2, 0.8))
        bsdf.inputs["Base Color"].default_value = (*c, 1)
    world = bpy.data.worlds.new("W")
    world.color = (0.5, 0.55, 0.6)
    scn.world = world
    try:
        scn.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        try:
            scn.render.engine = "BLENDER_EEVEE"
        except TypeError:
            pass
    scn.render.resolution_x = 640
    scn.render.resolution_y = 480
    scn.render.filepath = os.path.join(PREVIEW, name + ".png")
    os.makedirs(PREVIEW, exist_ok=True)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    bpy.data.objects.remove(sun)


# ----------------------------------------------------------------------------------------------- models
def build_silo():
    reset()
    # tank: 3 m diameter, cone bottom, on four yellow legs; total height ~12 m
    cyl("Tank", 1.6, 6.0, (0, 0, 7.6), "Silo_White", verts=48, bevel=0.04)
    cyl("Cone", 1.6, 2.2, (0, 0, 3.5), "Silo_White", verts=48, r2=0.3, rot=(math.pi, 0, 0))
    cyl("Roof", 1.68, 0.5, (0, 0, 10.85), "Silo_White", verts=48, r2=0.35)
    cyl("Outlet", 0.3, 0.7, (0, 0, 2.1), "Metal_Dark", verts=20)
    for k, z in enumerate((5.2, 7.6, 10.1)):
        cyl(f"Band{k}", 1.63, 0.14, (0, 0, z), "Metal_Grey", verts=48)
    for k, z in enumerate((6.4, 8.85)):
        cyl(f"Seam{k}", 1.612, 0.035, (0, 0, z), "Metal_Grey", verts=48, bevel=0.0)   # weld seams between the strakes
    for i, (x, y) in enumerate(((1.25, 1.25), (-1.25, 1.25), (1.25, -1.25), (-1.25, -1.25))):
        box(f"Leg{i}", (0.22, 0.22, 4.6), (x, y, 2.3), "Paint_Yellow", bevel=0.02)
        box(f"Foot{i}", (0.5, 0.5, 0.25), (x, y, 0.12), "Concrete", bevel=0.03)
        box(f"BasePlate{i}", (0.38, 0.38, 0.04), (x, y, 0.27), "Metal_Dark", bevel=0.0)
        for bx, by in ((-0.13, -0.13), (0.13, -0.13), (-0.13, 0.13), (0.13, 0.13)):
            cyl("Anchor", 0.025, 0.08, (x + bx, y + by, 0.31), "Metal_Grey", verts=8, bevel=0.0)
    # filling pipe for tanker trucks: coupling at 1 m on the -y side, up the tank into the roof
    cyl("FillPipe", 0.07, 9.6, (0.6, -1.7, 5.9), "Metal_Grey", verts=12)
    cyl("FillCoupling", 0.12, 0.25, (0.6, -1.85, 1.05), "Paint_Orange", verts=12, rot=(math.pi / 2, 0, 0))
    beam("FillElbow", (0.6, -1.7, 10.7), (0.4, -1.1, 11.1), 0.12, "Metal_Grey")
    for z in (2.5, 5.0, 7.5, 10.0):
        box("PipeClamp", (0.18, 0.12, 0.06), (0.6, -1.62, z), "Metal_Dark", bevel=0.0)
    # level gauge: a vertical strip with marks
    box("Gauge", (0.08, 0.06, 4.2), (-0.7, -1.61, 7.4), "Metal_Dark", bevel=0.0)
    for k in range(8):
        box("GaugeMark", (0.14, 0.02, 0.03), (-0.7, -1.65, 5.6 + k * 0.5), "Sign_Yellow", bevel=0.0)
    # roof: dust filter, pressure valve, manhole
    cyl("Filter", 0.32, 0.7, (0.6, 0.6, 11.45), "Silo_White", verts=20)
    cyl("FilterCap", 0.38, 0.1, (0.6, 0.6, 11.85), "Metal_Grey", verts=20)
    cyl("Valve", 0.14, 0.3, (-0.6, 0.5, 11.3), "Paint_Orange", verts=12)
    cyl("Manhole", 0.35, 0.08, (-0.2, -0.6, 11.12), "Metal_Grey", verts=20)
    box("ManholeHandle", (0.3, 0.04, 0.04), (-0.2, -0.6, 11.2), "Metal_Dark", bevel=0.0)
    # name plate
    box("NamePlate", (0.04, 1.3, 0.5), (-1.64, 0, 8.6), "Sign_Yellow", bevel=0.01)
    for z in (1.4, 3.2):
        for a, b in (((1.25, 1.25), (-1.25, 1.25)), ((1.25, -1.25), (-1.25, -1.25)),
                     ((1.25, 1.25), (1.25, -1.25)), ((-1.25, 1.25), (-1.25, -1.25))):
            beam("Brace", (a[0], a[1], z), (b[0], b[1], z), 0.12, "Paint_Yellow")
    # cross braces
    beam("X1", (1.25, 1.25, 0.3), (-1.25, 1.25, 3.2), 0.08, "Paint_Yellow")
    beam("X2", (-1.25, -1.25, 0.3), (1.25, -1.25, 3.2), 0.08, "Paint_Yellow")
    # ladder with cage on the +x side
    for s in (-0.25, 0.25):
        box("Rail", (0.06, 0.06, 10.4), (1.85, s, 5.6), "Paint_Yellow", bevel=0.01)
    for z in np.arange(0.8, 10.8, 0.35):
        box("Rung", (0.04, 0.5, 0.04), (1.85, 0, z), "Metal_Grey", bevel=0.0)
    for z in np.arange(3.0, 10.6, 1.2):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.42, minor_radius=0.025, location=(2.05, 0, z))
        o = bpy.context.active_object
        o.data.materials.append(mat("Paint_Yellow"))
    # vertical straps of the ladder cage
    for a in (0.0, 1.2, -1.2):
        beam("CageStrap", (2.05 + 0.42 * math.cos(a), 0.42 * math.sin(a), 3.0), (2.05 + 0.42 * math.cos(a), 0.42 * math.sin(a), 10.2), 0.03, "Paint_Yellow")
    # roof railing
    bpy.ops.mesh.primitive_torus_add(major_radius=1.55, minor_radius=0.035, location=(0, 0, 12.0))
    bpy.context.active_object.data.materials.append(mat("Paint_Yellow"))
    for k in range(10):
        a = k / 10 * math.tau
        box("Post", (0.05, 0.05, 1.0), (1.55 * math.cos(a), 1.55 * math.sin(a), 11.5), "Paint_Yellow", bevel=0.0)
    # intake funnel on the -x side (where the player dumps the bucket) - a chute down to 1.3 m
    box("Chute", (1.2, 1.0, 0.12), (-2.1, 0, 1.3), "Metal_Grey", bevel=0.02)
    for s in (-0.5, 0.5):
        box("ChuteSide", (1.2, 0.08, 0.35), (-2.1, s, 1.45), "Metal_Grey", bevel=0.01)
    box("ChutePost", (0.12, 0.12, 1.25), (-2.6, 0, 0.62), "Paint_Yellow", bevel=0.01)
    # warning stripe plate
    box("Plate", (0.04, 1.2, 0.5), (-1.62, 0, 7.6), "Paint_Orange", bevel=0.01)
    join_all("Silo")
    # climbable ladder (read by the game: stand point at the foot, top of the climb, exit onto the roof)
    marker("Ladder_Bottom", (2.3, 0, 0.05))
    marker("Ladder_Top", (2.3, 0, 10.9))
    marker("Ladder_Exit", (0.7, 0, 11.25))
    export("Silo")


def marker(name, loc):
    """Empty exported with the model: the game reads it by name (ladders, interaction points)."""
    e = bpy.data.objects.new(name, None)
    e.location = loc
    bpy.context.scene.collection.objects.link(e)
    return e


def build_container():
    reset()
    L, W, H = 6.0, 2.45, 2.6
    box("Body", (L, W, H), (0, 0, H / 2 + 0.15), "Container_Wall", bevel=0.05)
    fy = -W / 2          # front face (windows, door)
    win_x = (-1.7, 0.6)
    door_x = 2.05
    # corrugation: rounded ribs on all four walls, left out where windows and the door sit
    def free_front(x):
        return all(abs(x - wx) > 0.72 for wx in win_x) and abs(x - door_x) > 0.62
    for x in np.arange(-L / 2 + 0.3, L / 2 - 0.2, 0.28):
        box("RibB", (0.14, 0.06, H - 0.36), (x, W / 2 + 0.03, H / 2 + 0.15), "Container_Wall", bevel=0.025)
        if free_front(x):
            box("RibF", (0.14, 0.06, H - 0.36), (x, fy - 0.03, H / 2 + 0.15), "Container_Wall", bevel=0.025)
    for y in np.arange(-W / 2 + 0.3, W / 2 - 0.2, 0.28):
        for sx in (-1, 1):
            box("RibE", (0.06, 0.14, H - 0.36), (sx * (L / 2 + 0.03), y, H / 2 + 0.15), "Container_Wall", bevel=0.025)
    # frame: top/bottom rails, corner posts with castings, fork pockets
    box("Frame_Top", (L + 0.12, W + 0.12, 0.18), (0, 0, H + 0.12), "Metal_Dark", bevel=0.02)
    box("Frame_Bot", (L + 0.12, W + 0.12, 0.22), (0, 0, 0.11), "Metal_Dark", bevel=0.02)
    for x in (-L / 2, L / 2):
        for y in (-W / 2, W / 2):
            box("Corner", (0.2, 0.2, H + 0.22), (x, y, H / 2 + 0.11), "Metal_Dark", bevel=0.02)
            for z in (0.12, H + 0.12):
                box("Casting", (0.24, 0.24, 0.2), (x, y, z), "Metal_Grey", bevel=0.02)
                box("CastingHole", (0.1, 0.26, 0.07), (x, y, z), "Sign_Black", bevel=0.0)
    for x in (-1.2, 1.2):
        for sy in (-1, 1):
            box("ForkPocket", (0.4, 0.04, 0.12), (x, sy * (W / 2 + 0.07), 0.11), "Sign_Black", bevel=0.0)
    # windows: frame, glass, mullion, sill, roller shutter box and a security grille
    for x in win_x:
        box("WinFrame", (1.3, 0.1, 0.98), (x, fy - 0.03, 1.72), "Metal_Dark", bevel=0.02)
        box("Win", (1.12, 0.06, 0.8), (x, fy - 0.06, 1.72), "Glass", bevel=0.0)
        box("Mullion", (0.05, 0.08, 0.8), (x, fy - 0.07, 1.72), "Metal_Dark", bevel=0.0)
        box("Sill", (1.42, 0.2, 0.05), (x, fy - 0.1, 1.2), "Metal_Grey", bevel=0.01)
        box("Shutter", (1.38, 0.22, 0.22), (x, fy - 0.1, 2.32), "Metal_Grey", bevel=0.03)
        for bx in np.linspace(x - 0.5, x + 0.5, 6):
            box("Bar", (0.025, 0.025, 0.86), (bx, fy - 0.16, 1.72), "Metal_Grey", bevel=0.0)
        for bz in (1.42, 2.02):
            box("BarH", (1.1, 0.025, 0.025), (x, fy - 0.16, bz), "Metal_Grey", bevel=0.0)
    # door: frame, leaf, small window, louvres, lever, kick plate, lamp above
    box("DoorFrame", (1.12, 0.1, 2.2), (door_x, fy - 0.03, 1.27), "Metal_Dark", bevel=0.02)
    box("DoorRecess", (0.94, 0.02, 2.02), (door_x, fy - 0.005, 1.2), "Sign_Black", bevel=0.0)   # dark opening behind the leaf
    box("LampHousing", (0.32, 0.18, 0.16), (door_x, fy - 0.14, 2.5), "Metal_Dark", bevel=0.02)
    box("Lamp", (0.26, 0.04, 0.08), (door_x, fy - 0.24, 2.46), "Light_Emissive", bevel=0.0)
    box("Canopy", (1.5, 0.55, 0.06), (door_x, fy - 0.28, 2.66), "Metal_Grey", bevel=0.01)
    # steel stairs with a landing and handrails
    box("Landing", (1.5, 0.95, 0.08), (door_x, fy - 0.6, 0.3), "Metal_Grey", bevel=0.01)
    box("Tread", (1.5, 0.32, 0.06), (door_x, fy - 1.22, 0.15), "Metal_Grey", bevel=0.01)
    for sx in (-1, 1):
        x = door_x + sx * 0.72
        box("Stringer", (0.05, 1.3, 0.16), (x, fy - 0.8, 0.2), "Metal_Dark", bevel=0.0)
        for py in (fy - 0.2, fy - 1.0, fy - 1.35):
            box("RailPost", (0.04, 0.04, 0.95), (x, py, 0.3 + 0.47 if py > fy - 1.1 else 0.15 + 0.47), "Paint_Yellow", bevel=0.0)
        beam("HandRail", (x, fy - 0.2, 1.25), (x, fy - 1.35, 1.1), 0.045, "Paint_Yellow")
    # name plate with letters over the windows
    box("SignPlate", (2.3, 0.05, 0.42), (-0.55, fy - 0.08, 2.55), "Toilet_White", bevel=0.01)
    sign_text("BÜRO", (-0.55, fy - 0.12, 2.55), 0.3, -1, "Sign_Black")
    # gutter + downpipe on the front, AC unit on the end wall, electrics on the back
    cyl("Gutter", 0.07, L + 0.1, (0, fy - 0.12, H + 0.08), "Metal_Grey", verts=12, rot=(0, math.pi / 2, 0))
    cyl("Downpipe", 0.05, H, (-L / 2 + 0.35, fy - 0.14, H / 2 + 0.1), "Metal_Grey", verts=10)
    box("AC", (0.32, 0.9, 0.62), (L / 2 + 0.22, 0.35, 1.7), "Toilet_White", bevel=0.03)
    cyl("ACFan", 0.24, 0.04, (L / 2 + 0.39, 0.35, 1.7), "Metal_Dark", verts=24, rot=(0, math.pi / 2, 0))
    beam("ACPipe", (L / 2 + 0.1, 0.75, 1.5), (L / 2 + 0.1, 0.75, 0.3), 0.04, "Metal_Grey")
    box("Electrics", (0.5, 0.16, 0.7), (-1.5, W / 2 + 0.12, 1.45), "Metal_Grey", bevel=0.02)
    box("ElectricsWarn", (0.18, 0.02, 0.16), (-1.5, W / 2 + 0.21, 1.6), "Sign_Yellow", bevel=0.0)
    beam("Conduit", (-1.5, W / 2 + 0.12, 1.1), (-1.5, W / 2 + 0.12, 0.2), 0.05, "Metal_Dark")
    # roof: vent, antenna, roof edge
    cyl("Vent", 0.18, 0.3, (-2, 0.4, H + 0.35), "Metal_Grey", verts=16)
    cyl("VentCap", 0.26, 0.06, (-2, 0.4, H + 0.52), "Metal_Grey", verts=16)
    beam("Antenna", (2.4, 0.8, H + 0.2), (2.4, 0.8, H + 1.4), 0.025, "Metal_Dark")
    join_all("SiteContainer")
    # the door leaf is its own object, pivot on the hinge (+x edge): the game swings it open (E at the office)
    body = bpy.context.scene.objects["SiteContainer"]
    leaf = [
        box("Door", (0.94, 0.08, 2.02), (door_x, fy - 0.06, 1.2), "Paint_Orange", bevel=0.02),
        box("DoorWin", (0.38, 0.04, 0.48), (door_x, fy - 0.1, 1.75), "Glass", bevel=0.0),
        box("Lever", (0.2, 0.05, 0.04), (door_x - 0.3, fy - 0.13, 1.15), "Metal_Grey", bevel=0.0),
        box("LockPlate", (0.08, 0.03, 0.22), (door_x - 0.36, fy - 0.11, 1.12), "Metal_Grey", bevel=0.0),
        box("KickPlate", (0.9, 0.03, 0.22), (door_x, fy - 0.1, 0.32), "Metal_Grey", bevel=0.0),
    ] + [box("Louvre", (0.5, 0.04, 0.03), (door_x, fy - 0.1, 0.42 + k * 0.08), "Metal_Dark", bevel=0.0) for k in range(5)]
    bpy.ops.object.select_all(action="DESELECT")
    for o in leaf:
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.convert(target="MESH")
    for o in leaf:
        o.select_set(True)
    bpy.context.view_layer.objects.active = leaf[0]
    bpy.ops.object.join()
    door = bpy.context.active_object
    door.name = "Door"
    door.data.transform(door.matrix_world)
    door.matrix_world = Matrix.Identity(4)
    hinge = Vector((door_x + 0.47, fy - 0.06, 0.0))
    door.data.transform(Matrix.Translation(-hinge))
    door.location = hinge
    door.parent = body
    export("SiteContainer")


def build_sorting_table():
    reset()
    box("Top", (2.2, 1.1, 0.08), (0, 0, 0.92), "Metal_Grey", bevel=0.015)
    for s in (-1, 1):
        box("Lip", (2.2, 0.05, 0.12), (0, s * 0.55, 1.0), "Paint_Yellow", bevel=0.01)
    for x in (-1.0, 1.0):
        for y in (-0.48, 0.48):
            box("Leg", (0.07, 0.07, 0.9), (x, y, 0.45), "Paint_Yellow", bevel=0.01)
    # three sorting crates under/next to the table
    for k, x in enumerate((-0.7, 0.0, 0.7)):
        box(f"Crate{k}", (0.55, 0.45, 0.32), (x, 0.0, 0.18), ("Paint_Orange", "Wood", "Metal_Dark")[k], bevel=0.03)
    # a sieve frame leaning on the table
    box("Sieve", (0.9, 0.05, 0.6), (1.35, -0.3, 0.45), "Wood", bevel=0.01)
    join_all("SortingTable")
    export("SortingTable")


def build_flood_mast():
    reset()
    cyl("Pole", 0.12, 9.0, (0, 0, 4.5), "Metal_Grey", verts=16, r2=0.08)
    box("Base", (0.7, 0.7, 0.4), (0, 0, 0.2), "Concrete", bevel=0.04)
    box("Arm", (1.6, 0.12, 0.12), (0, 0, 9.0), "Metal_Dark", bevel=0.01)
    for x in (-0.6, 0.6):
        box("Lamp", (0.55, 0.35, 0.25), (x, -0.12, 8.85), "Metal_Dark", bevel=0.03)
        box("LampGlass", (0.45, 0.05, 0.17), (x, -0.31, 8.85), "Light_Emissive", bevel=0.0)
    box("Cabinet", (0.3, 0.2, 0.5), (0, 0.18, 1.3), "Metal_Grey", bevel=0.02)
    join_all("FloodMast")
    export("FloodMast")


def build_fence():
    reset()
    # 3 m mesh fence panel on two concrete feet
    for x in (-1.5, 1.5):
        box("Foot", (0.25, 0.6, 0.15), (x, 0, 0.075), "Concrete", bevel=0.02)
        cyl("Post", 0.03, 2.0, (x, 0, 1.1), "Metal_Grey", verts=10)
    for z in (0.2, 2.05):
        cyl("Bar", 0.02, 3.0, (0, 0, z), "Metal_Grey", verts=8, rot=(0, math.pi / 2, 0))
    for x in np.arange(-1.45, 1.5, 0.15):
        box("Wire", (0.008, 0.008, 1.85), (x, 0, 1.125), "Metal_Grey", bevel=0.0)
    for z in np.arange(0.3, 2.0, 0.2):
        box("WireH", (3.0, 0.008, 0.008), (0, 0, z), "Metal_Grey", bevel=0.0)
    join_all("Fence")
    export("Fence")


def build_truck():
    reset()
    # old rusty tipper truck, half-buried at the mountain foot (front towards -y)
    box("Chassis", (1.6, 6.0, 0.35), (0, 0, 0.75), "Metal_Dark", bevel=0.03)
    box("Cab", (2.2, 1.9, 1.7), (0, -2.0, 1.85), "Rust", bevel=0.12)
    box("CabRoof", (2.1, 1.7, 0.25), (0, -1.95, 2.8), "Rust", bevel=0.1)
    box("Hood", (2.0, 1.2, 0.9), (0, -3.4, 1.35), "Rust", bevel=0.15)
    box("Grill", (1.5, 0.06, 0.6), (0, -4.02, 1.3), "Metal_Dark", bevel=0.01)
    box("Windshield", (1.8, 0.06, 0.7), (0, -2.96, 2.25), "Glass", bevel=0.01)
    for x in (-0.7, 0.7):
        cyl("Headlight", 0.14, 0.08, (x, -4.05, 1.3), "Metal_Grey", verts=16, rot=(math.pi / 2, 0, 0))
    box("Bed", (2.4, 3.8, 1.2), (0, 1.0, 1.55), "Paint_Orange", bevel=0.06)
    box("BedInner", (2.1, 3.5, 1.0), (0, 1.0, 1.75), "Rust", bevel=0.02)
    for y in (-2.9, 1.0, 2.3):
        for x in (-1.0, 1.0):
            cyl("Wheel", 0.55, 0.4, (x, y, 0.55), "Rubber", verts=24, rot=(0, math.pi / 2, 0))
            cyl("Hub", 0.25, 0.42, (x, y, 0.55), "Metal_Grey", verts=12, rot=(0, math.pi / 2, 0))
    box("Bumper", (2.3, 0.2, 0.25), (0, -4.1, 0.85), "Metal_Grey", bevel=0.03)
    join_all("RustyTruck")
    export("RustyTruck")


def build_sign():
    reset()
    box("Post", (0.08, 0.08, 1.6), (0, 0, 0.8), "Metal_Grey", bevel=0.01)
    box("Board", (1.2, 0.05, 0.8), (0, -0.05, 1.6), "Sign_Yellow", bevel=0.02)
    box("Border", (1.25, 0.04, 0.85), (0, -0.02, 1.6), "Sign_Black", bevel=0.01)
    join_all("WarnSign")
    export("WarnSign")


def build_pebbles(subdiv=3, name="Pebbles", prefix="Pebble"):
    """16 pebble shapes. subdiv 3 = 320 triangles (close up), subdiv 2 = 80 triangles (same shapes, far stone bed)."""
    reset()
    rng = random.Random(5)
    for k in range(16):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=0.12, location=(k * 0.4, 0, 0))
        o = bpy.context.active_object
        o.name = f"{prefix}_{k:02d}"
        sx, sy, sz = rng.uniform(0.9, 1.35), rng.uniform(0.75, 1.1), rng.uniform(0.45, 0.8)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = Vector((rng.random() * 10, rng.random() * 10, rng.random() * 10))
        for v in bm.verts:
            p = v.co.copy()
            n = math.sin(p.x * 23 + seed.x) * math.sin(p.y * 19 + seed.y) * math.sin(p.z * 17 + seed.z)
            v.co = Vector((p.x * sx, p.y * sy, p.z * sz)) * (1 + 0.1 * n)
            v.co.z += 0.12 * sz          # pivot near the bottom
        bm.to_mesh(o.data)
        bm.free()
        for p in o.data.polygons:
            p.use_smooth = True
        o.data.materials.append(mat("Stone"))
        o.location = (0, 0, 0)
    export(name, sub=None)


def build_rocks():
    """12 loose stones that break free from the heap: 7 worn cobbles and 5 split chunks.
    Convex hulls of random points in a flat ellipsoid (height 0.3-0.55 of the length) with a flat base: they slide
    and tip over instead of rolling like balls, and the hull is exactly what Unity's convex collider uses.
    Pivot at the centre of mass (rigidbodies)."""
    reset()
    rng = random.Random(17)
    for k in range(12):
        split = k >= 7
        sx, sy = rng.uniform(0.13, 0.17), rng.uniform(0.09, 0.12)
        sz = sx * (rng.uniform(0.3, 0.42) if not split else rng.uniform(0.45, 0.6))
        base = -sz * rng.uniform(0.45, 0.7)            # flat underside
        n = 70 if not split else 16
        bm = bmesh.new()
        for _ in range(n):
            # points on the ellipsoid surface (cobbles) or anywhere near it (chunks: big random facets)
            d = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
            r = 1.0 if not split else rng.uniform(0.8, 1.0)
            p = Vector((d.x * sx, d.y * sy, d.z * sz)) * r
            p.z = max(p.z, base)
            bm.verts.new(p)
        bmesh.ops.convex_hull(bm, input=bm.verts[:])
        bmesh.ops.dissolve_degenerate(bm, dist=0.002, edges=bm.edges[:])
        # chamfer the broken edges a little so they catch the light
        if split:
            sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(35)]
            bmesh.ops.bevel(bm, geom=sharp, offset=0.004, segments=1, affect="EDGES", profile=0.5)
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        c = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
        for v in bm.verts:
            v.co -= c
        me = bpy.data.meshes.new(f"Rock_{k:02d}")
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(f"Rock_{k:02d}", me)
        bpy.context.scene.collection.objects.link(o)
        # worn cobbles smooth, broken faces sharp
        for f in me.polygons:
            f.use_smooth = not split
        me.materials.append(mat("Stone"))
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = bpy.data.objects["Rock_00"]
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    except Exception as ex:
        print("smooth by angle:", ex)
    export("Rocks", sub=None)


def sign_text(text, loc, size, facing, material):
    """Extruded lettering standing on the xz plane; facing -1 = readable from -y, +1 from +y."""
    bpy.ops.object.text_add(location=(0, 0, 0))
    t = bpy.context.active_object
    t.data.body = text
    t.data.size = size
    t.data.extrude = 0.008
    t.data.align_x = "CENTER"
    t.data.align_y = "CENTER"
    bpy.ops.object.convert(target="MESH")
    o = bpy.context.active_object
    o.name = "Letters"
    # text lies in xy facing +z: stand it up so it faces -y, mirror for the back side
    m = Matrix.Rotation(math.pi / 2, 4, "X")
    if facing > 0:
        m = Matrix.Rotation(math.pi, 4, "Z") @ m
    o.data.transform(m)
    o.location = loc
    o.data.materials.clear()
    o.data.materials.append(mat(material))
    return o


def build_props():
    """Small set dressing for a dense yard. Each prop its own FBX in Models/Yard/Props."""

    def done(name):
        join_all(name)
        export(name, sub=os.path.join("Yard", "Props"))

    reset()  # barrel
    cyl("Body", 0.3, 0.88, (0, 0, 0.44), "Barrel_Blue", verts=24, bevel=0.02)
    for z in (0.22, 0.66):
        cyl("Hoop", 0.31, 0.04, (0, 0, z), "Metal_Dark", verts=24)
    cyl("Lid", 0.29, 0.02, (0, 0, 0.885), "Metal_Dark", verts=24)
    done("Barrel")

    reset()  # euro pallet
    for x in (-0.55, 0.0, 0.55):
        box("Foot", (0.1, 1.0, 0.1), (x, 0, 0.05), "Wood", bevel=0.004)
    for x in np.linspace(-0.54, 0.54, 5):
        box("Board", (0.12, 1.0, 0.025), (x, 0, 0.115), "Wood", bevel=0.003)
    done("Pallet")

    reset()  # stack of old tyres
    for k in range(4):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.42, minor_radius=0.16, location=(0.03 * (k % 2), 0, 0.16 + k * 0.3))
        o = bpy.context.active_object
        o.data.materials.append(mat("Rubber"))
        for p in o.data.polygons:
            p.use_smooth = True
    done("TyreStack")

    reset()  # portable toilet
    box("Cabin", (1.1, 1.1, 2.2), (0, 0, 1.12), "Toilet_Blue", bevel=0.05)
    box("Roof", (1.2, 1.2, 0.1), (0, 0, 2.27), "Toilet_White", bevel=0.04)
    box("Door", (0.8, 0.04, 1.8), (0, -0.56, 1.05), "Toilet_White", bevel=0.02)
    box("Vent", (0.3, 0.04, 0.12), (0, -0.58, 1.9), "Metal_Dark", bevel=0.0)
    box("Base", (1.2, 1.2, 0.08), (0, 0, 0.04), "Toilet_White", bevel=0.02)
    done("Toilet")

    reset()  # traffic cone
    cyl("Cone", 0.16, 0.7, (0, 0, 0.38), "Paint_Orange", verts=20, r2=0.03, bevel=0.0)
    cyl("Band", 0.115, 0.1, (0, 0, 0.42), "Toilet_White", verts=20, r2=0.095, bevel=0.0)
    box("Base", (0.42, 0.42, 0.04), (0, 0, 0.02), "Rubber", bevel=0.01)
    done("Cone")

    reset()  # wheelbarrow
    box("Tray", (0.62, 0.9, 0.3), (0, 0.05, 0.55), "Barrel_Green", bevel=0.08)
    cyl("Wheel", 0.2, 0.09, (0, -0.55, 0.2), "Rubber", verts=20, rot=(0, math.pi / 2, 0))
    for s in (-0.25, 0.25):
        beam("Arm", (s * 0.6, -0.5, 0.25), (s, 0.95, 0.55), 0.04, "Metal_Grey")
        beam("Leg", (s * 0.8, 0.35, 0.42), (s * 0.8, 0.45, 0.0), 0.035, "Metal_Grey")
    done("Wheelbarrow")

    reset()  # sand bags pile
    for k, (x, z) in enumerate([(-0.4, 0.1), (0.15, 0.1), (0.7, 0.1), (-0.12, 0.3), (0.42, 0.3)]):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.3, location=(0, 0, 0))
        o = bpy.context.active_object
        o.data.transform(Matrix.Diagonal((1, 0.65, 0.33, 1)))
        o.location = (x, 0.03 * (k % 2), z)
        o.data.materials.append(mat("Burlap"))
        for p in o.data.polygons:
            p.use_smooth = True
    done("SandBags")

    reset()  # works sign at the gate
    for x in (-1.6, 1.6):
        box("Post", (0.14, 0.14, 3.0), (x, 0, 1.5), "Metal_Dark", bevel=0.01)
    box("Board", (3.6, 0.08, 1.0), (0, 0, 2.6), "Paint_Yellow", bevel=0.03)
    box("Frame", (3.7, 0.06, 0.06), (0, 0, 3.12), "Sign_Black", bevel=0.0)
    box("Stripe", (3.6, 0.09, 0.12), (0, 0, 2.08), "Sign_Black", bevel=0.0)
    for side in (-1, 1):   # lettering on both faces of the board
        sign_text("KIESWERK", (0, side * 0.045, 2.78), 0.42, side, "Sign_Black")
        sign_text("KIES  ·  SAND  ·  SPLITT", (0, side * 0.045, 2.38), 0.16, side, "Sign_Black")
    done("GateSign")

    reset()  # wheel loader: drivable in the game, arms + bucket as their own child "Arms"
    build_wheel_loader()
    arms = split_loader_arms()
    join_all("WheelLoader")
    bpy.context.scene.collection.objects.link(arms)
    arms.parent = bpy.context.scene.objects["WheelLoader"]
    export("WheelLoader", sub=os.path.join("Yard", "Props"))



def prism(name, pts, x0, x1, material, bevel=0.02):
    """Extrudes a closed (y, z) profile from x0 to x1 (bucket, fenders, hood shapes)."""
    import bmesh
    bm = bmesh.new()
    a = [bm.verts.new((x0, y, z)) for y, z in pts]
    b = [bm.verts.new((x1, y, z)) for y, z in pts]
    n = len(pts)
    bm.faces.new(a[::-1])
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(mat(material))
    return finish(o, bevel)


def arc_profile(r_in, r_out, a0, a1, cy, cz, steps=14):
    """Closed (y, z) profile of a thick arc around (cy, cz): fenders over the tyres."""
    outer = [(cy + r_out * math.cos(a0 + (a1 - a0) * i / steps), cz + r_out * math.sin(a0 + (a1 - a0) * i / steps)) for i in range(steps + 1)]
    inner = [(cy + r_in * math.cos(a0 + (a1 - a0) * i / steps), cz + r_in * math.sin(a0 + (a1 - a0) * i / steps)) for i in range(steps + 1)]
    return outer + inner[::-1]


def build_wheel_loader():
    """Parked wheel loader, about 7.5 m long, bucket towards -y. Detailed enough to be looked at from 2 m."""
    Y, D, G = "Paint_Yellow", "Metal_Dark", "Metal_Grey"
    R_T, W_T = 0.82, 0.62
    axles = (-1.05, 1.75)
    # tyres: carcass, chevron lugs, rim dish, hub, bolts, curved fender
    for ay in axles:
        for side in (-1, 1):
            x = side * 1.12
            cyl("Tyre", R_T, W_T, (x, ay, R_T), "Rubber", verts=40, rot=(0, math.pi / 2, 0), bevel=0.09)
            for k in range(22):
                a = k / 22 * math.tau
                for half in (-1, 1):
                    lug = box("Lug", (W_T * 0.42, 0.16, 0.09), (0, 0, 0), "Rubber", bevel=0.02)
                    m = Matrix.Translation((x + half * W_T * 0.22, ay + math.cos(a) * (R_T + 0.02), R_T + math.sin(a) * (R_T + 0.02)))
                    m = m @ Matrix.Rotation(-a + math.pi / 2, 4, "X") @ Matrix.Rotation(half * 0.35, 4, "Z")
                    lug.data.transform(m)
            cyl("Rim", 0.5, W_T + 0.02, (x, ay, R_T), Y, verts=28, rot=(0, math.pi / 2, 0), bevel=0.02)
            cyl("Dish", 0.36, 0.08, (x + side * (W_T / 2 + 0.01), ay, R_T), Y, verts=24, rot=(0, math.pi / 2, 0), bevel=0.02)
            cyl("Hub", 0.15, 0.16, (x + side * (W_T / 2 + 0.06), ay, R_T), D, verts=16, rot=(0, math.pi / 2, 0), bevel=0.02)
            for k in range(8):
                a = k / 8 * math.tau
                cyl("Bolt", 0.03, 0.05, (x + side * (W_T / 2 + 0.07), ay + math.cos(a) * 0.24, R_T + math.sin(a) * 0.24), G,
                    verts=8, rot=(0, math.pi / 2, 0), bevel=0.0)
            prism("Fender", arc_profile(R_T + 0.12, R_T + 0.2, math.radians(15), math.radians(165), ay, R_T),
                  x - 0.36, x + 0.36, Y, bevel=0.015)
    # rear frame: engine hood, grille, side vents, counterweight, lights, steps
    prism("RearFrame", [(0.35, 0.55), (3.05, 0.55), (3.15, 1.0), (3.05, 1.45), (0.35, 1.45)], -0.95, 0.95, Y, bevel=0.05)
    prism("Hood", [(0.55, 1.45), (2.95, 1.45), (2.9, 2.25), (2.6, 2.42), (0.6, 2.42)], -0.78, 0.78, Y, bevel=0.07)
    for k in range(7):
        box("Grille", (1.25, 0.04, 0.05), (0, 2.93, 1.6 + k * 0.1), D, bevel=0.0)
    for side in (-1, 1):
        for k in range(5):
            box("Vent", (0.03, 0.5, 0.045), (side * 0.785, 2.1, 1.65 + k * 0.12), D, bevel=0.0)
    prism("Counterweight", [(2.9, 0.4), (3.35, 0.45), (3.45, 0.9), (3.35, 1.35), (2.95, 1.4)], -1.0, 1.0, Y, bevel=0.1)
    for side in (-1, 1):
        box("TailLight", (0.18, 0.05, 0.12), (side * 0.72, 3.44, 1.2), "Paint_Orange", bevel=0.01)
        box("Step", (0.4, 0.22, 0.04), (side * 1.0, 0.6, 0.72), D, bevel=0.0)
        box("Step", (0.4, 0.22, 0.04), (side * 1.0, 0.6, 1.1), D, bevel=0.0)
    cyl("Exhaust", 0.07, 0.75, (0.45, 2.35, 2.75), D, verts=14, bevel=0.0)
    cyl("ExhaustCap", 0.085, 0.06, (0.45, 2.35, 3.14), G, verts=14, bevel=0.0)
    cyl("AirIntake", 0.12, 0.45, (-0.45, 2.2, 2.62), G, verts=16, bevel=0.01)
    # cab: frame, glass, roof with work lights, handrail
    prism("CabBase", [(-0.15, 1.45), (1.35, 1.45), (1.35, 1.7), (-0.15, 1.7)], -0.7, 0.7, Y, bevel=0.03)
    for x in (-0.68, 0.68):
        for y in (-0.12, 1.32):
            box("Pillar", (0.07, 0.07, 1.42), (x, y, 2.42), D, bevel=0.01)
    box("GlassFront", (1.3, 0.03, 1.3), (0, -0.13, 2.4), "Glass", bevel=0.0)
    box("GlassBack", (1.3, 0.03, 1.2), (0, 1.33, 2.4), "Glass", bevel=0.0)
    for x in (-0.69, 0.69):
        box("GlassSide", (0.03, 1.4, 1.3), (x, 0.6, 2.4), "Glass", bevel=0.0)
    box("DoorBar", (0.04, 1.36, 0.05), (-0.71, 0.6, 2.2), D, bevel=0.0)
    box("Roof", (1.62, 1.75, 0.12), (0, 0.6, 3.18), Y, bevel=0.04)
    box("RoofTop", (1.3, 1.35, 0.08), (0, 0.6, 3.28), G, bevel=0.03)
    for x in (-0.6, 0.6):
        for y in (-0.22, 1.42):
            cyl("WorkLight", 0.07, 0.08, (x, y, 3.3), "Light_Emissive", verts=12, rot=(math.pi / 2, 0, 0), bevel=0.0)
    cyl("Beacon", 0.09, 0.14, (0.5, 1.2, 3.4), "Paint_Orange", verts=14)
    beam("Handrail", (-0.95, 0.2, 1.8), (-0.95, 1.4, 1.8), 0.04, D)
    beam("HandrailPost", (-0.95, 0.2, 1.45), (-0.95, 0.2, 1.8), 0.04, D)
    beam("HandrailPost", (-0.95, 1.4, 1.45), (-0.95, 1.4, 1.8), 0.04, D)
    # articulation joint + front frame
    cyl("Joint", 0.22, 0.9, (0, 0.05, 1.0), D, verts=20, bevel=0.02)
    prism("FrontFrame", [(-1.75, 0.6), (0.1, 0.6), (0.1, 1.3), (-1.6, 1.35)], -0.55, 0.55, Y, bevel=0.05)
    # lift arms (two segments), lift + tilt cylinders, z-bar
    for side in (-1, 1):
        x = side * 0.52
        beam("ArmA", (x, -0.4, 1.55), (x, -2.0, 1.85), 0.2, Y)
        beam("ArmB", (x, -2.0, 1.85), (x, -3.05, 0.85), 0.2, Y)
        beam("LiftCyl", (x * 1.2, -0.7, 0.95), (x * 1.2, -1.85, 1.6), 0.16, Y)
        beam("LiftRod", (x * 1.2, -1.75, 1.55), (x * 1.2, -2.2, 1.78), 0.07, G)
    beam("TiltCyl", (0, -0.6, 1.75), (0, -1.9, 2.15), 0.17, Y)
    beam("TiltRod", (0, -1.8, 2.12), (0, -2.35, 2.25), 0.07, G)
    beam("ZBar", (0, -2.35, 2.25), (0, -2.95, 1.15), 0.18, Y)
    cyl("Pivot", 0.1, 1.4, (0, -2.0, 1.85), G, verts=12, rot=(0, math.pi / 2, 0), bevel=0.0)
    # bucket: curved shell, side plates, cutting edge, teeth
    W_B = 2.7
    shell = [(-3.0, 0.12), (-3.55, 0.08), (-3.9, 0.1), (-3.92, 0.16), (-3.58, 0.17), (-3.12, 0.22), (-2.98, 0.45),
             (-3.0, 0.95), (-3.12, 1.25), (-3.05, 1.3), (-2.88, 1.0), (-2.86, 0.4)]
    prism("Bucket", shell, -W_B / 2, W_B / 2, D, bevel=0.02)
    for side in (-1, 1):
        prism("BucketSide", [(-3.92, 0.1), (-3.0, 0.1), (-2.9, 1.28), (-3.15, 1.3)], side * W_B / 2 - 0.04, side * W_B / 2 + 0.04, Y, bevel=0.01)
    box("CuttingEdge", (W_B, 0.18, 0.05), (0, -3.85, 0.1), G, bevel=0.005)
    for k in range(9):
        x = -W_B / 2 + 0.2 + k * (W_B - 0.4) / 8
        prism("Tooth", [(-3.88, 0.07), (-4.12, 0.1), (-3.88, 0.16)], x - 0.06, x + 0.06, G, bevel=0.005)
    box("BucketBack", (W_B - 0.2, 0.08, 0.9), (0, -2.9, 0.75), Y, bevel=0.02)


def build_screen_plant():
    """Screening plant (skill "sieb"): an inclined screen deck on legs, feed hopper at the high end,
    four discharge chutes on the -x side (outlets at y = -2.4, -0.8, 0.8, 2.4, z = 1.35, x = -1.75)."""
    O, G, D = "Paint_Orange", "Metal_Grey", "Metal_Dark"
    L = 6.6
    z_lo, z_hi = 2.3, 3.3          # deck height at -y / +y end
    def deck_z(y):
        return z_lo + (y + L / 2) / L * (z_hi - z_lo)
    # legs + cross bracing
    for y in (-2.9, -0.95, 0.95, 2.9):
        for x in (-0.95, 0.95):
            beam("Leg", (x, y, 0.0), (x, y, deck_z(y) - 0.15), 0.16, G)
            box("Foot", (0.4, 0.4, 0.08), (x, y, 0.04), D, bevel=0.01)
        beam("Brace", (-0.95, y, 0.4), (0.95, y, deck_z(y) - 0.4), 0.07, G)
    for x in (-0.95, 0.95):
        beam("Rail", (x, -2.9, 1.0), (x, 2.9, 1.0), 0.09, G)
    # screen deck: side walls following the slope, slats across, under-pan
    import math as _m
    ang = _m.atan2(z_hi - z_lo, L)
    for x in (-0.92, 0.92):
        prism("DeckWall", [(-L / 2, z_lo - 0.25), (L / 2, z_hi - 0.25), (L / 2, z_hi + 0.45), (-L / 2, z_lo + 0.45)], x - 0.04, x + 0.04, O, bevel=0.01)
    for k in range(22):
        y = -L / 2 + 0.2 + k * (L - 0.4) / 21
        box("Slat", (1.8, 0.05, 0.05), (0, y, deck_z(y) + 0.02), D, bevel=0.0)
    prism("Pan", [(-L / 2, z_lo - 0.3), (L / 2, z_hi - 0.3), (L / 2, z_hi - 0.22), (-L / 2, z_lo - 0.22)], -0.9, 0.9, G, bevel=0.0)
    # feed hopper at the high end
    prism("Hopper", [(2.2, z_hi + 0.2), (3.6, z_hi + 0.2), (3.9, z_hi + 1.5), (1.8, z_hi + 1.5)], -1.15, 1.15, O, bevel=0.03)
    for (sx, sy, cx, cy) in ((2.5, 0.1, 0, 1.8), (2.5, 0.1, 0, 3.9), (0.1, 2.2, -1.2, 2.85), (0.1, 2.2, 1.2, 2.85)):
        box("HopperRim", (sx, sy, 0.1), (cx, cy, z_hi + 1.55), D, bevel=0.01)
    prism("HopperFill", [(2.3, z_hi + 0.9), (3.6, z_hi + 0.9), (3.7, z_hi + 1.25), (2.0, z_hi + 1.25)], -1.05, 1.05, "Stone", bevel=0.05)
    # vibration motor
    cyl("Motor", 0.32, 0.7, (1.25, 0.4, deck_z(0.4) - 0.1), D, verts=20, rot=(0, _m.pi / 2, 0), bevel=0.02)
    cyl("MotorCap", 0.2, 0.12, (1.62, 0.4, deck_z(0.4) - 0.1), G, verts=16, rot=(0, _m.pi / 2, 0), bevel=0.01)
    # walkway + railing on +x side, ladder
    box("Walkway", (0.7, 5.6, 0.06), (1.45, 0.0, 2.1), G, bevel=0.0)
    for y in (-2.7, -0.9, 0.9, 2.7):
        beam("RailPost", (1.78, y, 2.1), (1.78, y, 3.1), 0.04, D)
    beam("HandRail", (1.78, -2.7, 3.1), (1.78, 2.7, 3.1), 0.045, D)
    beam("KneeRail", (1.78, -2.7, 2.6), (1.78, 2.7, 2.6), 0.035, D)
    for x in (1.15, 1.55):
        beam("LadderSide", (x, -3.3, 0.0), (x, -2.85, 2.1), 0.04, D)
    for k in range(7):
        t = (k + 0.5) / 7
        beam("Rung", (1.15, -3.3 + 0.45 * t, 2.1 * t), (1.55, -3.3 + 0.45 * t, 2.1 * t), 0.03, G)
    # four discharge chutes on the -x side, one per grain size
    for y in (-2.4, -0.8, 0.8, 2.4):
        top = deck_z(y) - 0.25
        prism("Chute", [(y - 0.35, top), (y + 0.35, top), (y + 0.25, 1.35), (y - 0.25, 1.35)], -1.3, -0.95, O, bevel=0.01)
        prism("ChuteLip", [(y - 0.25, 1.3), (y + 0.25, 1.3), (y + 0.25, 1.42), (y - 0.25, 1.42)], -1.75, -0.95, G, bevel=0.0)
    # warning stripes + nameplate
    box("Plate", (0.03, 1.0, 0.3), (-0.97, 0.0, deck_z(0) + 0.2), "Sign_Yellow", bevel=0.0)
    # climbable ladder up to the walkway (read by the game)
    marker("Ladder_Bottom", (1.35, -3.75, 0.05))
    marker("Ladder_Top", (1.35, -3.15, 2.2))
    marker("Ladder_Exit", (1.45, -2.2, 2.2))


def build_field_flag():
    """Survey flag planted on every cleared mountain field. Pole + base are one mesh; the cloth is a separate
    object ("Cloth", origin at the pole) so the game can let it wave."""
    reset()
    cyl("Pole", 0.022, 1.7, (0, 0, 0.85), "Metal_Grey", verts=12, bevel=0.0)
    cyl("Tip", 0.035, 0.05, (0, 0, 1.72), "Paint_Orange", verts=12, bevel=0.0)
    cyl("Stake", 0.07, 0.18, (0, 0, 0.09), "Metal_Dark", verts=12, r2=0.03, bevel=0.0)
    join_all("FlagPole")
    # cloth: subdivided strip with a baked wave, yellow with a black diagonal stripe (two materials)
    w, h, nx, nz = 0.62, 0.4, 16, 6
    verts, faces, mats_ = [], [], []
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, v = i / nx, j / nz
            x = 0.025 + u * w
            y = math.sin(u * math.pi * 1.6) * 0.045 * u
            z = 1.62 - h + v * h - u * u * 0.04
            verts.append((x, y, z))
    for j in range(nz):
        for i in range(nx):
            a0 = j * (nx + 1) + i
            faces.append((a0, a0 + 1, a0 + nx + 2, a0 + nx + 1))
            u, v = (i + 0.5) / nx, (j + 0.5) / nz
            mats_.append(1 if abs(u - v) < 0.22 else 0)
    me = bpy.data.meshes.new("Cloth")
    me.from_pydata(verts, [], faces)
    me.materials.append(mat("Sign_Yellow"))
    me.materials.append(mat("Sign_Black"))
    for f, mi in zip(me.polygons, mats_):
        f.material_index = mi
        f.use_smooth = True
    cloth = bpy.data.objects.new("Cloth", me)
    bpy.context.scene.collection.objects.link(cloth)
    sol = cloth.modifiers.new("Solid", "SOLIDIFY")
    sol.thickness = 0.008
    bpy.context.view_layer.objects.active = cloth
    cloth.select_set(True)
    bpy.ops.object.convert(target="MESH")
    export("FieldFlag", sub=os.path.join("Yard", "Props"))


def split_loader_arms():
    """Lift arms + bucket become their own object "Arms" (pivot at the arm hinge on the front frame) so the game
    can lift and tilt the bucket; everything else is joined into the body."""
    prefixes = ("ArmA", "ArmB", "LiftRod", "TiltCyl", "TiltRod", "ZBar", "Pivot", "Bucket", "CuttingEdge", "Tooth")
    arms = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.split(".")[0].startswith(prefixes)]
    bpy.ops.object.select_all(action="DESELECT")
    for o in arms:
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.convert(target="MESH")
    for o in arms:
        o.select_set(True)
    bpy.context.view_layer.objects.active = arms[0]
    bpy.ops.object.join()
    a = bpy.context.active_object
    a.name = "Arms"
    a.data.transform(a.matrix_world)
    a.matrix_world = Matrix.Identity(4)
    hinge = Vector((0, -0.4, 1.55))
    a.data.transform(Matrix.Translation(-hinge))
    a.location = hinge
    # park it out of the way of join_all (joins every mesh), then bring it back as a child of the body
    a.hide_set(False)
    bpy.context.scene.collection.objects.unlink(a)
    return a


if ONLY == "pebbles":
    build_pebbles()
    build_pebbles(2, "PebblesLow", "PebbleLow")
    build_rocks()
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "rocks":
    build_rocks()
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "loader":
    reset()
    build_wheel_loader()
    arms = split_loader_arms()
    join_all("WheelLoader")
    body = bpy.context.scene.objects["WheelLoader"]
    bpy.context.scene.collection.objects.link(arms)
    arms.parent = body
    export("WheelLoader", sub=os.path.join("Yard", "Props"))
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "plant":
    reset()
    build_screen_plant()
    join_all("ScreenPlant")
    export("ScreenPlant", sub=os.path.join("Yard", "Props"))
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "container":
    build_container()
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "silo":
    build_silo()
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "flag":
    build_field_flag()
    print("DONE build_yard")
    sys.exit(0)
if ONLY == "props":
    build_props()
    print("DONE build_yard")
    sys.exit(0)
if ONLY != "models":
    build_textures()
if ONLY != "textures":
    build_silo()
    build_container()
    build_sorting_table()
    build_flood_mast()
    build_fence()
    build_truck()
    build_sign()
    build_pebbles()
    build_pebbles(2, "PebblesLow", "PebbleLow")
    build_props()
    build_field_flag()
    reset()
    build_screen_plant()
    join_all("ScreenPlant")
    export("ScreenPlant", sub=os.path.join("Yard", "Props"))
print("DONE build_yard")

"""First-person view models: arm with glove, 7 shovels, 3 hand containers, pebble fill.

blender -b --factory-startup -P tools/blender/build_viewmodel.py -- <repo_root> [--preview <dir>]

Conventions (Blender, Z up): the grip point is the origin. The held shaft / bucket bail runs along the Y axis.
Shovels point towards -Y (= forward after the FBX export used here, verified in Unity screenshots).
Output: Assets/_Game/Models/ViewModel/{Arm, Shovel_1..7, Bucket_0..2, BucketFill}.fbx
Materials: Glove_Leather, Glove_Cuff, Sleeve_HiVis, Sleeve_Stripe, Steel, ToolWood, Plastic_Red, Plastic_Black,
           Paint_Yellow, Gold, Bucket_Blue, Bucket_Grey, Metal_Dark, Rubber, Stone
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
OUT = os.path.join(ROOT, "Assets", "_Game", "Models", "ViewModel")
os.makedirs(OUT, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def smooth(o, subdiv=0):
    for p in o.data.polygons:
        p.use_smooth = True
    if subdiv:
        m = o.modifiers.new("Sub", "SUBSURF")
        m.levels = subdiv
        m.render_levels = subdiv


def place(o, loc=(0, 0, 0), rot=None, scale=None):
    M = Matrix.Identity(4)
    if scale is not None:
        M = Matrix.Diagonal((*scale, 1.0)) if hasattr(scale, "__len__") else Matrix.Scale(scale, 4)
    if rot is not None:
        M = Euler(rot).to_matrix().to_4x4() @ M
    o.data.transform(M)
    o.location = loc
    return o


def cube(name, size, loc, material, rot=None, bevel=0.0, subdiv=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    place(o, loc, rot, size)
    o.data.materials.append(mat(material))
    if bevel:
        b = o.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = 3
    smooth(o, subdiv)
    return o


def cyl(name, r, depth, loc, material, rot=None, verts=24, r2=None, subdiv=0):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=(0, 0, 0))
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    place(o, loc, rot)
    o.data.materials.append(mat(material))
    smooth(o, subdiv)
    return o


def torus(name, R, r, loc, material, rot=None, arc=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=32, minor_segments=12, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    if arc is not None:   # keep only part of the ring (angle range in radians around Z)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        kill = [v for v in bm.verts if not (arc[0] <= (math.atan2(v.co.y, v.co.x) % math.tau) <= arc[1])]
        bmesh.ops.delete(bm, geom=kill, context="VERTS")
        bm.to_mesh(o.data)
        bm.free()
    place(o, loc, rot)
    o.data.materials.append(mat(material))
    smooth(o)
    return o


def sphere(name, r, loc, material, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=24, ring_count=12, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    place(o, loc, None, scale)
    o.data.materials.append(mat(material))
    smooth(o)
    return o


def join(name):
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.convert(target="MESH")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.transform(Matrix.Translation(o.location))
    o.location = (0, 0, 0)
    return o


def export(name):
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if PREVIEW:
        preview(name)


def preview(name):
    scn = bpy.context.scene
    objs = [o for o in scn.objects if o.type == "MESH"]
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    ctr, rad = (mn + mx) / 2, (mx - mn).length / 2
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C"))
    scn.collection.objects.link(cam)
    cam.location = ctr + Vector((0.9, 1.2, 0.8)).normalized() * rad * 2.6
    cam.rotation_euler = (ctr - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    sun = bpy.data.objects.new("S", bpy.data.lights.new("S", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(45), 0, math.radians(30))
    scn.collection.objects.link(sun)
    cols = {"Glove_Leather": (0.62, 0.42, 0.2), "Glove_Cuff": (0.3, 0.22, 0.14), "Sleeve_HiVis": (0.95, 0.45, 0.05),
            "Sleeve_Stripe": (0.85, 0.85, 0.8), "Steel": (0.7, 0.7, 0.72), "ToolWood": (0.6, 0.42, 0.24),
            "Plastic_Red": (0.85, 0.15, 0.1), "Plastic_Black": (0.05, 0.05, 0.05), "Paint_Yellow": (0.95, 0.7, 0.05),
            "Gold": (1, 0.78, 0.3), "Bucket_Blue": (0.15, 0.38, 0.7), "Bucket_Grey": (0.45, 0.45, 0.47),
            "Metal_Dark": (0.15, 0.15, 0.16), "Rubber": (0.06, 0.06, 0.06), "Stone": (0.65, 0.6, 0.55)}
    for m in bpy.data.materials:
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*cols.get(m.name, (0.8, 0.2, 0.8)), 1)
    w = bpy.data.worlds.new("W")
    w.color = (0.5, 0.52, 0.55)
    scn.world = w
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scn.render.engine = eng
            break
        except TypeError:
            pass
    scn.render.resolution_x, scn.render.resolution_y = 480, 360
    os.makedirs(PREVIEW, exist_ok=True)
    scn.render.filepath = os.path.join(PREVIEW, name + ".png")
    bpy.ops.render.render(write_still=True)


# ----------------------------------------------------------------------------------------------- lofting helpers
def loft(name, path, radii, material, ring=20, folds=None, ellipse=(1.0, 1.0), cap_start=True, cap_end=True):
    """Tube along a polyline `path` with radius radii[i] per point. folds(t, angle) -> radial factor (cloth)."""
    bm = bmesh.new()
    pts = [Vector(p) for p in path]
    rings = []
    n = len(pts)
    side = None
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        if side is None:
            side = d.cross(Vector((0, 0, 1)))
            if side.length < 1e-3:
                side = d.cross(Vector((1, 0, 0)))
        else:
            side = side - d * side.dot(d)          # parallel transport: the frame never flips along the path
        side.normalize()
        up = side.cross(d).normalized()
        t = i / (n - 1)
        verts = []
        for k in range(ring):
            a = k / ring * math.tau
            f = folds(t, a) if folds else 1.0
            r = radii[i] * f
            verts.append(bm.verts.new(p + side * math.cos(a) * r * ellipse[0] + up * math.sin(a) * r * ellipse[1]))
        rings.append(verts)
    for i in range(n - 1):
        for k in range(ring):
            j = (k + 1) % ring
            bm.faces.new((rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k]))
    if cap_start:
        bm.faces.new(list(reversed(rings[0])))
    if cap_end:
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    me.materials.append(mat(material))
    smooth(o)
    return o


def arc_points(center_axis_y, R, a0, a1, steps, y, x0=0.0, z0=0.0):
    """Points on a circle around the Y axis (the shaft) from angle a0 to a1 (radians, 0 = +X, 90deg = +Z)."""
    return [(x0 + math.cos(a0 + (a1 - a0) * s / steps) * R, y, z0 + math.sin(a0 + (a1 - a0) * s / steps) * R) for s in range(steps + 1)]


def capsule_chain(name, pts, radii, material, ring=14, sub=4):
    """A finger: a smooth tube through the joint points (resampled), a little thicker at the joints,
    with a rounded tip."""
    P, Rr = [], []
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1])
        for k in range(sub):
            t = k / sub
            P.append(a.lerp(b, t))
            joint = 1 + 0.07 * math.cos(t * math.pi) ** 8          # bulge at the joints, slimmer between
            Rr.append((radii[i] * (1 - t) + radii[i + 1] * t) * joint)
    P.append(Vector(pts[-1]))
    Rr.append(radii[-1])
    o = loft(name, P, Rr, material, ring=ring, cap_start=True, cap_end=False)
    sphere(f"{name}_tip", radii[-1], tuple(pts[-1]), material)
    return o


# ----------------------------------------------------------------------------------------------- arm
def build_arm():
    """Right forearm in a hi-vis work jacket (cloth folds, hem, two reflective bands, seam) and a leather work
    glove with jointed fingers wrapped around a shaft along Y (fist at the origin), thumb over the top,
    knuckle seam, Velcro wrist strap and an elastic cuff."""
    reset()
    sr = 0.019                                     # shaft radius the fist closes around
    # ---- four fingers, three phalanges each, wrapping from the knuckles (+X/+Z) over the top, around -X, under
    for k in range(4):
        y = -0.031 + k * 0.0205
        fr = 0.0105 - 0.0012 * (k == 3) - 0.0004 * (k == 0)
        R = sr + fr * 0.92
        angles = [math.radians(a) for a in (40, 75, 120, 165, 210, 250, 285, 305 - 5 * k)]
        pts = [(math.cos(a) * R, y, math.sin(a) * R) for a in angles]
        pts[0] = (pts[0][0] + 0.014, y, pts[0][2] + 0.004)               # knuckle sits on the back of the hand
        rad = [fr * 1.12, fr * 1.05, fr * 1.02, fr, fr * 0.97, fr * 0.94, fr * 0.9, fr * 0.84]
        capsule_chain(f"Finger{k}", pts, rad, "Glove_Leather", ring=16, sub=3)
    # ---- back of the hand / palm: a rounded block on +X of the shaft, flaring to the wrist
    hand = loft("Hand", [(0.035, -0.048, 0.006), (0.040, -0.02, 0.004), (0.041, 0.015, 0.0), (0.043, 0.048, -0.004), (0.047, 0.068, -0.006)],
                [0.03, 0.036, 0.037, 0.034, 0.03], "Glove_Leather", ring=22, ellipse=(0.62, 1.0))
    # reinforcement patch over the knuckles (darker leather), following the back of the hand
    loft("KnucklePad", [(0.046, -0.045, 0.02), (0.05, -0.015, 0.022), (0.05, 0.015, 0.02), (0.047, 0.04, 0.016)],
         [0.009, 0.011, 0.011, 0.009], "Glove_Cuff", ring=16, ellipse=(0.45, 1.6))
    # ---- thumb: base on the palm, two segments over the top of the shaft in front of the index finger
    thumb = [(0.035, -0.03, -0.022), (0.03, -0.052, 0.004), (0.016, -0.055, 0.027), (-0.004, -0.05, 0.032)]
    capsule_chain("Thumb", thumb, [0.016, 0.0125, 0.0115, 0.0105], "Glove_Leather")
    # ---- wrist, Velcro strap, elastic cuff
    wrist_dir = Vector((0.12, 0.98, -0.15)).normalized()
    w0 = Vector((0.047, 0.07, -0.006))
    loft("Wrist", [w0, w0 + wrist_dir * 0.03, w0 + wrist_dir * 0.05], [0.029, 0.028, 0.03], "Glove_Leather", ring=22, ellipse=(0.8, 1.0))
    loft("Strap", [w0 + wrist_dir * 0.018, w0 + wrist_dir * 0.036], [0.0315, 0.0315], "Glove_Cuff", ring=22, ellipse=(0.82, 1.0))
    cube("StrapTab", (0.012, 0.02, 0.022), tuple(w0 + wrist_dir * 0.027 + Vector((0.026, 0, 0.0))), "Glove_Cuff", bevel=0.003)
    c0 = w0 + wrist_dir * 0.05
    loft("Cuff", [c0, c0 + wrist_dir * 0.025, c0 + wrist_dir * 0.05], [0.031, 0.037, 0.041], "Glove_Cuff", ring=24, ellipse=(0.85, 1.0),
         folds=lambda t, a: 1 + 0.035 * math.sin(a * 9))
    # ---- sleeve: lofted cloth tube, bunched folds near the hem, hem band, reflective bands, side seam
    s0 = c0 + wrist_dir * 0.03
    bend = lambda d: Vector((0.01, 0, -0.035)) * (d / 0.46) ** 2          # the forearm sags a little towards the elbow
    path = [s0 + wrist_dir * d + bend(d) for d in (0.0, 0.04, 0.09, 0.15, 0.22, 0.3, 0.38, 0.46)]
    radii = [0.047, 0.052, 0.056, 0.06, 0.064, 0.068, 0.071, 0.073]

    def folds(t, a):
        bunch = max(0.0, 1 - t * 2.2)                       # folds pile up at the wrist
        return 1 + 0.05 * bunch * math.sin(a * 5 + t * 20) + 0.02 * math.sin(a * 3 + t * 9 + 1.3) + 0.015 * math.sin(a * 7 - t * 13)
    loft("Sleeve", path, radii, "Sleeve_HiVis", ring=28, folds=folds, ellipse=(0.9, 1.0), cap_start=False, cap_end=False)
    loft("Hem", [path[0] - wrist_dir * 0.004, path[0] + wrist_dir * 0.012], [0.05, 0.051], "Sleeve_HiVis", ring=28, ellipse=(0.9, 1.0))
    for d, r in ((0.17, 0.0655), (0.215, 0.0675)):
        p = s0 + wrist_dir * d + bend(d)
        t = d / 0.46
        loft("Reflect", [p, p + wrist_dir * 0.024], [r, r + 0.0005], "Sleeve_Stripe", ring=28, ellipse=(0.9, 1.0),
             folds=lambda tt, a, t=t: folds(t, a) * 1.01)
    join("Arm")
    export("Arm")


# ----------------------------------------------------------------------------------------------- shovels
SHOVELS = [
    # level, blade width, blade length, shaft length, blade material, shaft material, kind
    (1, 0.16, 0.19, 0.42, "Plastic_Red", "Paint_Yellow", "sand"),
    (2, 0.19, 0.29, 0.78, "Steel", "ToolWood", "spade"),
    (3, 0.27, 0.36, 0.86, "Steel", "ToolWood", "round"),
    (4, 0.34, 0.42, 0.95, "Steel", "ToolWood", "square"),
    (5, 0.44, 0.4, 0.95, "Paint_Yellow", "Metal_Dark", "bucket"),
    (6, 0.42, 0.46, 1.0, "Paint_Yellow", "Metal_Dark", "motor"),
    (7, 0.36, 0.46, 1.0, "Gold", "ToolWood", "gold"),
]


def blade(width, length, material, y0, kind):
    """A real shovel blade from a dense grid: outline (pointed / square / spade), dished centre, raised sides,
    a centre rib on the upper half and rolled foot treads at the top edge. Runs from y0 towards -Y."""
    nx, ny = 18, 20
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=nx, y_subdivisions=ny, size=1, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = "Blade"
    point = {"round": 0.55, "gold": 0.55, "sand": 0.3, "spade": 0.0, "square": 0.0, "bucket": 0.0, "motor": 0.35}[kind]
    dish = {"round": 0.11, "gold": 0.11, "sand": 0.2, "spade": 0.025, "square": 0.07, "bucket": 0.0, "motor": 0.09}[kind]
    side = {"round": 0.18, "gold": 0.18, "sand": 0.45, "spade": 0.03, "square": 0.32, "bucket": 0.0, "motor": 0.22}[kind]
    for v in o.data.vertices:
        u, t = v.co.x * 2, v.co.y + 0.5                     # u -1..1 across, t 0 (socket) .. 1 (tip)
        t = 1 - t
        # outline: slight shoulder at the top, taper / point towards the tip
        half = 0.5 * width * (0.9 + 0.1 * math.sin(min(1, t * 3) * math.pi / 2))
        if point > 0 and t > 1 - point:
            k = (t - (1 - point)) / point
            half *= 1 - k ** 1.7 * 0.92
        x = u * half
        y = y0 - t * length
        z = (u * u) * width * side - (1 - u * u) * width * dish * math.sin(math.pi * min(1, t * 1.1)) * 0.6
        z -= t * length * 0.1                                  # blade angled down from the shaft
        if t < 0.45:                                           # centre rib from the socket
            z += 0.006 * math.exp(-(u * 9) ** 2) * (1 - t / 0.45)
        v.co = Vector((x, y, z))
    sol = o.modifiers.new("Solid", "SOLIDIFY")
    sol.thickness = 0.005 if kind != "sand" else 0.008
    sol.offset = -1
    o.data.materials.append(mat(material))
    smooth(o)
    bv = o.modifiers.new("Bevel", "BEVEL")
    bv.width = 0.0015
    bv.segments = 2
    # rolled foot treads on the top edge (not on the plastic sand shovel)
    if kind not in ("sand", "bucket"):
        for s in (-1, 1):
            p0 = Vector((s * width * 0.12, y0 - 0.004, width * side * 0.04))
            p1 = Vector((s * width * 0.47, y0 - 0.004, width * side * 0.88))
            loft(f"Tread{s}", [p0, p1], [0.006, 0.006], material, ring=10)
    return o


def socket(y_top, y_blade, r, material, rivets=True):
    """Tapered steel socket from the shaft onto the blade, with a front strap (tongue) and rivets."""
    loft("Socket", [(0, y_top, 0), (0, (y_top + y_blade) / 2, -0.004), (0, y_blade + 0.01, -0.012)], [r * 1.12, r * 1.28, r * 1.5], material, ring=18)
    loft("Tongue", [(0, y_blade + 0.02, -0.004), (0, y_blade - 0.05, -0.012)], [0.012, 0.008], material, ring=10, ellipse=(1.4, 0.4))
    if rivets:
        for k, yy in enumerate((y_top - 0.02, (y_top + y_blade) / 2, y_blade - 0.03)):
            sphere(f"Rivet{k}", 0.0045, (0, yy, r * 1.2 + 0.002 - 0.004 * k), "Metal_Dark", scale=(1, 1, 0.6))


def dgrip(y, material, grip_mat):
    """D-handle: a steel yoke splitting from the shaft into two arms, joined by a rubber crossbar."""
    for s in (-1, 1):
        loft(f"Yoke{s}", [(0, y, 0), (s * 0.03, y + 0.05, 0), (s * 0.05, y + 0.1, 0)], [0.011, 0.009, 0.009], material, ring=12)
    cyl("Crossbar", 0.016, 0.11, (0, y + 0.105, 0), grip_mat, rot=(0, math.pi / 2, 0), verts=16)
    for s in (-1, 1):
        sphere(f"CrossCap{s}", 0.017, (s * 0.055, y + 0.105, 0), material, scale=(0.5, 1, 1))
    cyl("Ferrule", 0.019, 0.03, (0, y - 0.01, 0), "Steel", rot=(math.pi / 2, 0, 0), verts=16)


def build_shovels():
    for level, w, L, shaft, bm, sm, kind in SHOVELS:
        reset()
        r = 0.016 if kind != "sand" else 0.013
        # shaft from behind the grip forward (-Y) to the socket; wood gets a slight oval and a darker grip wrap
        cyl("Shaft", r, shaft, (0, -shaft / 2 + 0.12, 0), sm, rot=(math.pi / 2, 0, 0), verts=20)
        tip = -shaft + 0.12
        if kind == "sand":
            # kids' plastic spade: flat handle with a hole, ribbed scoop with a rim
            torus("Handle", 0.032, 0.01, (0, 0.15, 0), sm, rot=(0, math.pi / 2, 0))
            blade(w, L, bm, tip + 0.01, kind)
            loft("Rim", [(-w * 0.5, tip, w * 0.42), (0, tip + 0.005, 0.0), (w * 0.5, tip, w * 0.42)], [0.006] * 3, bm, ring=8)
        else:
            if kind != "motor" and kind != "bucket":
                dgrip(0.13, "Steel" if kind != "gold" else "Gold", "Rubber" if kind != "gold" else "Plastic_Black")
            else:
                cyl("Grip", 0.021, 0.14, (0, 0.06, 0), "Rubber", rot=(math.pi / 2, 0, 0), verts=16)
            if sm == "ToolWood":
                cyl("Wrap", r * 1.08, 0.12, (0, 0.02, 0), "Plastic_Black", rot=(math.pi / 2, 0, 0), verts=20)
            socket(tip + 0.1, tip - 0.01, r, bm if bm in ("Steel", "Gold") else "Metal_Dark")
            blade(w, L, bm, tip - 0.01, kind)
        if kind == "bucket":
            # a small digger bucket: back plate, side plates and five teeth
            cube("Back", (w, 0.012, 0.12), (0, tip - 0.01, 0.05), bm, bevel=0.004)
            for s in (-1, 1):
                cube(f"Side{s}", (0.012, L * 0.95, 0.12), (s * w / 2, tip - L / 2, 0.02), bm, bevel=0.004)
            for k in range(5):
                x = (k - 2) / 4 * w * 0.85
                loft(f"Tooth{k}", [(x, tip - L + 0.01, -L * 0.1), (x, tip - L - 0.045, -L * 0.1 - 0.008)], [0.012, 0.004], "Metal_Dark", ring=8, ellipse=(1.3, 0.6))
        if kind == "motor":
            cube("Engine", (0.1, 0.15, 0.09), (0, tip * 0.45, 0.055), "Paint_Yellow", bevel=0.012, subdiv=1)
            cube("Cover", (0.07, 0.09, 0.02), (0, tip * 0.45 + 0.01, 0.105), "Metal_Dark", bevel=0.006)
            cyl("Pull", 0.012, 0.05, (0.06, tip * 0.45, 0.08), "Rubber", rot=(0, math.pi / 2, 0), verts=10)
            cyl("Exhaust", 0.011, 0.07, (-0.045, tip * 0.45 + 0.05, 0.11), "Metal_Dark", verts=10)
            for k in range(4):
                cube(f"Fin{k}", (0.11, 0.006, 0.05), (0, tip * 0.45 - 0.05 + k * 0.025, 0.05), "Metal_Dark")
        if kind == "gold":
            for k in range(3):
                sphere(f"Gem{k}", 0.009, (0, tip - 0.06 - k * 0.07, 0.006 - k * 0.01), "Bucket_Blue", scale=(1, 1, 0.6))
        join(f"Shovel_{level}")
        export(f"Shovel_{level}")


# ----------------------------------------------------------------------------------------------- containers
def build_buckets():
    specs = [(0, 0.11, 0.24, "Bucket_Blue"), (1, 0.14, 0.3, "Bucket_Grey"), (2, 0.2, 0.22, "Bucket_Black_Tub")]
    for level, r, h, m in specs:
        reset()
        mname = "Bucket_Blue" if m == "Bucket_Blue" else "Bucket_Grey"
        top = -0.12                     # the rim hangs 12 cm below the fist
        if level < 2:
            # open bucket: tapered tube with a bottom, made from a cone with the top face removed
            bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=r * 0.82, radius2=r, depth=h, location=(0, 0, 0))
            o = bpy.context.active_object
            bm = bmesh.new()
            bm.from_mesh(o.data)
            topf = [f for f in bm.faces if f.calc_center_median().z > h / 2 - 1e-4]
            bmesh.ops.delete(bm, geom=topf, context="FACES_ONLY")
            bm.to_mesh(o.data)
            bm.free()
            sol = o.modifiers.new("Solid", "SOLIDIFY")
            sol.thickness = 0.006
            place(o, (0, 0, top - h / 2))
            o.data.materials.append(mat(mname))
            smooth(o)
            torus("Rim", r + 0.003, 0.006, (0, 0, top), mname)
            for z in (top - h * 0.35, top - h * 0.7):
                torus("Ring", r * (0.95 - 0.1 * (z - top) / -h) + 0.002, 0.004, (0, 0, z), mname)
            # wire bail from rim to the fist, in the XZ plane (the fist grips it along Y)
            torus("Bail", r + 0.01, 0.004, (0, 0, top), "Steel", rot=(math.pi / 2, 0, 0), arc=(0, math.pi))
            cyl("BailGrip", 0.012, 0.09, (0, 0, 0), "Plastic_Black", rot=(math.pi / 2, 0, 0), verts=12)
        else:
            # builder's rubber tub: tapered oval body, thick rolled rim, two moulded ribs, a foot ring and two
            # grips formed into the rim; carried by one grip (at the origin)
            cx, sq = -r - 0.03, 0.8
            bpy.ops.mesh.primitive_cone_add(vertices=48, radius1=r * 0.8, radius2=r, depth=h, location=(0, 0, 0))
            o = bpy.context.active_object
            bm = bmesh.new()
            bm.from_mesh(o.data)
            topf = [f for f in bm.faces if f.calc_center_median().z > h / 2 - 1e-4]
            bmesh.ops.delete(bm, geom=topf, context="FACES_ONLY")
            bm.to_mesh(o.data)
            bm.free()
            sol = o.modifiers.new("Solid", "SOLIDIFY")
            sol.thickness = 0.009
            place(o, (cx, 0, -0.03 - h / 2), None, (1, sq, 1))
            o.data.materials.append(mat("Rubber"))
            smooth(o)
            rings = [(0.0, r + 0.004, 0.012), (0.3, r * 0.94 + 0.002, 0.005), (0.62, r * 0.875 + 0.002, 0.005), (1.0, r * 0.8, 0.008)]
            for k, (t, rr, th) in enumerate(rings):
                ring = torus(f"TubRing{k}", rr, th, (0, 0, 0), "Rubber")
                place(ring, (cx, 0, -0.03 - h * t), None, (1, sq, 1))
            for side, gx in (("A", -0.015), ("B", 2 * cx + 0.015)):
                # grip bar along Y under the rim, joined to the rim by two webs
                cyl(f"Grip{side}", 0.013, 0.12, (gx, 0, -0.03), "Rubber", rot=(math.pi / 2, 0, 0), verts=14)
                for y in (-0.055, 0.055):
                    cube(f"Web{side}{y}", (abs(gx - cx) - r + 0.02, 0.014, 0.03), ((gx + cx + (r if gx > cx else -r)) / 2 + (0.0 if gx > cx else 0.0), y, -0.03), "Rubber", bevel=0.005)
        join(f"Bucket_{level}")
        export(f"Bucket_{level}")

    # pebble fill: a heap of pebbles on a disc (radius 1 m, scaled in Unity to the container)
    reset()
    import random
    rng = random.Random(9)
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1.0, depth=0.05, location=(0, 0, 0))
    base = bpy.context.active_object
    base.data.materials.append(mat("Stone"))
    for k in range(60):
        a = rng.random() * math.tau
        d = math.sqrt(rng.random()) * 0.85
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=(0, 0, 0))
        o = bpy.context.active_object
        s = rng.uniform(0.12, 0.2)
        place(o, (math.cos(a) * d, math.sin(a) * d, 0.04 + (1 - d) * 0.12), (rng.random(), rng.random(), rng.random()),
              (s * rng.uniform(1, 1.4), s, s * rng.uniform(0.5, 0.8)))
        o.data.materials.append(mat("Stone"))
        smooth(o)
    join("BucketFill")
    export("BucketFill")


build_arm()
build_shovels()
build_buckets()
print("DONE build_viewmodel")

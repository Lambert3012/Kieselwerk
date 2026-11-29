"""Builds the placeable machines (M3) as rigs of separate parts.

blender -b --factory-startup -P tools/blender/build_machines.py -- <repo_root> [--preview <dir>]

Each machine is ONE FBX in Assets/_Game/Models/Machines/Machine_<id>.fbx with separate, unparented objects.
Every object's origin sits on its joint, so Unity can rotate the parts (KW.Presentation.World.MachineView):
  Greifarm (arm):  Base, Turret (yaw), Boom (shoulder pitch), Stick (elbow pitch), Head (stays level),
                   Finger0..2 (open/close around their hinge), empties BinPoint (drop spot) and ClawTip.
Rest pose: the arm points forward horizontally (Blender -Y = Unity +Z). Material names = SliceBuilder palette.
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
OUT = os.path.join(ROOT, "Assets", "_Game", "Models", "Machines")
os.makedirs(OUT, exist_ok=True)


# ----------------------------------------------------------------------------------------------- helpers
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def finish(o, bevel=0.01, segs=2):
    if bevel > 0:
        b = o.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = segs
        b.limit_method = "ANGLE"
        b.angle_limit = math.radians(35)
    w = o.modifiers.new("WN", "WEIGHTED_NORMAL")
    w.keep_sharp = True
    return o


def box(size, loc, material, bevel=0.01):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.data.transform(Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
    o.data.materials.append(mat(material))
    return finish(o, bevel)


def cyl(r, depth, loc, material, verts=24, rot=None, bevel=0.006, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=(0, 0, 0))
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=(0, 0, 0))
    o = bpy.context.active_object
    if rot:
        o.data.transform(Euler(rot).to_matrix().to_4x4())
    o.location = loc
    o.data.materials.append(mat(material))
    for p in o.data.polygons:
        p.use_smooth = True
    return finish(o, bevel)


def pin_x(r, length, loc, material="Metal_Dark"):
    """Cylinder along X (joint pins, axles)."""
    return cyl(r, length, loc, material, verts=16, rot=(0, math.pi / 2, 0), bevel=0.004)


def beam(a, b, thick, material, bevel=0.006, round_=False):
    a, b = Vector(a), Vector(b)
    d = b - a
    if round_:
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=thick / 2, depth=d.length, location=(0, 0, 0))
        o = bpy.context.active_object
        for p in o.data.polygons:
            p.use_smooth = True
    else:
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0))
        o = bpy.context.active_object
        o.data.transform(Matrix.Diagonal((thick, thick, d.length, 1.0)))
    # rotate the mesh data itself, then place it (transform_apply moved the location in Blender 5.2)
    o.data.transform(Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4())
    o.location = (a + b) / 2
    o.data.materials.append(mat(material))
    return finish(o, bevel)


def stripes(x0, x1, y, z, h, n, depth=0.012):
    """Yellow/black warning stripes along X on a face at y."""
    w = (x1 - x0) / n
    for i in range(n):
        box((w, depth, h), (x0 + w * (i + 0.5), y, z), "Sign_Black" if i % 2 else "Sign_Yellow", bevel=0)


def taper_beam(a, b, w0, h0, w1, h1, material, arch=0.0, segs=6, bevel=0.012):
    """Box-section beam from a to b, cross-section w0 x h0 at a to w1 x h1 at b,
    bowed upwards by `arch` in the middle (like a real excavator boom)."""
    import bmesh
    a, b = Vector(a), Vector(b)
    d = b - a
    fwd = d.normalized()
    side = fwd.cross(Vector((0, 0, 1)))
    if side.length < 1e-4:
        side = Vector((1, 0, 0))
    side.normalize()
    up = side.cross(fwd).normalized()
    bm = bmesh.new()
    rings = []
    for i in range(segs + 1):
        t = i / segs
        c = a + d * t + up * arch * math.sin(math.pi * t)
        w, h = w0 + (w1 - w0) * t, h0 + (h1 - h0) * t
        rings.append([bm.verts.new(c + side * sx * w / 2 + up * sz * h / 2) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for i in range(segs):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(4):
            bm.faces.new((r0[k], r0[(k + 1) % 4], r1[(k + 1) % 4], r1[k]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    me = bpy.data.meshes.new("taper")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("taper", me)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.data.materials.append(mat(material))
    return finish(o, bevel)


def hydraulic(a, b, r, rod_share=0.42, paint="Metal_Dark"):
    """Hydraulic cylinder from a (barrel end) to b (rod end): barrel, gland ring, chrome rod, clevis eyes."""
    a, b = Vector(a), Vector(b)
    m = a + (b - a) * (1 - rod_share)
    beam(a, m, r * 2, paint, round_=True)
    beam(m - (m - a).normalized() * 0.02, m + (b - a).normalized() * 0.015, r * 2.3, "Metal_Grey", round_=True)
    beam(m, b, r * 0.9, "Metal_Grey", round_=True)
    for e in (a, b):
        cyl(r * 1.15, r * 2.2, tuple(e), "Metal_Dark", verts=12, rot=(0, math.pi / 2, 0), bevel=0.003)


def hose(points, r, material="Rubber"):
    """A hose through several points (round segments with a ball at every bend)."""
    pts = [Vector(p) for p in points]
    for p0, p1 in zip(pts, pts[1:]):
        beam(p0, p1, r * 2, material, round_=True, bevel=0)
    for p in pts[1:-1]:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=r, location=p)
        o = bpy.context.active_object
        o.data.materials.append(mat(material))
        for f in o.data.polygons:
            f.use_smooth = True


def part(name, pivot):
    """Joins every mesh that is not yet a part into one object whose origin is the joint `pivot`."""
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH" and "part" not in o]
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
    o.data.name = name
    o["part"] = 1
    o.data.transform(Matrix.Translation(o.location - Vector(pivot)))
    o.location = pivot
    bpy.ops.object.select_all(action="DESELECT")
    return o


def empty(name, loc):
    e = bpy.data.objects.new(name, None)
    e.location = loc
    bpy.context.scene.collection.objects.link(e)
    return e


def export(name):
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH", "EMPTY"},
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if PREVIEW:
        render_preview(name)


def scale_all(f):
    """Uniform scale of every part and empty (mesh data + joint positions), so bigger machines reuse a design."""
    if abs(f - 1.0) < 1e-6:
        return
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            o.data.transform(Matrix.Scale(f, 4))
        o.location = o.location * f


PALETTE = {"Paint_Yellow": (0.95, 0.68, 0.04), "Paint_Orange": (0.85, 0.35, 0.08), "Metal_Grey": (0.6, 0.6, 0.6),
           "Metal_Dark": (0.18, 0.18, 0.2), "Concrete": (0.7, 0.68, 0.64), "Rubber": (0.06, 0.06, 0.06),
           "Light_Emissive": (1, 0.6, 0.2), "Sign_Yellow": (1, 0.8, 0.1), "Sign_Black": (0.04, 0.04, 0.04),
           "Stone": (0.62, 0.58, 0.52), "Glass": (0.4, 0.55, 0.6), "Wood": (0.55, 0.38, 0.22)}


def render_preview(name):
    scn = bpy.context.scene
    cam = bpy.data.objects.new("PCam", bpy.data.cameras.new("PCam"))
    scn.collection.objects.link(cam)
    mn, mx = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for o in scn.objects:
        if o.type == "MESH":
            for c in o.bound_box:
                w = o.matrix_world @ Vector(c)
                mn, mx = Vector(map(min, mn, w)), Vector(map(max, mx, w))
    ctr = (mn + mx) / 2
    cam.location = ctr + Vector((1.0, -1.2, 0.7)).normalized() * (mx - mn).length * 1.15
    cam.rotation_euler = (ctr - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 40
    scn.camera = cam
    sun = bpy.data.objects.new("PSun", bpy.data.lights.new("PSun", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    scn.collection.objects.link(sun)
    for m in bpy.data.materials:
        m.use_nodes = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (*PALETTE.get(m.name, (0.8, 0.2, 0.8)), 1)
    world = bpy.data.worlds.new("W")
    world.color = (0.5, 0.55, 0.6)
    scn.world = world
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scn.render.engine = eng
            break
        except TypeError:
            pass
    scn.render.resolution_x = 800
    scn.render.resolution_y = 600
    scn.render.filepath = os.path.join(PREVIEW, name + ".png")
    os.makedirs(PREVIEW, exist_ok=True)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    bpy.data.objects.remove(sun)


# ----------------------------------------------------------------------------------------------- Greifarm
SH = Vector((0, -0.04, 1.08))      # shoulder joint
L1, L2 = 0.95, 0.85
EL = SH + Vector((0, -L1, 0))      # elbow
WR = EL + Vector((0, -L2, 0))      # wrist
PALM = WR + Vector((0, 0, -0.26))  # finger hinges hang below the wrist
FINGER_R = 0.075


def build_arm():
    reset()
    # ---- base: steel skid with a gravel bin at the back (+Y blender = behind the machine)
    box((1.0, 1.9, 0.12), (0, 0.4, 0.1), "Metal_Dark", bevel=0.02)
    for x in (-0.47, 0.47):
        box((0.08, 1.95, 0.16), (x, 0.4, 0.09), "Paint_Yellow", bevel=0.015)          # skid runners
    for (x, y) in ((-0.42, -0.45), (0.42, -0.45), (-0.42, 1.25), (0.42, 1.25)):
        box((0.16, 0.16, 0.05), (x, y, 0.025), "Rubber", bevel=0.01)                   # feet
    stripes(-0.5, 0.5, -0.56, 0.12, 0.1, 8)
    # pedestal with bolt ring
    cyl(0.3, 0.42, (0, 0, 0.37), "Paint_Yellow", verts=32, bevel=0.02)
    cyl(0.36, 0.06, (0, 0, 0.19), "Metal_Grey", verts=32)
    for k in range(10):
        a = k / 10 * math.tau
        cyl(0.018, 0.04, (0.33 * math.cos(a), 0.33 * math.sin(a), 0.235), "Metal_Dark", verts=6, bevel=0)
    cyl(0.33, 0.04, (0, 0, 0.6), "Metal_Dark", verts=32)                                   # slewing ring (fixed half)
    # gravel bin
    bx, by, bz = 0.0, 0.9, 0.16
    W, D, H = 0.78, 0.62, 0.42
    box((W, D, 0.04), (bx, by, bz + 0.02), "Paint_Orange", bevel=0.01)
    for s in (-1, 1):
        box((0.04, D, H), (bx + s * W / 2, by, bz + H / 2), "Paint_Orange", bevel=0.01)
        box((W, 0.04, H), (bx, by + s * D / 2, bz + H / 2), "Paint_Orange", bevel=0.01)
        box((W + 0.06, 0.05, 0.05), (bx, by + s * D / 2, bz + H), "Metal_Dark", bevel=0.01)  # rim
    for k in range(9):   # gravel heap inside
        a = k * 2.4
        rr = 0.06 + 0.2 * ((k * 0.37) % 1)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.09 + 0.03 * (k % 3),
                                              location=(bx + rr * math.cos(a) * 1.2, by + rr * math.sin(a), bz + 0.2 + 0.02 * (k % 2)))
        o = bpy.context.active_object
        o.data.transform(Matrix.Diagonal((1.2, 1.0, 0.55, 1)))
        o.data.materials.append(mat("Stone"))
        for p in o.data.polygons:
            p.use_smooth = True
    box((0.7, 0.54, 0.16), (bx, by, bz + 0.12), "Stone", bevel=0.05)                         # fill bed
    # control box with lamp and cable
    box((0.22, 0.14, 0.32), (0.36, 0.34, 0.33), "Metal_Grey", bevel=0.015)
    box((0.12, 0.02, 0.08), (0.36, 0.265, 0.4), "Sign_Black", bevel=0)
    cyl(0.03, 0.04, (0.32, 0.265, 0.27), "Light_Emissive", verts=12, rot=(math.pi / 2, 0, 0), bevel=0)
    cyl(0.03, 0.04, (0.4, 0.265, 0.27), "Paint_Orange", verts=12, rot=(math.pi / 2, 0, 0), bevel=0)
    beam((0.36, 0.34, 0.17), (0.14, 0.12, 0.17), 0.03, "Rubber", round_=True)
    empty("BinPoint", (bx, by, bz + H + 0.05))
    part("Base", (0, 0, 0))

    # ---- turret: slewing housing with motor, counterweight and shoulder clevis
    cyl(0.32, 0.08, (0, 0, 0.66), "Metal_Grey", verts=32)
    box((0.46, 0.56, 0.3), (0, 0.06, 0.84), "Paint_Yellow", bevel=0.05)
    box((0.48, 0.2, 0.22), (0, 0.38, 0.8), "Metal_Dark", bevel=0.04)                          # counterweight
    cyl(0.08, 0.2, (0.27, 0.05, 0.84), "Metal_Dark", verts=16, rot=(0, math.pi / 2, 0))        # motor
    for k in range(5):
        box((0.05, 0.012, 0.13), (0.39, 0.05 + (k - 2) * 0.03, 0.84), "Metal_Grey", bevel=0)   # cooling fins
    for s in (-1, 1):
        box((0.05, 0.26, 0.3), (s * 0.14, SH.y, SH.z - 0.06), "Paint_Yellow", bevel=0.015)     # clevis plates
    stripes(-0.23, 0.23, -0.225, 0.74, 0.06, 6)
    cyl(0.05, 0.08, (0.12, 0.3, 1.03), "Metal_Dark", verts=12)
    cyl(0.045, 0.07, (0.12, 0.3, 1.1), "Light_Emissive", verts=12, bevel=0)                   # beacon
    part("Turret", (0, 0, 0.62))

    # ---- boom (shoulder -> elbow)
    pin_x(0.05, 0.36, SH)
    for s in (-1, 1):
        cyl(0.075, 0.03, (s * 0.115, SH.y, SH.z), "Metal_Grey", verts=20, rot=(0, math.pi / 2, 0), bevel=0.004)   # pin bosses
        cyl(0.06, 0.03, (s * 0.095, EL.y, EL.z), "Metal_Grey", verts=20, rot=(0, math.pi / 2, 0), bevel=0.004)
    # tapered, slightly bowed box beam: deep at the shoulder, slim at the elbow
    taper_beam(SH + Vector((0, 0.06, 0)), EL + Vector((0, -0.04, 0)), 0.17, 0.24, 0.13, 0.12, "Paint_Yellow", arch=0.07)
    # dark lightening holes on the side plates and a stiffener rib on top
    for s in (-1, 1):
        for t, rr, w in ((0.32, 0.045, 0.16), (0.62, 0.035, 0.145)):
            c = SH + (EL - SH) * t + Vector((s * (w / 2 + 0.003), 0, 0.07 * math.sin(math.pi * t)))
            cyl(rr, 0.008, tuple(c), "Metal_Dark", verts=20, rot=(0, math.pi / 2, 0), bevel=0)
    taper_beam(SH + Vector((0, -0.08, 0.14)), SH + Vector((0, -0.6, 0.14)), 0.05, 0.03, 0.04, 0.025, "Paint_Yellow", segs=2, bevel=0.006)
    # lift cylinder under the boom and the elbow cylinder on top (both ride with the boom)
    hydraulic(SH + Vector((0, -0.1, -0.15)), SH + Vector((0, -0.66, -0.06)), 0.032)
    box((0.07, 0.06, 0.08), tuple(SH + Vector((0, -0.66, -0.03))), "Paint_Yellow", bevel=0.01)           # cylinder lug
    hydraulic(SH + Vector((0, -0.22, 0.19)), EL + Vector((0, 0.1, 0.1)), 0.026)
    box((0.06, 0.06, 0.07), tuple(SH + Vector((0, -0.22, 0.16))), "Paint_Yellow", bevel=0.01)
    # two hoses along the sides, clipped to the beam
    for s in (-1, 1):
        x = s * 0.1
        hose([(x, SH.y + 0.02, SH.z + 0.05), (x, SH.y - 0.3, SH.z + 0.1), (x, EL.y + 0.3, EL.z + 0.07), (x, EL.y + 0.02, EL.z + 0.05)], 0.011)
        for t in (0.3, 0.7):
            c = SH + (EL - SH) * t + Vector((x, 0, 0.06 + 0.04 * math.sin(math.pi * t)))
            box((0.03, 0.02, 0.05), tuple(c), "Metal_Dark", bevel=0)
    part("Boom", tuple(SH))

    # ---- stick (elbow -> wrist)
    pin_x(0.045, 0.3, EL)
    for s in (-1, 1):
        box((0.035, 0.22, 0.18), (s * 0.075, EL.y + 0.02, EL.z), "Paint_Orange", bevel=0.012)    # elbow cheeks
        cyl(0.03, 0.008, tuple(EL + (WR - EL) * 0.45 + Vector((s * 0.058, 0, 0))), "Metal_Dark", verts=16, rot=(0, math.pi / 2, 0), bevel=0)
        box((0.025, 0.12, 0.12), (s * 0.055, WR.y + 0.02, WR.z), "Paint_Orange", bevel=0.008)   # wrist cheeks
    taper_beam(EL + Vector((0, 0.08, 0)), WR + Vector((0, 0.03, 0)), 0.12, 0.15, 0.08, 0.08, "Paint_Orange", arch=-0.02)
    hydraulic(EL + Vector((0, -0.12, 0.1)), WR + Vector((0, 0.16, 0.07)), 0.018)                  # claw cylinder
    hose([(0.055, EL.y + 0.02, EL.z + 0.06), (0.055, EL.y - 0.3, EL.z + 0.05), (0.055, WR.y + 0.08, WR.z + 0.03)], 0.009)
    pin_x(0.04, 0.16, WR)
    part("Stick", tuple(EL))

    # ---- head: swivel hub hanging from the wrist, palm plate for the fingers
    cyl(0.055, 0.1, (WR.x, WR.y, WR.z - 0.06), "Metal_Dark", verts=16)
    cyl(0.03, 0.1, (WR.x, WR.y, WR.z - 0.15), "Metal_Grey", verts=12)
    cyl(0.12, 0.06, (WR.x, WR.y, PALM.z + 0.03), "Paint_Yellow", verts=24, bevel=0.01)
    cyl(0.1, 0.03, (WR.x, WR.y, PALM.z - 0.005), "Metal_Dark", verts=24)
    part("Head", tuple(WR))

    # ---- three fingers, hinge on the palm rim
    for k in range(3):
        a = math.radians(90 + k * 120)
        rad = Vector((math.cos(a), math.sin(a), 0))
        hinge = PALM + rad * FINGER_R
        tangent = Vector((-math.sin(a), math.cos(a), 0))
        beam(hinge - tangent * 0.035, hinge + tangent * 0.035, 0.04, "Metal_Dark", round_=True)
        # a curved talon: four tapering segments bending in towards the centre, hardened tip
        pts = [hinge + rad * (0.075 * math.sin(math.pi * t * 0.8)) + Vector((0, 0, -0.27 * t)) - rad * 0.05 * t * t
               for t in (0, 0.3, 0.6, 0.85, 1.0)]
        for i in range(4):
            w = 0.05 - i * 0.008
            taper_beam(pts[i], pts[i + 1], w, w * 0.8, w - 0.008, (w - 0.008) * 0.8, "Metal_Grey", segs=1, bevel=0.004)
        beam(pts[3], pts[4] + (pts[4] - pts[3]).normalized() * 0.015, 0.03, "Metal_Dark")
        box((0.012, 0.03, 0.06), tuple(hinge + rad * 0.045 + Vector((0, 0, -0.07))), "Metal_Dark", bevel=0.003)   # rib
        part(f"Finger{k}", tuple(hinge))
    empty("ClawTip", tuple(PALM + Vector((0, 0, -0.26))))
    export("Machine_arm")


def build_vac():
    """Saugrohr: a suction pipe on a slewing arm, cyclone separator with a gravel bin at the back."""
    reset()
    sh = Vector((0, 0.0, 1.3))
    l1, l2 = 1.2, 1.05
    el = sh + Vector((0, -l1, 0))
    wr = el + Vector((0, -l2, 0))
    # ---- base
    box((1.2, 2.3, 0.12), (0, 0.5, 0.1), "Metal_Dark", bevel=0.02)
    for x in (-0.57, 0.57):
        box((0.08, 2.35, 0.16), (x, 0.5, 0.09), "Paint_Yellow", bevel=0.015)
    stripes(-0.6, 0.6, -0.66, 0.12, 0.1, 10)
    cyl(0.32, 0.5, (0, 0, 0.41), "Paint_Yellow", verts=32, bevel=0.02)
    cyl(0.38, 0.06, (0, 0, 0.19), "Metal_Grey", verts=32)
    cyl(0.34, 0.04, (0, 0, 0.68), "Metal_Dark", verts=32)
    # cyclone on four legs over the bin
    cy = 1.05
    for (x, y) in ((-0.3, cy - 0.3), (0.3, cy - 0.3), (-0.3, cy + 0.3), (0.3, cy + 0.3)):
        box((0.06, 0.06, 1.3), (x, y, 0.8), "Paint_Yellow", bevel=0.008)
    cyl(0.36, 0.7, (0, cy, 1.65), "Metal_Grey", verts=32, bevel=0.015)
    cyl(0.36, 0.45, (0, cy, 1.08), "Metal_Grey", verts=32, r2=0.08, rot=(math.pi, 0, 0))
    cyl(0.38, 0.05, (0, cy, 2.0), "Metal_Dark", verts=32)
    cyl(0.12, 0.25, (0, cy, 2.12), "Metal_Dark", verts=16)
    cyl(0.14, 0.18, (-0.3, cy - 0.12, 1.78), "Metal_Grey", verts=16, rot=(0, math.pi / 2, 0))     # inlet
    box((0.7, 0.7, 0.04), (0, cy, 0.2), "Paint_Orange", bevel=0.01)                             # bin
    for s in (-1, 1):
        box((0.04, 0.7, 0.38), (s * 0.35, cy, 0.39), "Paint_Orange", bevel=0.01)
        box((0.7, 0.04, 0.38), (0, cy + s * 0.35, 0.39), "Paint_Orange", bevel=0.01)
    box((0.64, 0.64, 0.14), (0, cy, 0.32), "Stone", bevel=0.05)
    # blower with fan grille
    box((0.36, 0.42, 0.36), (0.42, 0.35, 0.36), "Paint_Yellow", bevel=0.03)
    cyl(0.14, 0.04, (0.61, 0.35, 0.38), "Metal_Dark", verts=20, rot=(0, math.pi / 2, 0))
    for k in range(4):
        box((0.01, 0.26, 0.012), (0.635, 0.35, 0.3 + k * 0.05), "Metal_Grey", bevel=0)
    beam((0.42, 0.45, 0.55), (0.25, cy - 0.12, 1.75), 0.1, "Rubber", round_=True)                  # blower hose
    beam((0, 0.0, 0.7), (-0.25, cy - 0.12, 1.7), 0.12, "Rubber", round_=True)                       # suction hose
    empty("BinPoint", (-0.32, cy - 0.12, 1.85))
    part("Base", (0, 0, 0))
    # ---- turret
    cyl(0.33, 0.08, (0, 0, 0.74), "Metal_Grey", verts=32)
    box((0.5, 0.6, 0.36), (0, 0.08, 0.95), "Paint_Yellow", bevel=0.05)
    cyl(0.16, 0.36, (0, 0.33, 0.98), "Metal_Dark", verts=20, rot=(0, math.pi / 2, 0))          # hose drum
    for s in (-1, 1):
        box((0.05, 0.28, 0.34), (s * 0.15, sh.y, sh.z - 0.08), "Paint_Yellow", bevel=0.015)
    stripes(-0.25, 0.25, -0.225, 0.86, 0.06, 6)
    cyl(0.045, 0.07, (0.15, 0.3, 1.2), "Light_Emissive", verts=12, bevel=0)
    part("Turret", (0, 0, 0.7))
    # ---- boom: steel pipe on a yellow truss
    pin_x(0.05, 0.38, sh)
    beam(sh + Vector((0, -0.05, 0.08)), el + Vector((0, 0.08, 0.08)), 0.13, "Metal_Grey", round_=True)
    box((0.14, l1 - 0.1, 0.06), (0, sh.y - l1 / 2, sh.z - 0.04), "Paint_Yellow", bevel=0.015)
    for k in range(5):
        y = sh.y - 0.15 - k * 0.22
        beam((0, y, sh.z - 0.02), (0, y - 0.11, sh.z + 0.08), 0.03, "Paint_Yellow")
    for y in (sh.y - 0.35, sh.y - 0.8):
        cyl(0.08, 0.04, (0, y, sh.z + 0.08), "Metal_Dark", verts=16, rot=(math.pi / 2, 0, 0))   # clamps
    part("Boom", tuple(sh))
    # ---- stick: corrugated hose on a slim arm
    pin_x(0.045, 0.3, el)
    box((0.1, l2 - 0.06, 0.07), (0, el.y - l2 / 2, el.z - 0.05), "Paint_Orange", bevel=0.015)
    n = 14
    for k in range(n + 1):
        y = el.y - 0.05 - k * (l2 - 0.1) / n
        bpy.ops.mesh.primitive_torus_add(major_radius=0.06, minor_radius=0.022, location=(0, 0, 0))
        o = bpy.context.active_object
        o.data.transform(Euler((math.pi / 2, 0, 0)).to_matrix().to_4x4())
        o.location = (0, y, el.z + 0.07)
        o.data.materials.append(mat("Rubber"))
    beam((0, el.y - 0.03, el.z + 0.07), (0, wr.y + 0.05, el.z + 0.07), 0.1, "Rubber", round_=True)
    pin_x(0.04, 0.22, wr)
    part("Stick", tuple(el))
    # ---- head: nozzle pointing down
    cyl(0.07, 0.16, (wr.x, wr.y, wr.z - 0.1), "Metal_Grey", verts=16)
    cyl(0.07, 0.3, (wr.x, wr.y, wr.z - 0.33), "Paint_Orange", verts=20, r2=0.13, rot=(math.pi, 0, 0))
    cyl(0.14, 0.04, (wr.x, wr.y, wr.z - 0.5), "Metal_Dark", verts=24)
    stripes(-0.07, 0.07, wr.y - 0.09, wr.z - 0.25, 0.05, 2, depth=0.01)
    part("Head", tuple(wr))
    empty("ClawTip", (wr.x, wr.y, wr.z - 0.54))
    empty("Vacuum", (0, 0, 0))
    export("Machine_vac")


def build_mini(name="Machine_mini", scale=1.0, paint="Paint_Yellow"):
    """Minibagger on tracks, with a small tipping trailer behind it as the bin."""
    reset()
    sh = Vector((0, -0.55, 1.05))
    l1, l2 = 1.6, 1.3
    el = sh + Vector((0, -l1, 0))
    wr = el + Vector((0, -l2, 0))
    # ---- base: undercarriage, dozer blade, trailer
    for x in (-0.6, 0.6):
        box((0.3, 1.7, 0.36), (x, 0.0, 0.22), "Rubber", bevel=0.06)
        for y in (-0.85, 0.85):
            cyl(0.18, 0.3, (x, y, 0.22), "Rubber", verts=20, rot=(0, math.pi / 2, 0))
        box((0.12, 1.5, 0.16), (x * 0.8, 0.0, 0.26), paint, bevel=0.02)
        for k in range(4):
            cyl(0.07, 0.32, (x, -0.55 + k * 0.37, 0.12), "Metal_Dark", verts=12, rot=(0, math.pi / 2, 0))
        for k in range(18):                                                                  # track pads
            box((0.31, 0.04, 0.03), (x, -0.8 + k * 0.095, 0.415), "Metal_Dark", bevel=0)
    box((0.9, 1.0, 0.22), (0, 0, 0.34), "Metal_Dark", bevel=0.03)
    cyl(0.4, 0.08, (0, 0, 0.48), "Metal_Grey", verts=32)
    box((1.5, 0.12, 0.34), (0, -1.12, 0.22), paint, bevel=0.04)                          # blade
    box((1.5, 0.04, 0.05), (0, -1.19, 0.06), "Metal_Grey", bevel=0)
    for x in (-0.35, 0.35):
        beam((x, -1.05, 0.25), (x, -0.5, 0.32), 0.08, paint)
    # trailer
    ty = 1.75
    beam((0, 0.8, 0.3), (0, ty - 0.45, 0.42), 0.08, "Metal_Dark")
    box((1.1, 0.95, 0.06), (0, ty, 0.48), "Paint_Orange", bevel=0.01)
    for s in (-1, 1):
        box((0.05, 0.95, 0.4), (s * 0.55, ty, 0.7), "Paint_Orange", bevel=0.01)
        box((1.1, 0.05, 0.4), (0, ty + s * 0.475, 0.7), "Paint_Orange", bevel=0.01)
        cyl(0.24, 0.16, (s * 0.66, ty, 0.24), "Rubber", verts=20, rot=(0, math.pi / 2, 0))
        cyl(0.12, 0.17, (s * 0.66, ty, 0.24), "Metal_Grey", verts=12, rot=(0, math.pi / 2, 0))
    box((1.0, 0.85, 0.2), (0, ty, 0.6), "Stone", bevel=0.06)
    empty("BinPoint", (0, ty, 1.05))
    part("Base", (0, 0, 0))
    # ---- turret: upper structure with cab, engine hood, counterweight
    box((1.25, 1.35, 0.22), (0, 0.05, 0.63), paint, bevel=0.05)
    box((1.2, 0.45, 0.5), (0, 0.5, 0.95), paint, bevel=0.07)                             # engine hood
    box((1.25, 0.25, 0.42), (0, 0.78, 0.72), "Metal_Dark", bevel=0.06)                            # counterweight
    for k in range(5):
        box((0.6, 0.02, 0.02), (0.15, 0.4 + k * 0.05, 1.205), "Metal_Dark", bevel=0)              # hood grille
    cx = -0.25
    for (x, y) in ((cx - 0.3, -0.42), (cx + 0.3, -0.42), (cx - 0.3, 0.2), (cx + 0.3, 0.2)):
        box((0.06, 0.06, 1.0), (x, y, 1.24), paint, bevel=0.01)                          # cab posts
    box((0.7, 0.72, 0.08), (cx, -0.11, 1.76), paint, bevel=0.03)                         # roof
    box((0.56, 0.02, 0.8), (cx, -0.42, 1.22), "Glass", bevel=0)
    box((0.02, 0.56, 0.8), (cx - 0.3, -0.11, 1.22), "Glass", bevel=0)
    box((0.02, 0.56, 0.8), (cx + 0.3, -0.11, 1.22), "Glass", bevel=0)
    box((0.38, 0.35, 0.3), (cx, 0.0, 0.89), "Metal_Dark", bevel=0.04)                             # seat
    cyl(0.04, 0.35, (0.45, 0.55, 1.35), "Metal_Dark", verts=12)                                    # exhaust
    cyl(0.05, 0.08, (cx + 0.25, 0.15, 1.84), "Light_Emissive", verts=12, bevel=0)
    for s in (-1, 1):
        box((0.06, 0.4, 0.42), (s * 0.12, sh.y + 0.05, sh.z - 0.15), paint, bevel=0.015)  # swing bracket
    stripes(-0.62, 0.62, 0.92, 0.72, 0.08, 10)
    part("Turret", (0, 0, 0.5))
    # ---- boom: banana shape (pivots stay on one horizontal line)
    pin_x(0.06, 0.32, sh)
    mid = sh + Vector((0, -l1 * 0.45, 0.3))
    beam(sh, mid, 0.2, paint, bevel=0.03)
    beam(mid, el, 0.18, paint, bevel=0.03)
    beam(sh + Vector((0, -0.15, 0.15)), mid + Vector((0, 0.1, 0.16)), 0.09, "Metal_Dark", round_=True)
    beam(mid + Vector((0, 0.1, 0.16)), mid + Vector((0, -0.4, 0.13)), 0.04, "Metal_Grey", round_=True)
    beam(sh + Vector((0.1, 0, 0.05)), el + Vector((0.1, 0.1, 0.08)), 0.025, "Rubber", round_=True)
    part("Boom", tuple(sh))
    # ---- stick
    pin_x(0.05, 0.28, el)
    box((0.14, l2 + 0.1, 0.16), (0, el.y - l2 / 2 + 0.05, el.z), paint, bevel=0.03)
    beam((0, el.y + 0.1, el.z + 0.14), (0, el.y - 0.5, el.z + 0.12), 0.07, "Metal_Dark", round_=True)
    beam((0, el.y - 0.5, el.z + 0.12), (0, wr.y + 0.2, el.z + 0.1), 0.035, "Metal_Grey", round_=True)
    pin_x(0.045, 0.24, wr)
    part("Stick", tuple(el))
    # ---- bucket (curls)
    bw = 0.48
    box((bw, 0.06, 0.34), (0, wr.y + 0.02, wr.z - 0.2), "Metal_Dark", bevel=0.015)               # back plate
    box((bw, 0.32, 0.05), (0, wr.y - 0.13, wr.z - 0.38), "Metal_Dark", bevel=0.015)              # floor
    for s in (-1, 1):
        box((0.04, 0.34, 0.36), (s * bw / 2, wr.y - 0.12, wr.z - 0.21), paint, bevel=0.01)
    for k in range(4):
        x = -bw / 2 + 0.07 + k * (bw - 0.14) / 3
        beam((x, wr.y - 0.28, wr.z - 0.38), (x, wr.y - 0.38, wr.z - 0.42), 0.04, "Metal_Grey")    # teeth
    box((0.14, 0.12, 0.1), (0, wr.y + 0.02, wr.z - 0.02), paint, bevel=0.02)
    box((bw - 0.06, 0.26, 0.1), (0, wr.y - 0.12, wr.z - 0.3), "Stone", bevel=0.04)
    part("Head", tuple(wr))
    empty("ClawTip", (wr.x, wr.y - 0.3, wr.z - 0.42))
    empty("Curl", (0, 0, 0))
    scale_all(scale)
    export(name)


def build_excavator(name, scale, paint, heavy=False):
    """Crawler excavator (Bagger / Grossbagger): same joints as the minibagger rig (Base/Turret/Boom/Stick/Head,
    pivots on one line), but a real excavator build - track frame with rollers, heavy counterweight, engine
    hood with handrails, hydraulic cylinders on boom, stick and bucket, a wide digging bucket - and a roll-off
    skip next to it as the bin. heavy: raised cab, walkways, twin boom cylinders, rock bucket."""
    reset()
    sh = Vector((0, -0.55, 1.05))
    l1, l2 = 1.6, 1.3
    el = sh + Vector((0, -l1, 0))
    wr = el + Vector((0, -l2, 0))
    # ---- base: crawler undercarriage + roll-off skip behind
    gauge = 1.3 if heavy else 1.2
    for x in (-gauge / 2, gauge / 2):
        box((0.34, 2.0, 0.38), (x, 0.05, 0.23), "Rubber", bevel=0.07)
        for y in (-0.95, 1.05):
            cyl(0.2, 0.34, (x, y, 0.23), "Rubber", verts=24, rot=(0, math.pi / 2, 0))
            cyl(0.13, 0.36, (x, y, 0.23), "Metal_Dark", verts=16, rot=(0, math.pi / 2, 0))   # idler / sprocket
        box((0.14, 1.8, 0.2), (x * 0.78, 0.05, 0.28), paint, bevel=0.02)                       # track frame
        for k in range(5):
            cyl(0.075, 0.36, (x, -0.7 + k * 0.36, 0.12), "Metal_Dark", verts=12, rot=(0, math.pi / 2, 0))
        for k in range(2):
            cyl(0.06, 0.2, (x, -0.35 + k * 0.7, 0.39), "Metal_Dark", verts=10, rot=(0, math.pi / 2, 0))   # carrier rollers
        for k in range(22):
            box((0.35, 0.045, 0.035), (x, -0.98 + k * 0.096, 0.425), "Metal_Dark", bevel=0)              # pads
    box((0.95, 1.1, 0.24), (0, 0.05, 0.36), "Metal_Dark", bevel=0.03)
    cyl(0.45, 0.09, (0, 0, 0.52), "Metal_Grey", verts=36)                                              # slew ring
    ty = 2.15
    box((1.3, 1.35, 0.08), (0, ty, 0.12), "Metal_Dark", bevel=0.01)                                    # skip floor frame
    for s in (-1, 1):
        box((0.06, 1.35, 0.62), (s * 0.65, ty, 0.45), "Paint_Orange", bevel=0.01)
        box((1.3, 0.06, 0.62 if s > 0 else 0.5), (0, ty + s * 0.675, 0.45 if s > 0 else 0.39), "Paint_Orange", bevel=0.01)
        for k in range(3):
            box((0.03, 0.06, 0.55), (s * 0.69, ty - 0.45 + k * 0.45, 0.45), "Paint_Orange", bevel=0)    # stiffeners
    box((0.3, 0.12, 0.2), (0, ty + 0.73, 0.72), "Metal_Dark", bevel=0.02)                              # hook bar
    box((1.18, 1.2, 0.22), (0, ty, 0.55), "Stone", bevel=0.07)
    empty("BinPoint", (0, ty, 1.0))
    part("Base", (0, 0, 0))
    # ---- turret
    box((1.35, 1.5, 0.24), (0, 0.1, 0.68), paint, bevel=0.05)
    box((1.3, 0.55, 0.55), (0, 0.55, 1.05), paint, bevel=0.06)                                         # engine hood
    box((1.38, 0.32, 0.5), (0, 0.9, 0.82), "Metal_Dark", bevel=0.08)                                   # counterweight
    box((1.4, 0.06, 0.06), (0, 1.07, 0.98), "Sign_Yellow", bevel=0)                                    # reflector strip
    for k in range(6):
        box((0.7, 0.025, 0.02), (0.2, 0.35 + k * 0.06, 1.335), "Metal_Dark", bevel=0)                 # grille
    cyl(0.045, 0.45, (0.5, 0.7, 1.5), "Metal_Dark", verts=12)                                          # exhaust
    cyl(0.06, 0.06, (0.5, 0.7, 1.74), "Metal_Dark", verts=12, bevel=0)
    for x in (-0.62, 0.62):                                                                            # handrails on the hood
        beam((x, 0.3, 1.34), (x, 0.3, 1.6), 0.03, "Paint_Yellow")
        beam((x, 0.8, 1.34), (x, 0.8, 1.6), 0.03, "Paint_Yellow")
        beam((x, 0.3, 1.6), (x, 0.8, 1.6), 0.03, "Paint_Yellow")
    cx, cz = -0.3, (0.2 if heavy else 0.0)
    if heavy:
        box((0.8, 0.85, 0.2), (cx, -0.12, 0.9), "Metal_Dark", bevel=0.02)                              # cab riser
        box((0.4, 1.3, 0.04), (0.45, -0.05, 0.82), "Metal_Grey", bevel=0)                             # walkway
        for y in (-0.6, -0.05, 0.5):
            beam((0.66, y, 0.82), (0.66, y, 1.2), 0.025, "Paint_Yellow")
        beam((0.66, -0.6, 1.2), (0.66, 0.5, 1.2), 0.025, "Paint_Yellow")
    for (x, y) in ((cx - 0.33, -0.48), (cx + 0.33, -0.48), (cx - 0.33, 0.22), (cx + 0.33, 0.22)):
        box((0.06, 0.06, 1.05), (x, y, 1.3 + cz), paint, bevel=0.01)
    box((0.78, 0.8, 0.08), (cx, -0.13, 1.85 + cz), paint, bevel=0.03)
    box((0.62, 0.02, 0.85), (cx, -0.48, 1.27 + cz), "Glass", bevel=0)
    box((0.02, 0.64, 0.85), (cx - 0.33, -0.13, 1.27 + cz), "Glass", bevel=0)
    box((0.02, 0.64, 0.85), (cx + 0.33, -0.13, 1.27 + cz), "Glass", bevel=0)
    box((0.66, 0.06, 0.12), (cx, -0.5, 1.75 + cz), "Metal_Dark", bevel=0.01)                          # sun visor
    box((0.4, 0.38, 0.32), (cx, 0.0, 0.95 + cz), "Metal_Dark", bevel=0.04)                            # seat
    for s in (-1, 1):
        cyl(0.05, 0.08, (cx + s * 0.25, -0.5, 1.92 + cz), "Light_Emissive", verts=12, bevel=0)        # work lights
    cyl(0.06, 0.1, (cx + 0.2, 0.15, 1.94 + cz), "Paint_Orange", verts=12, bevel=0)                    # beacon
    for s in (-1, 1):
        box((0.07, 0.45, 0.46), (s * 0.13, sh.y + 0.05, sh.z - 0.15), paint, bevel=0.015)            # boom foot
    stripes(-0.66, 0.66, 1.04, 0.85, 0.09, 12)
    part("Turret", (0, 0, 0.5))
    # ---- boom: box-section banana boom with hydraulic cylinders
    pin_x(0.07, 0.36, sh)
    mid = sh + Vector((0, -l1 * 0.45, 0.34))
    beam(sh, mid, 0.24, paint, bevel=0.03)
    beam(mid, el, 0.21, paint, bevel=0.03)
    for s in ((-0.15, 0.15) if heavy else (0.0,)):
        base_pt = sh + Vector((s, 0.1, -0.35))
        beam(base_pt, mid + Vector((s, 0.15, -0.05)), 0.1, "Metal_Dark", round_=True)                 # boom cylinder
        beam(mid + Vector((s, 0.15, -0.05)), mid + Vector((s, -0.25, -0.08)), 0.05, "Metal_Grey", round_=True)
    beam(mid + Vector((0, 0.05, 0.18)), el + Vector((0, 0.35, 0.28)), 0.09, "Metal_Dark", round_=True)   # stick cylinder
    beam(el + Vector((0, 0.35, 0.28)), el + Vector((0, 0.05, 0.25)), 0.045, "Metal_Grey", round_=True)
    beam(sh + Vector((0.12, 0, 0.08)), el + Vector((0.12, 0.1, 0.1)), 0.03, "Rubber", round_=True)     # hoses
    beam(sh + Vector((-0.12, 0, 0.08)), el + Vector((-0.12, 0.1, 0.1)), 0.03, "Rubber", round_=True)
    part("Boom", tuple(sh))
    # ---- stick with bucket cylinder
    pin_x(0.06, 0.32, el)
    box((0.17, l2 + 0.15, 0.2), (0, el.y - l2 / 2 + 0.05, el.z), paint, bevel=0.03)
    beam((0, el.y + 0.12, el.z + 0.17), (0, el.y - 0.55, el.z + 0.14), 0.08, "Metal_Dark", round_=True)
    beam((0, el.y - 0.55, el.z + 0.14), (0, wr.y + 0.25, el.z + 0.11), 0.04, "Metal_Grey", round_=True)
    pin_x(0.055, 0.28, wr)
    part("Stick", tuple(el))
    # ---- bucket: wide digging bucket (heavy: rock bucket with side cutters)
    bw = 0.72 if heavy else 0.62
    box((bw, 0.07, 0.42), (0, wr.y + 0.03, wr.z - 0.23), "Metal_Dark", bevel=0.02)
    box((bw, 0.4, 0.06), (0, wr.y - 0.16, wr.z - 0.45), "Metal_Dark", bevel=0.02)
    for s in (-1, 1):
        box((0.05, 0.42, 0.44), (s * bw / 2, wr.y - 0.15, wr.z - 0.24), paint, bevel=0.01)
        if heavy:
            box((0.04, 0.16, 0.12), (s * (bw / 2 + 0.02), wr.y - 0.33, wr.z - 0.42), "Metal_Grey", bevel=0)   # side cutters
    box((bw, 0.05, 0.05), (0, wr.y - 0.35, wr.z - 0.47), "Metal_Grey", bevel=0)                         # cutting edge
    teeth = 6 if heavy else 5
    for k in range(teeth):
        x = -bw / 2 + 0.07 + k * (bw - 0.14) / (teeth - 1)
        beam((x, wr.y - 0.34, wr.z - 0.46), (x, wr.y - 0.47, wr.z - 0.5), 0.05, "Metal_Grey")
    box((0.18, 0.14, 0.12), (0, wr.y + 0.03, wr.z - 0.02), paint, bevel=0.02)
    box((bw - 0.08, 0.32, 0.12), (0, wr.y - 0.15, wr.z - 0.36), "Stone", bevel=0.05)
    part("Head", tuple(wr))
    empty("ClawTip", (wr.x, wr.y - 0.38, wr.z - 0.5))
    empty("Curl", (0, 0, 0))
    scale_all(scale)
    export(name)


def crawler(w, l, h, gauge, paint):
    """Two tracks with rollers, centred on the origin, along Y."""
    for x in (-gauge / 2, gauge / 2):
        box((w, l, h), (x, 0, h / 2 + 0.02), "Rubber", bevel=h * 0.18)
        for y in (-l / 2, l / 2):
            cyl(h / 2, w, (x, y, h / 2 + 0.02), "Rubber", verts=20, rot=(0, math.pi / 2, 0))
        box((w * 0.4, l * 0.85, h * 0.4), (x * 0.82, 0, h * 0.55), paint, bevel=0.03)
        for k in range(5):
            cyl(h * 0.18, w + 0.02, (x, -l * 0.38 + k * l * 0.19, h * 0.3), "Metal_Dark", verts=12, rot=(0, math.pi / 2, 0))
        n = int(l / 0.22)
        for k in range(n):
            box((w + 0.01, 0.06, 0.04), (x, -l / 2 + (k + 0.5) * l / n, h + 0.03), "Metal_Dark", bevel=0)


def hopper(cx, cy, w, d, h, paint="Concrete"):
    """Open bunker: three walls + floor, open towards -Y."""
    box((w, d, 0.15), (cx, cy, 0.075), paint, bevel=0.03)
    box((w, 0.25, h), (cx, cy + d / 2, h / 2), paint, bevel=0.04)
    for s in (-1, 1):
        box((0.25, d, h), (cx + s * w / 2, cy, h / 2), paint, bevel=0.04)
    for k in range(int(w / 0.6)):
        box((0.3, 0.05, 0.15), (cx - w / 2 + 0.3 + k * 0.6, cy + d / 2 - 0.15, h - 0.2), "Sign_Black" if k % 2 else "Sign_Yellow", bevel=0)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(0, 0, 0))
    o = bpy.context.active_object
    o.data.transform(Matrix.Diagonal((w * 0.42, d * 0.42, h * 0.5, 1)))
    o.location = (cx, cy + d * 0.1, 0.1)
    o.data.materials.append(mat("Stone"))
    for p in o.data.polygons:
        p.use_smooth = True


def build_loader():
    """Radlader: concrete bunker (Base) + a wheel loader that drives out (Body, LiftArm, Bucket, Wheel0..3)."""
    reset()
    hopper(0, 0.6, 3.6, 2.6, 1.5)
    sign = box((1.4, 0.06, 0.5), (0, 1.97, 1.75), "Paint_Yellow", bevel=0.02)
    empty("BinPoint", (0, 0.6, 1.9))
    part("Base", (0, 0, 0))
    vy = -4.2                                   # home: in front of the bunker, facing it (+Y)
    # body (built facing -Y, the rig turns it)
    box((1.6, 2.0, 0.9), (0, vy + 1.0, 1.25), "Paint_Yellow", bevel=0.12)          # rear frame/engine
    box((1.5, 1.2, 0.5), (0, vy + 1.4, 1.95), "Paint_Yellow", bevel=0.1)           # hood
    box((1.3, 1.2, 1.3), (0, vy - 0.1, 2.25), "Paint_Yellow", bevel=0.06)          # cab
    box((1.36, 1.0, 0.85), (0, vy - 0.1, 2.35), "Glass", bevel=0.03)
    box((1.45, 1.4, 0.1), (0, vy - 0.1, 2.95), "Paint_Yellow", bevel=0.03)
    box((1.4, 1.4, 0.7), (0, vy - 1.0, 1.05), "Paint_Yellow", bevel=0.1)           # front frame
    box((1.65, 0.35, 0.6), (0, vy + 2.05, 1.05), "Metal_Dark", bevel=0.08)         # counterweight
    cyl(0.07, 0.6, (0.5, vy + 1.6, 2.4), "Metal_Dark", verts=12)
    cyl(0.09, 0.12, (-0.45, vy + 0.3, 3.05), "Light_Emissive", verts=12, bevel=0)
    stripes(-0.8, 0.8, vy + 2.24, 1.05, 0.12, 8)
    part("Body", (0, vy, 0))
    for i, (x, y) in enumerate(((-0.95, vy - 0.9), (0.95, vy - 0.9), (-0.95, vy + 1.3), (0.95, vy + 1.3))):
        cyl(0.62, 0.48, (x, y, 0.62), "Rubber", verts=28, rot=(0, math.pi / 2, 0), bevel=0.06)
        cyl(0.34, 0.5, (x, y, 0.62), "Paint_Yellow", verts=16, rot=(0, math.pi / 2, 0))
        for k in range(8):
            a = k / 8 * math.tau
            box((0.5, 0.12, 0.08), (x, y + 0.6 * math.cos(a), 0.62 + 0.6 * math.sin(a)), "Rubber", bevel=0.02)
        part(f"Wheel{i}", (x, y, 0.62))
    piv = Vector((0, vy - 0.9, 1.55))
    for s in (-0.55, 0.55):
        beam((s, piv.y, piv.z), (s, piv.y - 1.8, 0.8), 0.2, "Paint_Yellow", bevel=0.03)
    beam((0, piv.y - 0.2, piv.z - 0.1), (0, piv.y - 1.4, 0.95), 0.12, "Metal_Dark", round_=True)
    box((1.3, 0.15, 0.15), (0, piv.y - 1.0, 1.12), "Paint_Yellow", bevel=0.03)
    pin_x(0.08, 1.4, piv)
    part("LiftArm", tuple(piv))
    bp = Vector((0, piv.y - 1.8, 0.8))
    box((2.3, 0.1, 0.8), (0, bp.y - 0.05, bp.z - 0.2), "Metal_Dark", bevel=0.03)
    box((2.3, 0.8, 0.08), (0, bp.y - 0.42, bp.z - 0.58), "Metal_Dark", bevel=0.03)
    for s in (-1, 1):
        box((0.08, 0.8, 0.7), (s * 1.12, bp.y - 0.4, bp.z - 0.25), "Paint_Yellow", bevel=0.02)
    box((2.3, 0.12, 0.05), (0, bp.y - 0.84, bp.z - 0.6), "Metal_Grey", bevel=0)
    box((2.1, 0.6, 0.22), (0, bp.y - 0.4, bp.z - 0.45), "Stone", bevel=0.08)
    pin_x(0.07, 1.3, bp)
    part("Bucket", tuple(bp))
    empty("Loader", (0, 0, 0))
    export("Machine_loader")


def lattice(a, b, w, paint, n):
    """Lattice boom between a and b (four chords + diagonals)."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    side = Vector((1, 0, 0))
    up = d.cross(side).normalized()
    for sx in (-1, 1):
        for su in (-1, 1):
            o = side * sx * w / 2 + up * su * w / 2
            beam(a + o, b + o * 0.45, 0.07, paint)
    for k in range(n):
        p0 = a.lerp(b, k / n)
        p1 = a.lerp(b, (k + 1) / n)
        f0 = 1 - 0.55 * k / n
        f1 = 1 - 0.55 * (k + 1) / n
        for sx in (-1, 1):
            beam(p0 + side * sx * w / 2 * f0 + up * w / 2 * f0, p1 + side * sx * w / 2 * f1 - up * w / 2 * f1, 0.035, paint)
        beam(p0 - side * w / 2 * f0 + up * w / 2 * f0, p1 + side * w / 2 * f1 + up * w / 2 * f1, 0.035, paint)


def build_drag():
    """Seilbagger (dragline): crawler, house with a long lattice boom, bucket on ropes."""
    reset()
    crawler(0.8, 4.2, 0.9, 3.2, "Metal_Dark")
    box((2.6, 3.0, 0.4), (0, 0, 1.1), "Metal_Dark", bevel=0.05)
    cyl(1.4, 0.15, (0, 0, 1.35), "Metal_Grey", verts=40)
    hopper(-5.2, 1.0, 3.0, 2.6, 1.4)
    empty("BinPoint", (-5.2, 1.0, 1.9))
    part("Base", (0, 0, 0))
    box((3.4, 4.2, 2.2), (0, 0.6, 2.55), "Paint_Orange", bevel=0.12)
    box((1.4, 1.4, 1.3), (1.0, -1.8, 2.3), "Paint_Orange", bevel=0.08)            # cab
    box((1.45, 1.2, 0.8), (1.0, -1.85, 2.45), "Glass", bevel=0.03)
    box((3.5, 0.6, 1.1), (0, 2.85, 2.1), "Metal_Dark", bevel=0.08)                # counterweight
    for s in (-1, 1):
        beam((s * 1.2, 1.8, 3.6), (0, 0.6, 6.2), 0.16, "Paint_Yellow")            # A-frame
        beam((s * 1.2, -0.4, 3.6), (0, 0.6, 6.2), 0.16, "Paint_Yellow")
    for k in range(6):
        box((0.06, 0.8, 0.5), (1.72, 0.0 + k * 0.4, 2.7), "Metal_Grey", bevel=0)      # vents
    foot = Vector((0, -1.6, 2.0))
    tip = foot + Vector((0, -9.5, 6.5))
    lattice(foot, tip, 0.9, "Paint_Yellow", 10)
    cyl(0.35, 0.3, tuple(tip), "Metal_Dark", verts=20, rot=(0, math.pi / 2, 0))        # sheave
    beam((0, 0.6, 6.2), tuple(tip), 0.05, "Metal_Dark", round_=True)                 # pendant ropes
    stripes(-1.7, 1.7, -1.51, 1.55, 0.18, 12)
    empty("BoomTip", tuple(tip + Vector((0, 0, -0.3))))
    empty("Fairlead", tuple(foot + Vector((0, -0.4, -0.3))))
    part("Turret", (0, 0, 1.4))
    bk = tip + Vector((0, 0, -3.5))
    box((1.6, 0.12, 0.9), (0, bk.y + 0.75, bk.z - 0.55), "Metal_Dark", bevel=0.03)
    box((1.6, 1.5, 0.1), (0, bk.y, bk.z - 1.0), "Metal_Dark", bevel=0.03)
    for s in (-1, 1):
        box((0.1, 1.5, 0.9), (s * 0.8, bk.y, bk.z - 0.55), "Paint_Orange", bevel=0.02)
        beam((s * 0.8, bk.y - 0.6, bk.z - 0.2), (0, bk.y - 0.2, bk.z + 0.35), 0.05, "Metal_Grey", round_=True)
    for k in range(5):
        x = -0.64 + k * 0.32
        beam((x, bk.y - 0.75, bk.z - 1.0), (x, bk.y - 0.98, bk.z - 1.05), 0.08, "Metal_Grey")
    box((1.4, 1.2, 0.35), (0, bk.y + 0.05, bk.z - 0.8), "Stone", bevel=0.1)
    part("Bucket", tuple(bk + Vector((0, 0, 0.35))))
    empty("Dragline", (0, 0, 0))
    export("Machine_drag")


def build_wheel():
    """Schaufelradbagger: crawler, house with counter-boom, wheel boom (pitch) and a spinning bucket wheel."""
    reset()
    crawler(1.0, 5.0, 1.0, 4.0, "Metal_Dark")
    box((3.4, 3.6, 0.5), (0, 0, 1.25), "Metal_Dark", bevel=0.05)
    cyl(1.7, 0.18, (0, 0, 1.55), "Metal_Grey", verts=40)
    hopper(0, 6.2, 3.4, 2.8, 1.6)
    empty("BinPoint", (0, 6.0, 2.1))
    part("Base", (0, 0, 0))
    box((3.6, 4.4, 2.6), (0, 0.6, 2.95), "Paint_Yellow", bevel=0.12)
    box((1.4, 1.4, 1.2), (1.6, -1.9, 3.6), "Paint_Yellow", bevel=0.08)
    box((1.45, 1.2, 0.75), (1.6, -1.95, 3.7), "Glass", bevel=0.03)
    lattice((0, 2.6, 3.4), (0, 8.2, 4.6), 1.1, "Paint_Yellow", 6)                  # counter boom
    box((2.4, 1.6, 1.6), (0, 8.6, 4.0), "Metal_Dark", bevel=0.1)                   # counterweight
    beam((0, 8.4, 5.0), (0, 0.6, 9.0), 0.08, "Metal_Dark", round_=True)
    for s in (-1, 1):
        beam((s * 1.0, 1.6, 4.2), (0, 0.6, 9.0), 0.25, "Paint_Yellow")             # mast
    beam((0, 0.6, 9.0), (0, -6.0, 6.0), 0.06, "Metal_Dark", round_=True)          # boom stay
    stripes(-1.8, 1.8, -1.61, 1.95, 0.2, 12)
    part("Turret", (0, 0, 1.6))
    piv = Vector((0, -1.6, 3.4))
    L = 7.2
    end = piv + Vector((0, -L, 0))
    lattice(piv, end, 1.3, "Paint_Yellow", 9)
    box((0.7, L, 0.12), (0, piv.y - L / 2, piv.z + 0.05), "Rubber", bevel=0.01)     # conveyor belt
    for k in range(12):
        cyl(0.07, 0.75, (0, piv.y - 0.3 - k * L / 12, piv.z - 0.05), "Metal_Grey", verts=10, rot=(0, math.pi / 2, 0))
    pin_x(0.25, 1.6, piv)
    empty("Hub", tuple(end))
    part("Boom", tuple(piv))
    R = 2.2
    cyl(0.3, 1.0, tuple(end), "Metal_Dark", verts=20, rot=(0, math.pi / 2, 0))
    for s in (-0.45, 0.45):
        bpy.ops.mesh.primitive_torus_add(major_radius=R - 0.25, minor_radius=0.12, location=(0, 0, 0))
        o = bpy.context.active_object
        o.data.transform(Euler((0, math.pi / 2, 0)).to_matrix().to_4x4())
        o.location = (s, end.y, end.z)
        o.data.materials.append(mat("Paint_Orange"))
    for k in range(10):
        a = k / 10 * math.tau
        c, sn = math.cos(a), math.sin(a)
        beam((0, end.y, end.z), (0, end.y + c * (R - 0.3), end.z + sn * (R - 0.3)), 0.12, "Paint_Orange")
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0))
        o = bpy.context.active_object
        o.data.transform(Matrix.Diagonal((1.1, 0.75, 0.55, 1)))
        o.data.transform(Euler((a, 0, 0)).to_matrix().to_4x4())
        o.location = (0, end.y + c * R, end.z + sn * R)
        o.data.materials.append(mat("Metal_Dark"))
        finish(o, 0.05)
    part("Wheel", tuple(end))
    empty("WheelDig", (0, 0, 0))
    export("Machine_wheel")


def build_blast():
    """Sprengstelle: drill rig with a tilting mast, explosives crates, detonator, warning fence."""
    reset()
    crawler(0.5, 2.6, 0.6, 1.8, "Metal_Dark")
    box((1.9, 2.6, 0.9), (0, 0.4, 1.1), "Paint_Orange", bevel=0.1)
    box((1.0, 1.0, 1.1), (0.4, 1.1, 2.1), "Paint_Orange", bevel=0.06)
    box((1.05, 0.8, 0.7), (0.4, 1.1, 2.2), "Glass", bevel=0.03)
    for k, (x, y) in enumerate(((2.0, 1.6), (2.0, 2.3), (2.6, 1.9))):
        box((0.6, 0.45, 0.4), (x, y, 0.2 + (0.4 if k == 2 else 0)), "Wood", bevel=0.02)
        box((0.4, 0.02, 0.2), (x, y - 0.23, 0.22 + (0.4 if k == 2 else 0)), "Paint_Orange", bevel=0)
    box((0.35, 0.3, 0.3), (-1.6, 2.0, 0.15), "Paint_Yellow", bevel=0.02)            # detonator
    beam((-1.6, 2.0, 0.3), (-1.6, 2.0, 0.65), 0.04, "Metal_Dark")
    box((0.3, 0.06, 0.06), (-1.6, 2.0, 0.66), "Metal_Dark", bevel=0)
    for k in range(8):                                                             # barrier posts with tape
        a = math.radians(-60 + k * 17)
        x, y = 3.6 * math.sin(a), 3.6 * math.cos(a) + 0.4
        cyl(0.05, 1.0, (x, y, 0.5), "Paint_Orange", verts=8)
    cyl(0.12, 0.3, (-0.6, 1.5, 1.7), "Light_Emissive", verts=12, bevel=0)
    empty("BinPoint", (2.2, 1.9, 1.0))
    part("Base", (0, 0, 0))
    piv = Vector((0, -0.9, 1.4))
    box((0.35, 0.35, 5.0), (0, piv.y - 0.25, piv.z + 2.3), "Paint_Yellow", bevel=0.03)
    for k in range(10):
        box((0.38, 0.38, 0.04), (0, piv.y - 0.25, piv.z + 0.3 + k * 0.45), "Metal_Dark", bevel=0)
    cyl(0.07, 4.6, (0, piv.y - 0.5, piv.z + 2.2), "Metal_Grey", verts=12)            # drill rod
    box((0.5, 0.5, 0.5), (0, piv.y - 0.45, piv.z + 4.5), "Metal_Dark", bevel=0.05)  # rotary head
    pin_x(0.1, 0.8, piv)
    part("Mast", tuple(piv))
    empty("Blast", (0, 0, 0))
    export("Machine_blast")


def build_laser():
    """Abbau-Laser: pad with power cells, yaw turret, pitched barrel with coils; collector hopper behind."""
    reset()
    cyl(2.0, 0.3, (0, 0, 0.15), "Concrete", verts=48, bevel=0.04)
    cyl(1.0, 0.9, (0, 0, 0.75), "Metal_Dark", verts=32, bevel=0.04)
    for k in range(6):
        a = k / 6 * math.tau
        x, y = 1.55 * math.cos(a), 1.55 * math.sin(a)
        box((0.4, 0.4, 0.8), (x, y, 0.7), "Metal_Grey", bevel=0.05)
        box((0.25, 0.42, 0.5), (x, y, 0.75), "Light_Emissive", bevel=0)
    hopper(0, 3.6, 2.4, 2.0, 1.2, "Metal_Grey")
    empty("BinPoint", (0, 3.5, 1.6))
    part("Base", (0, 0, 0))
    box((1.6, 1.8, 1.0), (0, 0.2, 1.75), "Metal_Grey", bevel=0.15)
    box((1.7, 0.6, 0.6), (0, 1.0, 1.7), "Metal_Dark", bevel=0.1)
    for s in (-1, 1):
        box((0.2, 1.0, 1.3), (s * 0.7, -0.4, 2.4), "Metal_Grey", bevel=0.05)
    cyl(0.1, 0.2, (0.5, 0.9, 2.35), "Light_Emissive", verts=12, bevel=0)
    part("Turret", (0, 0, 1.25))
    piv = Vector((0, -0.4, 2.6))
    cyl(0.35, 1.2, tuple(piv), "Metal_Dark", verts=24, rot=(0, math.pi / 2, 0))
    cyl(0.28, 2.6, (0, piv.y - 1.3, piv.z), "Metal_Grey", verts=24, rot=(math.pi / 2, 0, 0))
    for k in range(5):
        cyl(0.36, 0.14, (0, piv.y - 0.6 - k * 0.42, piv.z), "Light_Emissive", verts=24, rot=(math.pi / 2, 0, 0))
    cyl(0.2, 0.3, (0, piv.y - 2.75, piv.z), "Metal_Dark", verts=20, rot=(math.pi / 2, 0, 0), r2=0.12)
    empty("Muzzle", (0, piv.y - 2.95, piv.z))
    part("Barrel", tuple(piv))
    empty("Laser", (0, 0, 0))
    export("Machine_laser")


# ----------------------------------------------------------------------------------------------- processing stations
# docs/plan/11_VERARBEITUNG.md. Each is one FBX (Station_<id>.fbx) with a static "Base", moving parts with their pivot
# on the axis, and empties "In" (where the belt drops stones in) and "Out" (where the processed stones leave).
# Blender -Y = Unity +Z (front = the side the player usually sees, belt comes in from the back = +Y).

def legs(w, d, h, paint, inset=0.1):
    for sx in (-1, 1):
        for sy in (-1, 1):
            box((0.16, 0.16, h), (sx * (w / 2 - inset), sy * (d / 2 - inset), h / 2), paint, bevel=0.02)
            box((0.4, 0.4, 0.06), (sx * (w / 2 - inset), sy * (d / 2 - inset), 0.03), "Concrete", bevel=0.01)   # footing
    for sy in (-1, 1):
        beam((-(w / 2 - inset), sy * (d / 2 - inset), h * 0.35), ((w / 2 - inset), sy * (d / 2 - inset), h * 0.35), 0.08, paint)
    for sx in (-1, 1):
        beam((sx * (w / 2 - inset), -(d / 2 - inset), h * 0.35), (sx * (w / 2 - inset), (d / 2 - inset), h * 0.35), 0.08, paint)


def feed_hopper(cx, cy, z, top_w, bot_w, h, paint):
    """Open funnel on top of a machine (four sloped plates)."""
    import bmesh
    bm = bmesh.new()
    t, b = top_w / 2, bot_w / 2
    vs = [bm.verts.new(v) for v in ((-t, -t, h), (t, -t, h), (t, t, h), (-t, t, h), (-b, -b, 0), (b, -b, 0), (b, b, 0), (-b, b, 0))]
    for i in range(4):
        bm.faces.new((vs[i], vs[(i + 1) % 4], vs[4 + (i + 1) % 4], vs[4 + i]))
    me = bpy.data.meshes.new("funnel")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("funnel", me)
    bpy.context.scene.collection.objects.link(o)
    o.location = (cx, cy, z)
    o.data.materials.append(mat(paint))
    sol = o.modifiers.new("Solid", "SOLIDIFY")
    sol.thickness = 0.04
    finish(o, 0.01)
    box((top_w + 0.1, 0.08, 0.08), (cx, cy - t, z + h), "Metal_Dark", bevel=0.01)
    box((top_w + 0.1, 0.08, 0.08), (cx, cy + t, z + h), "Metal_Dark", bevel=0.01)


def chute(a, b, w, paint="Metal_Grey"):
    """Discharge chute: a U-channel from a to b (thin floor plate, two side walls)."""
    taper_beam(a, b, w, 0.04, w, 0.04, paint, segs=1, bevel=0.005)
    a, b = Vector(a), Vector(b)
    for s in (-1, 1):
        off = Vector((s * w / 2, 0, 0.09))
        taper_beam(a + off, b + off, 0.03, 0.18, 0.03, 0.18, paint, segs=1, bevel=0.003)


def build_crusher():
    """Backenbrecher: steel frame on legs, feed funnel, a fixed and a swinging jaw, two big flywheels on the side
    driven by a motor with a belt guard, discharge chute at the front."""
    reset()
    legs(2.4, 2.6, 1.1, "Paint_Orange")
    box((2.2, 2.2, 0.16), (0, 0.1, 1.15), "Metal_Dark", bevel=0.03)                          # bed plate
    box((1.5, 1.6, 1.2), (0, 0.2, 1.83), "Paint_Orange", bevel=0.06)                          # crusher body
    box((1.56, 0.12, 1.26), (0, -0.62, 1.83), "Metal_Dark", bevel=0.03)                       # front armour
    for z in (1.4, 1.83, 2.26):
        box((1.6, 1.66, 0.06), (0, 0.2, z), "Metal_Dark", bevel=0.01)                         # rib bands
    stripes(-0.75, 0.75, -0.69, 1.32, 0.1, 8)
    feed_hopper(0, 0.3, 2.43, 1.7, 0.9, 0.7, "Paint_Orange")
    for sx in (-1, 1):                                                                          # main bearings
        cyl(0.18, 0.3, (sx * 0.9, 0.35, 1.9), "Metal_Dark", verts=20, rot=(0, math.pi / 2, 0))
    # motor + belt guard on the right
    box((0.55, 0.7, 0.5), (1.45, 0.6, 1.48), "Paint_Yellow", bevel=0.05)
    cyl(0.22, 0.75, (1.45, 0.6, 1.48), "Metal_Grey", verts=24, rot=(math.pi / 2, 0, 0))
    for k in range(6):
        box((0.6, 0.02, 0.36), (1.45, 0.3 + k * 0.1, 1.48), "Metal_Dark", bevel=0)           # cooling fins
    box((0.12, 1.5, 0.9), (1.25, 0.45, 1.95), "Sign_Yellow", bevel=0.04)                       # belt guard
    chute((0, -0.75, 1.3), (0, -1.55, 0.75), 0.7)
    cyl(0.06, 0.5, (0.55, -0.45, 2.75), "Light_Emissive", verts=12, bevel=0)                    # beacon post
    cyl(0.07, 0.1, (0.55, -0.45, 3.04), "Light_Emissive", verts=12, bevel=0)
    empty("In", (0, 0.3, 3.2))
    empty("Out", (0, -1.55, 0.75))
    part("Base", (0, 0, 0))
    for sx, name in ((-1, "FlywheelL"), (1, "FlywheelR")):
        x = sx * 1.08
        cyl(0.62, 0.14, (x, 0.35, 1.9), "Metal_Dark", verts=36, rot=(0, math.pi / 2, 0))
        cyl(0.5, 0.16, (x, 0.35, 1.9), "Paint_Yellow", verts=36, rot=(0, math.pi / 2, 0))
        for k in range(6):                                                                     # spokes
            a = k / 6 * math.tau
            beam((x, 0.35, 1.9), (x, 0.35 + 0.48 * math.cos(a), 1.9 + 0.48 * math.sin(a)), 0.07, "Metal_Dark")
        cyl(0.12, 0.2, (x, 0.35, 1.9), "Metal_Grey", verts=16, rot=(0, math.pi / 2, 0))
        part(name, (x, 0.35, 1.9))
    # the swinging jaw, seen through the feed opening (pivot at the top, eccentric shaft)
    box((1.1, 0.25, 1.0), (0, 0.55, 1.95), "Metal_Grey", bevel=0.03)
    for k in range(5):
        box((1.1, 0.06, 0.05), (0, 0.41, 1.6 + k * 0.17), "Metal_Dark", bevel=0)              # tooth ridges
    part("Jaw", (0, 0.55, 2.45))
    export("Station_crusher")


def build_washer():
    """Waschanlage: a long inclined trommel drum on rollers, spray bar with nozzles over it, water tank with pump,
    stones enter at the high end and leave washed at the low end."""
    reset()
    legs(1.8, 3.6, 0.9, "Paint_Yellow", inset=0.15)
    box((1.6, 3.4, 0.12), (0, 0, 0.95), "Metal_Dark", bevel=0.02)
    for y in (-1.2, 1.2):                                                                       # roller stations
        for sx in (-1, 1):
            cyl(0.12, 0.2, (sx * 0.42, y, 1.18), "Rubber", verts=16, rot=(0, math.pi / 2, 0))
            box((0.12, 0.2, 0.3), (sx * 0.42, y, 1.04), "Metal_Dark", bevel=0.01)
    box((0.7, 0.9, 0.8), (-1.25, 0.6, 0.4), "Glass", bevel=0.04)                                # water tank
    box((0.76, 0.96, 0.08), (-1.25, 0.6, 0.82), "Metal_Dark", bevel=0.01)
    cyl(0.15, 0.3, (-1.25, -0.1, 0.25), "Paint_Orange", verts=16)                               # pump
    hose([(-1.25, -0.1, 0.4), (-0.9, -0.1, 1.2), (0, -1.6, 2.05)], 0.035)
    beam((0, -1.6, 2.05), (0, 1.6, 2.05), 0.06, "Metal_Grey", round_=True)                      # spray bar
    for k in range(9):
        cyl(0.025, 0.08, (0, -1.4 + k * 0.35, 1.99), "Metal_Dark", verts=8, bevel=0)
    for y in (-1.6, 1.6):
        beam((0, y, 2.05), (0, y, 0.95), 0.06, "Metal_Grey", round_=True)
    feed_hopper(0, 1.95, 1.55, 0.9, 0.45, 0.45, "Paint_Yellow")
    chute((0, -1.85, 1.15), (0, -2.45, 0.7), 0.5)
    empty("In", (0, 1.95, 2.3))
    empty("Out", (0, -2.45, 0.7))
    empty("Spray", (0, 0, 1.95))
    part("Base", (0, 0, 0))
    # the drum: a perforated cylinder along Y (rings + rods), slightly tilted down towards the exit
    for k in range(7):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.5, minor_radius=0.04, major_segments=32, minor_segments=8, location=(0, 0, 0))
        o = bpy.context.active_object
        o.data.transform(Euler((math.pi / 2, 0, 0)).to_matrix().to_4x4())   # rotate the data, never the object (join)
        o.location = (0, -1.5 + k * 0.5, 1.45)
        o.data.materials.append(mat("Metal_Dark" if k % 3 == 0 else "Metal_Grey"))
    for k in range(12):
        a = k / 12 * math.tau
        beam((0.5 * math.cos(a), -1.55, 1.45 + 0.5 * math.sin(a)), (0.5 * math.cos(a), 1.55, 1.45 + 0.5 * math.sin(a)), 0.035, "Metal_Grey", round_=True)
    cyl(0.46, 3.0, (0, 0, 1.45), "Stone", verts=24, rot=(math.pi / 2, 0, 0))                    # stones tumbling inside
    part("Drum", (0, 0, 1.45))
    export("Station_washer")


def build_polisher():
    """Polieranlage: a hexagonal polishing drum on a frame and a vibrating screen deck below it that grades the
    polished decorative gravel into the exit chute."""
    reset()
    legs(2.2, 2.6, 1.5, "Paint_Orange")
    box((2.0, 2.4, 0.12), (0, 0, 1.55), "Metal_Dark", bevel=0.02)
    for sx in (-1, 1):
        box((0.18, 0.4, 1.0), (sx * 0.95, 0.2, 2.05), "Paint_Orange", bevel=0.03)               # drum bearing posts
        cyl(0.13, 0.22, (sx * 0.95, 0.2, 2.45), "Metal_Dark", verts=16, rot=(0, math.pi / 2, 0))
    box((0.6, 0.5, 0.45), (1.35, -0.6, 1.85), "Paint_Yellow", bevel=0.05)                        # gear motor
    cyl(0.18, 0.5, (1.35, -0.6, 1.85), "Metal_Grey", verts=20, rot=(math.pi / 2, 0, 0))
    feed_hopper(0, 1.25, 2.6, 0.8, 0.4, 0.4, "Paint_Orange")
    empty("In", (0, 1.25, 3.2))
    empty("Out", (0, -1.95, 0.6))
    part("Base", (0, 0, 0))
    bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.62, depth=1.7, location=(0, 0, 0))
    o = bpy.context.active_object
    o.data.transform(Euler((0, math.pi / 2, 0)).to_matrix().to_4x4())
    o.location = (0, 0.2, 2.45)
    o.data.materials.append(mat("Paint_Yellow"))
    finish(o, 0.03)
    for k in range(6):
        a = k / 6 * math.tau + math.pi / 6
        beam((-0.86, 0.2 + 0.6 * math.cos(a), 2.45 + 0.6 * math.sin(a)), (0.86, 0.2 + 0.6 * math.cos(a), 2.45 + 0.6 * math.sin(a)), 0.05, "Metal_Dark")
    for sx in (-1, 1):
        cyl(0.66, 0.06, (sx * 0.85, 0.2, 2.45), "Metal_Dark", verts=6, rot=(0, math.pi / 2, 0))
    part("Drum", (0, 0.2, 2.45))
    # vibrating screen deck under the drum, slightly sloped to the front, on springs
    box((1.5, 1.8, 0.06), (0, -0.4, 1.8), "Metal_Grey", bevel=0.01)
    for k in range(10):
        box((1.5, 0.02, 0.04), (0, -1.2 + k * 0.18, 1.84), "Metal_Dark", bevel=0)
    for sx in (-1, 1):
        box((0.05, 1.8, 0.2), (sx * 0.75, -0.4, 1.9), "Paint_Orange", bevel=0.01)
    chute((0, -1.3, 1.78), (0, -1.95, 0.6), 0.55)
    part("Deck", (0, -0.4, 1.8))
    export("Station_polisher")


ONLY = ARGS[ARGS.index("--only") + 1] if "--only" in ARGS else None
if ONLY == "stations":
    build_crusher()
    build_washer()
    build_polisher()
    print("DONE build_machines")
    sys.exit(0)
elif ONLY == "excavators":
    build_excavator("Machine_bag", 1.35, "Paint_Orange")
    build_excavator("Machine_big", 2.05, "Paint_Yellow", heavy=True)
    print("DONE build_machines")
    sys.exit(0)
build_arm()
build_vac()
build_mini()
build_excavator("Machine_bag", 1.35, "Paint_Orange")
build_excavator("Machine_big", 2.05, "Paint_Yellow", heavy=True)
build_loader()
build_drag()
build_wheel()
build_blast()
build_laser()
build_crusher()
build_washer()
build_polisher()
print("DONE build_machines")

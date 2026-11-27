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


PALETTE = {"Paint_Yellow": (0.95, 0.68, 0.04), "Paint_Orange": (0.85, 0.35, 0.08), "Metal_Grey": (0.6, 0.6, 0.6),
           "Metal_Dark": (0.18, 0.18, 0.2), "Concrete": (0.7, 0.68, 0.64), "Rubber": (0.06, 0.06, 0.06),
           "Light_Emissive": (1, 0.6, 0.2), "Sign_Yellow": (1, 0.8, 0.1), "Sign_Black": (0.04, 0.04, 0.04),
           "Stone": (0.62, 0.58, 0.52), "Glass": (0.4, 0.55, 0.6), "Wood": (0.55, 0.38, 0.22)}


def render_preview(name):
    scn = bpy.context.scene
    cam = bpy.data.objects.new("PCam", bpy.data.cameras.new("PCam"))
    scn.collection.objects.link(cam)
    ctr = Vector((0, -0.4, 0.75))
    cam.location = ctr + Vector((2.2, -2.6, 1.5))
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
    box((0.16, L1 - 0.04, 0.13), (0, SH.y - L1 / 2, SH.z), "Paint_Yellow", bevel=0.025)
    box((0.12, 0.3, 0.06), (0, SH.y - 0.25, SH.z + 0.09), "Paint_Yellow", bevel=0.02)          # reinforcement
    beam((0, SH.y - 0.12, SH.z - 0.12), (0, SH.y - 0.62, SH.z - 0.1), 0.07, "Metal_Dark", round_=True)   # hydraulic body
    beam((0, SH.y - 0.6, SH.z - 0.1), (0, EL.y + 0.12, SH.z - 0.08), 0.03, "Metal_Grey", round_=True)    # piston rod
    beam((0.09, SH.y - 0.05, SH.z + 0.02), (0.09, EL.y + 0.1, SH.z + 0.03), 0.022, "Rubber", round_=True)  # hose
    for y in (SH.y - 0.3, SH.y - 0.6):
        box((0.17, 0.02, 0.135), (0, y, SH.z), "Metal_Dark", bevel=0)
    part("Boom", tuple(SH))

    # ---- stick (elbow -> wrist)
    pin_x(0.045, 0.3, EL)
    for s in (-1, 1):
        box((0.04, 0.2, 0.17), (s * 0.1, EL.y + 0.02, EL.z), "Paint_Yellow", bevel=0.012)      # elbow cheeks
    box((0.12, L2 - 0.04, 0.1), (0, EL.y - L2 / 2, EL.z), "Paint_Orange", bevel=0.02)
    beam((0.07, EL.y - 0.05, EL.z + 0.02), (0.07, WR.y + 0.08, EL.z + 0.02), 0.02, "Rubber", round_=True)
    pin_x(0.04, 0.22, WR)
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
        mid = hinge + rad * 0.07 + Vector((0, 0, -0.13))
        tip = PALM + rad * 0.03 + Vector((0, 0, -0.27))
        tangent = Vector((-math.sin(a), math.cos(a), 0))
        beam(hinge - tangent * 0.03, hinge + tangent * 0.03, 0.036, "Metal_Dark", round_=True)
        beam(hinge, mid, 0.045, "Metal_Grey")
        beam(mid, tip, 0.04, "Metal_Grey")
        beam(tip - (tip - mid).normalized() * 0.05, tip + (tip - mid).normalized() * 0.01, 0.05, "Metal_Dark")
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


def build_mini():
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
        box((0.12, 1.5, 0.16), (x * 0.8, 0.0, 0.26), "Paint_Yellow", bevel=0.02)
        for k in range(4):
            cyl(0.07, 0.32, (x, -0.55 + k * 0.37, 0.12), "Metal_Dark", verts=12, rot=(0, math.pi / 2, 0))
        for k in range(18):                                                                  # track pads
            box((0.31, 0.04, 0.03), (x, -0.8 + k * 0.095, 0.415), "Metal_Dark", bevel=0)
    box((0.9, 1.0, 0.22), (0, 0, 0.34), "Metal_Dark", bevel=0.03)
    cyl(0.4, 0.08, (0, 0, 0.48), "Metal_Grey", verts=32)
    box((1.5, 0.12, 0.34), (0, -1.12, 0.22), "Paint_Yellow", bevel=0.04)                          # blade
    box((1.5, 0.04, 0.05), (0, -1.19, 0.06), "Metal_Grey", bevel=0)
    for x in (-0.35, 0.35):
        beam((x, -1.05, 0.25), (x, -0.5, 0.32), 0.08, "Paint_Yellow")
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
    box((1.25, 1.35, 0.22), (0, 0.05, 0.63), "Paint_Yellow", bevel=0.05)
    box((1.2, 0.45, 0.5), (0, 0.5, 0.95), "Paint_Yellow", bevel=0.07)                             # engine hood
    box((1.25, 0.25, 0.42), (0, 0.78, 0.72), "Metal_Dark", bevel=0.06)                            # counterweight
    for k in range(5):
        box((0.6, 0.02, 0.02), (0.15, 0.4 + k * 0.05, 1.205), "Metal_Dark", bevel=0)              # hood grille
    cx = -0.25
    for (x, y) in ((cx - 0.3, -0.42), (cx + 0.3, -0.42), (cx - 0.3, 0.2), (cx + 0.3, 0.2)):
        box((0.06, 0.06, 1.0), (x, y, 1.24), "Paint_Yellow", bevel=0.01)                          # cab posts
    box((0.7, 0.72, 0.08), (cx, -0.11, 1.76), "Paint_Yellow", bevel=0.03)                         # roof
    box((0.56, 0.02, 0.8), (cx, -0.42, 1.22), "Glass", bevel=0)
    box((0.02, 0.56, 0.8), (cx - 0.3, -0.11, 1.22), "Glass", bevel=0)
    box((0.02, 0.56, 0.8), (cx + 0.3, -0.11, 1.22), "Glass", bevel=0)
    box((0.38, 0.35, 0.3), (cx, 0.0, 0.89), "Metal_Dark", bevel=0.04)                             # seat
    cyl(0.04, 0.35, (0.45, 0.55, 1.35), "Metal_Dark", verts=12)                                    # exhaust
    cyl(0.05, 0.08, (cx + 0.25, 0.15, 1.84), "Light_Emissive", verts=12, bevel=0)
    for s in (-1, 1):
        box((0.06, 0.4, 0.42), (s * 0.12, sh.y + 0.05, sh.z - 0.15), "Paint_Yellow", bevel=0.015)  # swing bracket
    stripes(-0.62, 0.62, 0.92, 0.72, 0.08, 10)
    part("Turret", (0, 0, 0.5))
    # ---- boom: banana shape (pivots stay on one horizontal line)
    pin_x(0.06, 0.32, sh)
    mid = sh + Vector((0, -l1 * 0.45, 0.3))
    beam(sh, mid, 0.2, "Paint_Yellow", bevel=0.03)
    beam(mid, el, 0.18, "Paint_Yellow", bevel=0.03)
    beam(sh + Vector((0, -0.15, 0.15)), mid + Vector((0, 0.1, 0.16)), 0.09, "Metal_Dark", round_=True)
    beam(mid + Vector((0, 0.1, 0.16)), mid + Vector((0, -0.4, 0.13)), 0.04, "Metal_Grey", round_=True)
    beam(sh + Vector((0.1, 0, 0.05)), el + Vector((0.1, 0.1, 0.08)), 0.025, "Rubber", round_=True)
    part("Boom", tuple(sh))
    # ---- stick
    pin_x(0.05, 0.28, el)
    box((0.14, l2 + 0.1, 0.16), (0, el.y - l2 / 2 + 0.05, el.z), "Paint_Yellow", bevel=0.03)
    beam((0, el.y + 0.1, el.z + 0.14), (0, el.y - 0.5, el.z + 0.12), 0.07, "Metal_Dark", round_=True)
    beam((0, el.y - 0.5, el.z + 0.12), (0, wr.y + 0.2, el.z + 0.1), 0.035, "Metal_Grey", round_=True)
    pin_x(0.045, 0.24, wr)
    part("Stick", tuple(el))
    # ---- bucket (curls)
    bw = 0.48
    box((bw, 0.06, 0.34), (0, wr.y + 0.02, wr.z - 0.2), "Metal_Dark", bevel=0.015)               # back plate
    box((bw, 0.32, 0.05), (0, wr.y - 0.13, wr.z - 0.38), "Metal_Dark", bevel=0.015)              # floor
    for s in (-1, 1):
        box((0.04, 0.34, 0.36), (s * bw / 2, wr.y - 0.12, wr.z - 0.21), "Paint_Yellow", bevel=0.01)
    for k in range(4):
        x = -bw / 2 + 0.07 + k * (bw - 0.14) / 3
        beam((x, wr.y - 0.28, wr.z - 0.38), (x, wr.y - 0.38, wr.z - 0.42), 0.04, "Metal_Grey")    # teeth
    box((0.14, 0.12, 0.1), (0, wr.y + 0.02, wr.z - 0.02), "Paint_Yellow", bevel=0.02)
    box((bw - 0.06, 0.26, 0.1), (0, wr.y - 0.12, wr.z - 0.3), "Stone", bevel=0.04)
    part("Head", tuple(wr))
    empty("ClawTip", (wr.x, wr.y - 0.3, wr.z - 0.42))
    empty("Curl", (0, 0, 0))
    export("Machine_mini")


build_arm()
build_vac()
build_mini()
print("DONE build_machines")

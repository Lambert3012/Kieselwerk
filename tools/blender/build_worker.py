"""Yard worker (design pass 03.12., "mehr Leben") -> Assets/_Game/Resources/Models/Worker.fbx

blender -b --factory-startup -P tools/blender/build_worker.py -- <repo_root> [--preview <dir>]

A stylized site worker, 1.8 m: orange hi-vis jacket with reflective stripes, dark work trousers, boots, gloves, a
yellow hard hat. Separate parts with their pivots where they bend, so the game can swing them (procedural walk):
Torso (origin at the hips), Head (neck), ArmL/ArmR (shoulders), LegL/LegR (hips). +Y is the facing direction.
"""
import math
import os
import sys

import bpy
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS and not ARGS[0].startswith("--") else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "Models")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough=0.8, metal=0.0, emit=0.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit > 0:
        b.inputs["Emission Color"].default_value = (*color, 1)
        b.inputs["Emission Strength"].default_value = emit
    m.diffuse_color = (*color, 1)
    return m


def rbox(size, loc, material, bevel=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 3
    o.data.materials.append(material)
    return o


def capsule(r, length, loc, material, axis="Z"):
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=r, depth=length, location=loc)
    c = bpy.context.active_object
    c.data.materials.append(material)
    parts = [c]
    for s in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=r,
                                             location=(loc[0], loc[1], loc[2] + s * length / 2))
        parts.append(bpy.context.active_object); parts[-1].data.materials.append(material)
    return parts


def sphere(r, loc, material, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=r, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(material)
    return o


def part(objs, name, pivot):
    """Join objs into one object named `name` whose origin sits at `pivot`."""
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
    o.name = name; o.data.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)   # mesh in world space, origin at 0
    for p in o.data.polygons:
        p.use_smooth = True
    pv = Vector(pivot)
    o.data.transform(Matrix.Translation(-pv))
    o.location = pv
    return o


def worker():
    reset()
    vest = mat("Worker_Vest", (0.98, 0.36, 0.04), 0.7)
    refl = mat("Worker_Reflect", (0.85, 0.87, 0.88), 0.25, 0.6, 0.3)
    shirt = mat("Worker_Shirt", (0.16, 0.2, 0.28), 0.85)
    pants = mat("Worker_Pants", (0.13, 0.15, 0.2), 0.85)
    boots = mat("Worker_Boots", (0.2, 0.13, 0.08), 0.7)
    skin = mat("Worker_Skin", (0.78, 0.56, 0.42), 0.6)
    glove = mat("Worker_Gloves", (0.55, 0.42, 0.18), 0.85)
    hat = mat("Worker_Hat", (0.98, 0.78, 0.06), 0.35)

    hip, shoulder, neck = 0.95, 1.44, 1.52
    # torso: jacket block with a slight taper, stripes round the belly and over the shoulders
    t = [rbox((0.44, 0.27, 0.56), (0, 0, 1.2), vest, 0.08)]
    t.append(rbox((0.46, 0.29, 0.06), (0, 0, 1.08), refl, 0.02))
    t.append(rbox((0.46, 0.29, 0.06), (0, 0, 1.24), refl, 0.02))
    t.append(rbox((0.4, 0.25, 0.12), (0, 0, 0.94), pants, 0.04))          # hips
    t.append(rbox((0.16, 0.18, 0.08), (0, 0, 1.49), skin, 0.03))          # neck
    part(t, "Torso", (0, 0, hip))
    # head: skin, nose, hard hat with brim
    h = [sphere(0.12, (0, 0, 1.66), skin, (1, 1.05, 1.12))]
    h.append(sphere(0.025, (0, 0.12, 1.65), skin))
    h.append(sphere(0.14, (0, 0, 1.73), hat, (1, 1.08, 0.72)))
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.17, depth=0.02, location=(0, 0.02, 1.72))
    br = bpy.context.active_object; br.scale = (1, 1.15, 1); br.data.materials.append(hat); h.append(br)
    part(h, "Head", (0, 0, neck))
    # arms: sleeve (vest colour), stripe, glove
    for s, name in ((-1, "ArmL"), (1, "ArmR")):
        x = s * 0.29
        a = capsule(0.065, 0.42, (x, 0, 1.19), vest)
        a.append(rbox((0.14, 0.14, 0.04), (x, 0, 1.18), refl, 0.02))
        a.append(sphere(0.06, (x, 0.01, 0.9), glove, (1, 1.2, 1.3)))
        part(a, name, (x, 0, shoulder - 0.04))
    # legs: trousers, boot with a toe cap
    for s, name in ((-1, "LegL"), (1, "LegR")):
        x = s * 0.11
        l = capsule(0.085, 0.7, (x, 0, 0.5), pants)
        l.append(rbox((0.15, 0.27, 0.12), (x, 0.04, 0.06), boots, 0.04))
        part(l, name, (x, 0, hip - 0.04))
    # hand tools (separate parts, pivot at the hand; the game parents them to an arm and shows one per worker)
    board = mat("Worker_Board", (0.42, 0.27, 0.13), 0.7)
    paper = mat("Worker_Paper", (0.93, 0.92, 0.87), 0.9)
    steel = mat("Worker_Steel", (0.55, 0.57, 0.6), 0.35, 1.0)
    wood = mat("Worker_Wood", (0.6, 0.42, 0.22), 0.75)
    lh = (-0.29, 0.01, 0.9)
    c = [rbox((0.24, 0.016, 0.32), (lh[0] + 0.02, lh[1] + 0.09, lh[2] + 0.12), board, 0.01)]
    c.append(rbox((0.2, 0.006, 0.25), (lh[0] + 0.02, lh[1] + 0.1, lh[2] + 0.1), paper, 0.0))
    c.append(rbox((0.09, 0.02, 0.04), (lh[0] + 0.02, lh[1] + 0.1, lh[2] + 0.27), steel, 0.005))
    for o in c:
        o.rotation_euler = (math.radians(-35), 0, 0)
    bpy.ops.object.select_all(action="DESELECT")
    piv = Vector(lh)
    for o in c:   # rotate the whole board about the hand, not each piece about its own centre
        o.location = piv + Matrix.Rotation(math.radians(-35), 4, "X") @ (o.location - piv)
    part(c, "Clipboard", lh)
    rh = (0.29, 0.01, 0.9)
    sh = [capsule(0.018, 1.15, (rh[0] + 0.02, rh[1] + 0.06, 0.8), wood)]
    sh = sh[0]
    sh.append(rbox((0.11, 0.03, 0.03), (rh[0] + 0.02, rh[1] + 0.06, 1.42), wood, 0.01))       # D-grip
    sh.append(rbox((0.24, 0.03, 0.27), (rh[0] + 0.02, rh[1] + 0.09, 0.15), steel, 0.02))     # blade
    part(sh, "Shovel", rh)
    path = os.path.join(OUT, "Worker.fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)


worker()
if PREVIEW:
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "Worker.fbx"))
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"; scn.cycles.samples = 40
    scn.render.resolution_x, scn.render.resolution_y = 500, 600
    w = bpy.data.worlds.new("W"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.72, 0.66, 1); scn.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 50; scn.collection.objects.link(cam)
    cam.location = (2.2, 3.4, 1.5)
    cam.rotation_euler = (Vector((0, 0, 0.95)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    scn.render.filepath = os.path.join(PREVIEW, "Worker.png")
    bpy.ops.render.render(write_still=True)
    print("preview", scn.render.filepath)

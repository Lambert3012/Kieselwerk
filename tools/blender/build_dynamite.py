"""Blasting charge (Sprengladung) -> Assets/_Game/Resources/Models/Dynamite.fbx

blender -b --factory-startup -P tools/blender/build_dynamite.py -- <repo_root> [--preview <dir>]

Four red dynamite sticks bundled with black tape, a yellow detonator box strapped on top with a red LED ("Dyn_Led",
blinks in the game) and a short fuse coming out of the end ("Fuse" part, pivot at its tip so the game can put the
sparks there). ~35 cm long, lying along +X, origin at the ground under its centre.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS and not ARGS[0].startswith("--") else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "Models")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough=0.6, metal=0.0, emit=0.0):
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


def cyl(r, depth, loc, material, verts=20, rot=(0, math.radians(90), 0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.data.materials.append(material)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 2
    return o


def box(size, loc, material, bevel=0.004):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 2
    o.data.materials.append(material)
    return o


def join(objs, name, pivot=(0, 0, 0)):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.convert(target="MESH")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name; o.data.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    from mathutils import Matrix
    pv = Vector(pivot)
    o.data.transform(Matrix.Translation(-pv))
    o.location = pv
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def build():
    reset()
    red = mat("Dyn_Stick", (0.72, 0.06, 0.04), 0.55)
    paper = mat("Dyn_Paper", (0.86, 0.8, 0.66), 0.8)
    tape = mat("Dyn_Tape", (0.04, 0.04, 0.045), 0.35)
    yellow = mat("Dyn_Box", (0.95, 0.68, 0.05), 0.4)
    dark = mat("Dyn_Dark", (0.08, 0.08, 0.09), 0.6, 0.4)
    led = mat("Dyn_Led", (1.0, 0.08, 0.05), 0.2, 0.0, 4.0)
    wire = mat("Dyn_Wire", (0.85, 0.75, 0.2), 0.5)
    r, L = 0.028, 0.32
    parts = []
    for (y, z) in ((-r, r), (r, r), (-r, 3 * r * 0.95), (r, 3 * r * 0.95)):
        parts.append(cyl(r, L, (0, y, z), red, bevel=0.004))
        for s in (-1, 1):
            parts.append(cyl(r * 0.92, 0.006, (s * (L / 2 + 0.002), y, z), paper, verts=16))   # paper ends
    for x in (-0.09, 0.09):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(x, 0, 2 * r))
        t = bpy.context.active_object
        t.scale = (0.035, 4 * r + 0.012, 4 * r + 0.012)
        bpy.ops.object.transform_apply(scale=True)
        bv = t.modifiers.new("B", "BEVEL"); bv.width = 0.02; bv.segments = 4
        t.data.materials.append(tape)
        parts.append(t)
    # detonator box on top with display + LED + antenna stub
    top = 4 * r + 0.006
    parts.append(box((0.11, 0.07, 0.04), (0.0, 0, top + 0.02), yellow, 0.006))
    parts.append(box((0.06, 0.002, 0.022), (-0.01, -0.036, top + 0.022), dark, 0.0))
    parts.append(cyl(0.008, 0.008, (0.035, -0.036, top + 0.028), led, verts=12, rot=(math.radians(90), 0, 0)))
    parts.append(cyl(0.004, 0.06, (0.045, 0.02, top + 0.07), dark, verts=8, rot=(0, 0, 0)))
    # wires from the box into the sticks
    parts.append(cyl(0.003, 0.08, (-0.06, 0.02, top - 0.005), wire, verts=6))
    join(parts, "Charge")
    # fuse: a cord out of the back end, curling to the ground; pivot at its free tip
    fx = -L / 2 - 0.09
    f = [cyl(0.004, 0.1, (-L / 2 - 0.045, -r, r), wire, verts=6)]
    join(f, "Fuse", (fx, -r, r))
    path = os.path.join(OUT, "Dynamite.fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)


build()
if PREVIEW:
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "Dynamite.fbx"))
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"; scn.cycles.samples = 40
    scn.render.resolution_x, scn.render.resolution_y = 600, 400
    w = bpy.data.worlds.new("W"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.7, 0.66, 0.6, 1); scn.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 50; scn.collection.objects.link(cam)
    cam.location = (0.45, -0.55, 0.42)
    cam.rotation_euler = (Vector((0, 0, 0.08)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    scn.render.filepath = os.path.join(PREVIEW, "Dynamite.png")
    bpy.ops.render.render(write_still=True)

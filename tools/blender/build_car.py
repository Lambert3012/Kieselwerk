"""Staff cars for the yard (design pass 03.12., "mehr Leben") -> Assets/_Game/Resources/Models/Car.fbx

blender -b --factory-startup -P tools/blender/build_car.py -- <repo_root> [--preview <dir>]

A compact estate car in the stylized look of the machines: extruded side profile with soft bevels, wheel wells cut
out, a glass greenhouse under a painted roof, bumpers/sills in black plastic, lights, mirrors, number plates.
Length 4.2 m along +X (front), origin at the ground centre. Material "Car_Paint" is tinted per car in the game.
"""
import math
import os
import sys

import bpy
import bmesh
from mathutils import Vector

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


def prism(name, profile, y0, y1, material, bevel=0.0, seg=3):
    """Extrude a side profile [(x, z), ...] (counter-clockwise seen from +Y) between y0 and y1."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    a = [bm.verts.new((x, y0, z)) for x, z in profile]
    b = [bm.verts.new((x, y1, z)) for x, z in profile]
    n = len(profile)
    bm.faces.new(list(reversed(a)))
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(material)
    if bevel > 0:
        bv = o.modifiers.new("B", "BEVEL"); bv.width = bevel; bv.segments = seg; bv.limit_method = "ANGLE"
    return o


def box(size, loc, material, bevel=0.01):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 2
    o.data.materials.append(material)
    return o


def cyl(r, depth, loc, material, verts=24, rot=(math.radians(90), 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.data.materials.append(material)
    return o


def apply_all(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.convert(target="MESH")


def join(objs, name):
    for o in objs:
        apply_all(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


def export(name):
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)


WHEEL_X = (1.36, -1.30)
WHEEL_R = 0.33


def car():
    reset()
    paint = mat("Car_Paint", (0.75, 0.12, 0.1), 0.35, 0.0)
    glass = mat("Car_Glass", (0.06, 0.09, 0.11), 0.08, 0.0)
    trim = mat("Car_Trim", (0.05, 0.05, 0.055), 0.7)
    tyre = mat("Car_Tyre", (0.035, 0.035, 0.04), 0.9)
    rim = mat("Car_Rim", (0.62, 0.63, 0.65), 0.3, 1.0)
    head = mat("Car_Light", (1.0, 0.96, 0.85), 0.2, 0.0, 1.5)
    tail = mat("Car_Tail", (0.75, 0.05, 0.04), 0.3, 0.0, 0.6)
    plate = mat("Car_Plate", (0.92, 0.92, 0.9), 0.6)

    # lower body: bumper, hood, flat beltline back to the estate rear
    body = prism("Body", [(-2.08, 0.34), (2.04, 0.34), (2.12, 0.56), (2.04, 0.78), (0.92, 0.95),
                          (-2.04, 0.99), (-2.11, 0.74)], -0.88, 0.88, paint, 0.07)
    apply_all(body)
    # wheel wells: cut cylinders out of the body
    for x in WHEEL_X:
        c = cyl(WHEEL_R + 0.07, 2.2, (x, 0, 0.33), trim, 32)
        m = body.modifiers.new("W", "BOOLEAN"); m.operation = "DIFFERENCE"; m.object = c; m.solver = "EXACT"
        apply_all(body)
        bpy.data.objects.remove(c, do_unlink=True)
    for p in body.data.polygons:
        p.use_smooth = True

    # greenhouse (glass) + roof (paint) + pillars
    gh = prism("Glass", [(0.95, 0.94), (-2.0, 0.98), (-1.94, 1.42), (-0.05, 1.44), (0.22, 1.40)], -0.78, 0.78, glass, 0.04)
    roof = prism("Roof", [(0.26, 1.41), (-1.98, 1.43), (-1.96, 1.52), (0.12, 1.50)], -0.8, 0.8, paint, 0.04)
    parts = [body, gh, roof]
    for x, w in ((-0.62, 0.09), (-1.93, 0.12)):          # B and D pillars
        parts.append(box((w, 1.6, 0.5), (x, 0, 1.2), paint, 0.02))

    # black plastic: bumpers, sills, arch lips, grille
    parts.append(box((0.16, 1.8, 0.22), (2.07, 0, 0.42), trim, 0.04))
    parts.append(box((0.16, 1.8, 0.22), (-2.08, 0, 0.42), trim, 0.04))
    for sy in (-1, 1):
        parts.append(box((2.0, 0.06, 0.1), (0.03, sy * 0.885, 0.38), trim, 0.02))
    parts.append(box((0.05, 0.8, 0.13), (2.1, 0, 0.63), trim, 0.01))
    # lights + plates
    for sy in (-1, 1):
        parts.append(box((0.06, 0.32, 0.11), (2.07, sy * 0.6, 0.68), head, 0.015))
        parts.append(box((0.06, 0.26, 0.14), (-2.1, sy * 0.66, 0.84), tail, 0.015))
        m = box((0.16, 0.1, 0.09), (0.84, sy * 0.95, 1.02), paint, 0.02)   # mirrors
        parts.append(m)
    parts.append(box((0.02, 0.5, 0.12), (2.16, 0, 0.43), plate, 0.005))
    parts.append(box((0.02, 0.5, 0.12), (-2.17, 0, 0.62), plate, 0.005))
    # roof rails (estate)
    for sy in (-1, 1):
        parts.append(box((1.9, 0.05, 0.05), (-0.85, sy * 0.66, 1.55), trim, 0.015))

    # wheels: tyre + rim + hub
    for x in WHEEL_X:
        for sy in (-1, 1):
            t = cyl(WHEEL_R, 0.23, (x, sy * 0.78, WHEEL_R), tyre, 28)
            bv = t.modifiers.new("B", "BEVEL"); bv.width = 0.05; bv.segments = 3
            parts.append(t)
            parts.append(cyl(0.2, 0.02, (x, sy * 0.9, WHEEL_R), rim, 20))
            parts.append(cyl(0.06, 0.04, (x, sy * 0.91, WHEEL_R), trim, 12))
    join(parts, "Car")
    export("Car")


car()
if PREVIEW:
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "Car.fbx"))
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"; scn.cycles.samples = 40
    scn.render.resolution_x, scn.render.resolution_y = 800, 500
    w = bpy.data.worlds.new("W"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.72, 0.66, 1); scn.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=30)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 40; scn.collection.objects.link(cam)
    cam.location = (5.2, -5.4, 2.6)
    cam.rotation_euler = (Vector((0, 0, 0.7)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    scn.render.filepath = os.path.join(PREVIEW, "Car.png")
    bpy.ops.render.render(write_still=True)
    print("preview", scn.render.filepath)

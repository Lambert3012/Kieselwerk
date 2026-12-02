"""Yard growth props (plan 18 "Hof-Stufen") -> Assets/_Game/Resources/Models/BigBag.fbx, FlagPole.fbx

blender -b --factory-startup -P tools/blender/build_bigbag.py -- <repo_root> [--preview <dir>]

BigBag: a filled FIBC bulk bag (~1 m cube) on a wooden pallet – woven white sides that bulge a little, four lifting
loops, an open top with gravel, a printed label patch. Origin at the bottom centre of the pallet.
FlagPole: a 7 m aluminium pole on a concrete foot with a flag (separate object "Flag", origin at the pole side,
so the game can wave it).
"""
import math
import os
import sys

import bpy
import bmesh
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS and not ARGS[0].startswith("--") else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "Models")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough=0.8, metal=0.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*color, 1)
    return m


def box(size, loc, material, bevel=0.01):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 2
    o.data.materials.append(material)
    return o


def join(objs, name):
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
    o.data.name = name
    return o


def export(name):
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)


def bigbag():
    reset()
    wood = mat("Pallet_Wood", (0.55, 0.4, 0.24), 0.9)
    cloth = mat("BigBag_Cloth", (0.86, 0.85, 0.8), 0.95)
    strap = mat("BigBag_Strap", (0.82, 0.62, 0.12), 0.7)
    gravel = mat("BigBag_Gravel", (0.52, 0.47, 0.4), 1.0)
    label = mat("BigBag_Label", (0.12, 0.33, 0.6), 0.6)
    parts = []
    # pallet: 3 runners + top boards
    for x in (-0.5, 0, 0.5):
        parts.append(box((0.1, 1.2, 0.1), (x, 0, 0.05), wood, 0.005))
    for y in (-0.52, -0.26, 0, 0.26, 0.52):
        parts.append(box((1.2, 0.12, 0.022), (0, y, 0.111), wood, 0.004))
    join(parts, "Pallet")
    # the bag: a subdivided cube that bulges (sides out, a slight sag), open top
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.62))
    bag = bpy.context.active_object
    bag.scale = (0.96, 0.96, 0.98)
    bpy.ops.object.transform_apply(scale=True)
    m = bag.modifiers.new("S", "SUBSURF"); m.levels = 3; m.subdivision_type = "SIMPLE"   # many vertices, still a cube
    bpy.ops.object.convert(target="MESH")
    for v in bag.data.vertices:
        p = v.co
        h = (p.z - 0.13) / 0.98   # 0 bottom .. 1 top
        bulge = 1.0 + 0.07 * math.sin(max(0.0, min(1.0, h)) * math.pi)
        p.x *= bulge; p.y *= bulge
        if p.z > 1.0:
            p.z = 1.0 + (p.z - 1.0) * 0.3
    bv = bag.modifiers.new("B", "BEVEL"); bv.width = 0.08; bv.segments = 4; bv.limit_method = "ANGLE"
    bpy.ops.object.convert(target="MESH")
    bag.data.materials.append(cloth)
    for poly in bag.data.polygons:
        poly.use_smooth = True
    bag.name = "BagBody"
    # gravel heap on top (a flattened dome) and the four loops, a label patch
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1, location=(0, 0, 1.08))
    g = bpy.context.active_object; g.scale = (0.42, 0.42, 0.09); g.data.materials.append(gravel)
    loops = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            bpy.ops.mesh.primitive_torus_add(major_radius=0.09, minor_radius=0.018, location=(sx * 0.42, sy * 0.42, 1.12))
            t = bpy.context.active_object
            t.rotation_euler = (math.radians(90), 0, math.atan2(sy, sx) + math.pi / 2)
            t.data.materials.append(strap)
            loops.append(t)
    lab = box((0.42, 0.01, 0.3), (0, -0.53, 0.65), label, 0.003)
    join([bag, g, lab] + loops, "Bag")
    export("BigBag")


def flagpole():
    reset()
    alu = mat("Pole_Alu", (0.75, 0.76, 0.78), 0.35, 1.0)
    conc = mat("Pole_Concrete", (0.6, 0.58, 0.55), 0.95)
    yellow = mat("Flag_Yellow", (0.95, 0.72, 0.08), 0.7)
    dark = mat("Flag_Dark", (0.12, 0.12, 0.13), 0.7)
    parts = [box((0.5, 0.5, 0.25), (0, 0, 0.125), conc, 0.02)]
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.045, depth=7.0, location=(0, 0, 3.75))
    parts.append(bpy.context.active_object); parts[-1].data.materials.append(alu)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.07, location=(0, 0, 7.28))
    parts.append(bpy.context.active_object); parts[-1].data.materials.append(alu)
    join(parts, "Pole")
    # flag: a subdivided plane 1.5 x 1.0 m along +X from the pole, yellow with a dark stripe band
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=16, y_subdivisions=8, size=1, location=(0.8, 0, 6.6))
    f = bpy.context.active_object
    f.scale = (1.5, 1.0, 1)
    f.rotation_euler = (math.radians(90), 0, 0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    f.data.materials.append(yellow)
    f.data.materials.append(dark)
    for poly in f.data.polygons:
        c = poly.center
        if abs(c.z - 0.0) < 0.12:
            poly.material_index = 1
    f.name = "Flag"
    f.data.transform(Matrix.Translation(Vector((0.75, 0, 0))))   # origin at the pole edge
    f.location = (0.05, 0, 6.6)
    export("FlagPole")


bigbag()
flagpole()
if PREVIEW:
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "BigBag.fbx"))
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"; scn.cycles.samples = 40
    scn.render.resolution_x, scn.render.resolution_y = 640, 480
    w = bpy.data.worlds.new("W"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.72, 0.66, 1); scn.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 40; scn.collection.objects.link(cam)
    cam.location = (2.4, -2.6, 1.8)
    cam.rotation_euler = (Vector((0, 0, 0.6)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    scn.render.filepath = os.path.join(PREVIEW, "BigBag.png")
    bpy.ops.render.render(write_still=True)
    print("preview", scn.render.filepath)

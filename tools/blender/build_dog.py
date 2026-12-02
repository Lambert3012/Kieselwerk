"""Works dog (plan 18: "Werkshund apportiert") -> Assets/_Game/Resources/Models/Dog.fbx

blender -b --factory-startup -P tools/blender/build_dog.py -- <repo_root> [--preview <dir>]

A medium mixed-breed farm dog (~55 cm at the shoulder), tan with a white chest and dark back, floppy ears, a
red collar. Separate parts with pivots at the joints so the game can animate a trot, sit, wag and carry:
  Body (origin on the ground under the middle), Head (origin at the neck), Tail (origin at its root),
  LegFL / LegFR / LegBL / LegBR (origin at the hip/shoulder). Forward = -Y in Blender (= +Z in Unity).
"""
import math
import os
import sys

import bpy
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS and not ARGS[0].startswith("--") else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough=0.8):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*color, 1)
    return m


def blob(name, c, r, material, rot=(0, 0, 0), seg=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1.0, location=c)
    o = bpy.context.active_object
    o.scale = r
    o.rotation_euler = rot
    o.data.materials.append(material)
    o.name = name
    bpy.ops.object.shade_smooth()
    return o


def limb(name, a, b, r0, r1, material, verts=12):
    d = Vector(b) - Vector(a)
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r0, radius2=r1, depth=d.length, location=(Vector(a) + Vector(b)) / 2)
    o = bpy.context.active_object
    o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    o.data.materials.append(material)
    o.name = name
    bpy.ops.object.shade_smooth()
    return o


def join(objs, name, pivot):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.data.transform(Matrix.Translation(o.location - Vector(pivot)))
    o.location = pivot
    return o


def build():
    reset()
    tan = mat("Dog_Tan", (0.55, 0.36, 0.18))
    dark = mat("Dog_Dark", (0.16, 0.11, 0.07))
    white = mat("Dog_White", (0.86, 0.82, 0.74))
    nose = mat("Dog_Nose", (0.03, 0.03, 0.03), 0.3)
    eye = mat("Dog_Eye", (0.08, 0.05, 0.02), 0.15)
    collar = mat("Dog_Collar", (0.7, 0.08, 0.06), 0.5)
    metal = mat("Dog_Tag", (0.8, 0.75, 0.5), 0.3)

    H = 0.5   # back height
    body = [
        blob("torso", (0, 0.0, H), (0.13, 0.3, 0.15), tan, rot=(math.radians(-4), 0, 0)),
        blob("chest", (0, -0.2, H - 0.02), (0.12, 0.13, 0.15), tan),
        blob("bib", (0, -0.28, H - 0.06), (0.08, 0.06, 0.12), white),
        blob("saddle", (0, 0.03, H + 0.09), (0.1, 0.24, 0.06), dark),
        blob("rump", (0, 0.23, H + 0.01), (0.12, 0.11, 0.13), tan),
        blob("belly", (0, 0.0, H - 0.1), (0.1, 0.22, 0.07), white),
    ]
    join(body, "Body", (0, 0, 0))

    head = [
        blob("neck", (0, -0.3, H + 0.1), (0.075, 0.09, 0.11), tan, rot=(math.radians(35), 0, 0)),
        blob("skull", (0, -0.38, H + 0.22), (0.085, 0.1, 0.085), tan),
        blob("snout", (0, -0.49, H + 0.18), (0.045, 0.08, 0.045), white),
        blob("nose", (0, -0.565, H + 0.195), (0.02, 0.015, 0.016), nose),
        blob("mouth", (0, -0.5, H + 0.15), (0.035, 0.06, 0.012), dark),
    ]
    for s in (-1, 1):
        head.append(blob(f"ear{s}", (s * 0.075, -0.36, H + 0.24), (0.02, 0.05, 0.075), dark, rot=(math.radians(15), math.radians(-s * 25), 0)))
        head.append(blob(f"eye{s}", (s * 0.045, -0.46, H + 0.245), (0.012, 0.01, 0.012), eye, seg=10, rings=6))
    bpy.ops.mesh.primitive_torus_add(major_radius=0.08, minor_radius=0.012, location=(0, -0.3, H + 0.09))
    col = bpy.context.active_object
    col.rotation_euler = (math.radians(60), 0, 0)
    col.data.materials.append(collar)
    head.append(col)
    head.append(blob("tag", (0, -0.36, H + 0.02), (0.018, 0.006, 0.022), metal, seg=10, rings=6))
    join(head, "Head", (0, -0.28, H + 0.08))

    join([limb("tail0", (0, 0.32, H + 0.06), (0, 0.48, H + 0.2), 0.03, 0.012, tan),
          blob("tailtip", (0, 0.485, H + 0.205), (0.016, 0.03, 0.016), white, seg=10, rings=6)], "Tail", (0, 0.31, H + 0.05))

    for nm, x, y in (("LegFL", -0.07, -0.2), ("LegFR", 0.07, -0.2), ("LegBL", -0.075, 0.22), ("LegBR", 0.075, 0.22)):
        top = (x, y, H - 0.04)
        parts = [limb(nm + "_u", top, (x, y + (0.02 if y > 0 else 0), 0.2), 0.045, 0.03, tan),
                 limb(nm + "_l", (x, y + (0.02 if y > 0 else 0), 0.2), (x, y, 0.03), 0.03, 0.024, white if y < 0 else tan),
                 blob(nm + "_paw", (x, y - 0.02, 0.025), (0.03, 0.045, 0.022), white, seg=10, rings=6)]
        join(parts, nm, top)

    out = os.path.join(ROOT, "Assets", "_Game", "Resources", "Models")
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, "Dog.fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if PREVIEW:
        scn = bpy.context.scene
        scn.render.engine = "CYCLES"
        scn.cycles.samples = 48
        scn.render.resolution_x, scn.render.resolution_y = 640, 480
        w = bpy.data.worlds.new("W"); w.use_nodes = True
        w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.78, 0.74, 0.66, 1)
        scn.world = w
        sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
        sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
        cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 45; scn.collection.objects.link(cam)
        cam.location = (1.3, -1.2, 0.8)
        cam.rotation_euler = (Vector((0, -0.05, 0.38)) - cam.location).to_track_quat("-Z", "Y").to_euler()
        scn.camera = cam
        scn.render.filepath = os.path.join(PREVIEW, "Dog.png")
        bpy.ops.render.render(write_still=True)
        print("preview", scn.render.filepath)


build()

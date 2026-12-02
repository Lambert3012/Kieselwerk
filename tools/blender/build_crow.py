"""Crow (plan 18: "Krähe klaut Glänzendes") -> Assets/_Game/Resources/Models/Crow.fbx

blender -b --factory-startup -P tools/blender/build_crow.py -- <repo_root> [--preview <dir>]

A carrion crow, about 45 cm, stylised but believable: glossy black body with a hint of blue-violet, thick dark
beak, small eyes, fanned tail, legs. Separate parts with their pivots at the joints so the game can animate:
  Body (origin between the feet), WingL / WingR (origin at the shoulder, folded along the body, flap around the
  body's long axis), Head (origin at the neck, pecks), Beak is part of Head. Forward = -Y in Blender (= +Z in Unity).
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


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough, metal=0.0):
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


def ellipsoid(name, center, radii, material, seg=20, rings=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1.0, location=center)
    o = bpy.context.active_object
    o.scale = radii
    o.rotation_euler = rot
    o.data.materials.append(material)
    o.name = name
    bpy.ops.object.shade_smooth()
    return o


def cone(name, base, tip, r, material, verts=10):
    d = Vector(tip) - Vector(base)
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=0.0, depth=d.length, location=(Vector(base) + Vector(tip)) / 2)
    o = bpy.context.active_object
    o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    o.data.materials.append(material)
    o.name = name
    return o


def cyl(name, a, b, r, material, verts=8):
    d = Vector(b) - Vector(a)
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=d.length, location=(Vector(a) + Vector(b)) / 2)
    o = bpy.context.active_object
    o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    o.data.materials.append(material)
    o.name = name
    return o


def join(objs, name, pivot):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.data.transform(Matrix.Translation(o.location - Vector(pivot)))
    o.location = pivot
    return o


def feather_wing(name, side, black, sheen):
    """A folded wing: a flattened blade along the body with a few long primaries at the tip."""
    parts = []
    s = side
    parts.append(ellipsoid(name + "_blade", (s * 0.055, 0.03, 0.2), (0.025, 0.15, 0.06), black, rot=(math.radians(-8), 0, 0)))
    for k in range(5):
        y = 0.12 + k * 0.022
        parts.append(ellipsoid(f"{name}_p{k}", (s * (0.05 - k * 0.002), y + 0.06, 0.17 - k * 0.006), (0.012, 0.085, 0.018), sheen,
                               seg=10, rings=6, rot=(math.radians(-12 - k * 2), 0, 0)))
    return join(parts, name, (s * 0.05, -0.07, 0.24))


def build():
    reset()
    black = mat("Crow_Black", (0.025, 0.025, 0.03), 0.35)
    sheen = mat("Crow_Sheen", (0.05, 0.05, 0.09), 0.25, 0.2)
    beak = mat("Crow_Beak", (0.04, 0.04, 0.04), 0.5)
    eye = mat("Crow_Eye", (0.12, 0.08, 0.04), 0.1)
    leg = mat("Crow_Leg", (0.06, 0.06, 0.06), 0.6)

    # body: chest, belly, back, fanned tail; legs and toes
    body = [
        ellipsoid("chest", (0, -0.03, 0.2), (0.062, 0.115, 0.068), black, rot=(math.radians(-14), 0, 0)),
        ellipsoid("belly", (0, 0.06, 0.185), (0.055, 0.1, 0.052), black),
        ellipsoid("back", (0, 0.05, 0.22), (0.055, 0.11, 0.045), sheen, rot=(math.radians(-10), 0, 0)),
    ]
    for k in range(5):
        a = (k - 2) * 0.14
        body.append(ellipsoid(f"tail{k}", (math.sin(a) * 0.035, 0.23 + math.cos(a) * 0.05, 0.205), (0.017, 0.1, 0.01), black,
                              seg=10, rings=6, rot=(math.radians(-14), 0, a * 0.8)))
    for s in (-1, 1):
        body.append(cyl(f"leg{s}", (s * 0.025, 0.02, 0.13), (s * 0.028, 0.01, 0.01), 0.006, leg))
        for t in (-0.5, 0, 0.5):
            body.append(cyl(f"toe{s}{t}", (s * 0.028, 0.01, 0.008), (s * 0.028 + t * 0.03, -0.035, 0.004), 0.004, leg, verts=6))
        body.append(cyl(f"hallux{s}", (s * 0.028, 0.01, 0.008), (s * 0.028, 0.045, 0.004), 0.004, leg, verts=6))
    join(body, "Body", (0, 0, 0))

    # head with a thick beak and eyes, origin at the neck
    head = [
        ellipsoid("skull", (0, -0.135, 0.29), (0.036, 0.052, 0.034), black),
        ellipsoid("throat", (0, -0.11, 0.265), (0.033, 0.04, 0.036), black),
        cone("beak_up", (0, -0.168, 0.293), (0, -0.25, 0.276), 0.021, beak),
        cone("beak_lo", (0, -0.168, 0.281), (0, -0.235, 0.274), 0.015, beak),
    ]
    for s in (-1, 1):
        head.append(ellipsoid(f"eye{s}", (s * 0.027, -0.155, 0.3), (0.0065, 0.0065, 0.0065), eye, seg=10, rings=6))
    join(head, "Head", (0, -0.09, 0.26))

    feather_wing("WingL", -1, black, sheen)
    feather_wing("WingR", 1, black, sheen)

    out = os.path.join(ROOT, "Assets", "_Game", "Resources", "Models")
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, "Crow.fbx")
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
        w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.72, 0.66, 1)
        scn.world = w
        sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
        sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
        cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 55; scn.collection.objects.link(cam)
        cam.location = (0.55, -0.5, 0.35)
        cam.rotation_euler = (Vector((0, 0, 0.18)) - cam.location).to_track_quat("-Z", "Y").to_euler()
        scn.camera = cam
        scn.render.filepath = os.path.join(PREVIEW, "Crow.png")
        bpy.ops.render.render(write_still=True)
        print("preview", scn.render.filepath)


build()

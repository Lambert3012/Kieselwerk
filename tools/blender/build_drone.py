"""Works drone (Werksdrohne) -> Assets/_Game/Resources/Models/Drone.fbx

blender -b --factory-startup -P tools/blender/build_drone.py -- <repo_root> [--preview <dir>]

A sturdy industrial quadcopter, ~1.4 m across: yellow body with black hazard nose, four carbon arms with motor pods,
separate rotors ("Rotor0".."Rotor3", pivot at the hub, spun by the game), a belly hopper with doors for the stones it
carries, a cutting laser head under the nose ("Laser", pivot at the muzzle), red/green navigation lights and a white
strobe ("Drone_NavRed", "Drone_NavGreen", "Drone_Strobe", blinked by the game). Front is +Y.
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


def mat(name, color, rough=0.5, metal=0.0, emit=0.0):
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


def box(size, loc, material, bevel=0.02, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 3
    o.data.materials.append(material)
    return o


def cyl(r, depth, loc, material, verts=24, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.data.materials.append(material)
    if bevel > 0:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 2
    return o


def sphere(r, loc, material, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=r, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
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
    pv = Vector(pivot)
    o.data.transform(Matrix.Translation(-pv))
    o.location = pv
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def build():
    reset()
    yellow = mat("Drone_Body", (0.95, 0.66, 0.05), 0.35)
    dark = mat("Drone_Dark", (0.06, 0.065, 0.07), 0.45, 0.3)
    carbon = mat("Drone_Carbon", (0.1, 0.1, 0.11), 0.3, 0.2)
    metal = mat("Drone_Metal", (0.6, 0.62, 0.65), 0.3, 1.0)
    glass = mat("Drone_Glass", (0.05, 0.08, 0.1), 0.05)
    red = mat("Drone_NavRed", (1.0, 0.05, 0.03), 0.3, 0.0, 6.0)
    green = mat("Drone_NavGreen", (0.05, 1.0, 0.2), 0.3, 0.0, 6.0)
    strobe = mat("Drone_Strobe", (1.0, 1.0, 1.0), 0.3, 0.0, 6.0)
    lens = mat("Drone_Lens", (1.0, 0.25, 0.1), 0.2, 0.0, 3.0)
    stripe = mat("Drone_Stripe", (0.04, 0.04, 0.04), 0.5)

    z0 = 0.0
    body = [box((0.46, 0.62, 0.2), (0, 0, z0), yellow, 0.06)]
    body.append(box((0.4, 0.5, 0.06), (0, -0.02, z0 + 0.12), yellow, 0.03))          # top deck
    body.append(box((0.3, 0.16, 0.12), (0, 0.33, z0 + 0.0), dark, 0.04))              # nose
    for k in range(4):                                                                  # hazard chevrons on the nose
        body.append(box((0.05, 0.012, 0.11), (-0.12 + k * 0.08, 0.412, z0), yellow if k % 2 else stripe, 0.004, rot=(0, 0.5, 0)))
    body.append(sphere(0.06, (0, 0.36, z0 - 0.08), glass))                              # camera dome
    body.append(box((0.24, 0.3, 0.16), (0, -0.04, z0 - 0.16), dark, 0.03))             # belly hopper
    for s in (-1, 1):
        body.append(box((0.11, 0.28, 0.015), (s * 0.06, -0.04, z0 - 0.245), metal, 0.004))   # hopper doors
        body.append(box((0.03, 0.03, 0.22), (s * 0.18, 0.18, z0 - 0.2), carbon, 0.008))       # landing legs
        body.append(box((0.03, 0.03, 0.22), (s * 0.18, -0.24, z0 - 0.2), carbon, 0.008))
        body.append(box((0.035, 0.6, 0.03), (s * 0.18, -0.03, z0 - 0.31), carbon, 0.01))      # skids
    body.append(cyl(0.012, 0.16, (0.12, -0.25, z0 + 0.22), dark, 8))                        # antenna
    # arms + motor pods
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        a = math.atan2(sy, sx)
        end = Vector((sx * 0.55, sy * 0.55, z0 + 0.05))
        mid = end * 0.5
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.028, depth=0.62, location=(mid.x, mid.y, z0 + 0.05),
                                            rotation=(0, math.radians(90), a))
        arm = bpy.context.active_object; arm.data.materials.append(carbon); body.append(arm)
        body.append(cyl(0.065, 0.12, (end.x, end.y, z0 + 0.08), dark, 20, bevel=0.01))   # motor
        body.append(cyl(0.07, 0.02, (end.x, end.y, z0 + 0.03), yellow, 20))               # motor collar
        # nav lights under the front motors (red left, green right), strobes at the back
        lm = red if (sx < 0 and sy > 0) else green if (sx > 0 and sy > 0) else strobe
        body.append(sphere(0.022, (end.x, end.y, z0 + 0.0), lm))
        # rotor guard ring
        bpy.ops.mesh.primitive_torus_add(major_radius=0.27, minor_radius=0.012, location=(end.x, end.y, z0 + 0.16))
        ring = bpy.context.active_object; ring.data.materials.append(carbon); body.append(ring)
    join(body, "Body")
    # rotors: two blades + hub each, pivot at the hub
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        c = (sx * 0.55, sy * 0.55, z0 + 0.16)
        r = [cyl(0.03, 0.04, c, metal, 12)]
        for s in (0, 1):
            ang = s * math.pi
            r.append(box((0.48, 0.05, 0.008), (c[0], c[1], c[2] + 0.01), carbon, 0.004, rot=(0.12 if s == 0 else -0.12, 0, ang)))
        join(r, "Rotor%d" % k, c)
    # cutting laser under the nose, pivot at the muzzle
    las = [box((0.08, 0.16, 0.08), (0, 0.28, z0 - 0.15), dark, 0.015), cyl(0.022, 0.08, (0, 0.38, z0 - 0.15), metal, 12, rot=(math.radians(90), 0, 0))]
    las.append(cyl(0.016, 0.01, (0, 0.42, z0 - 0.15), lens, 12, rot=(math.radians(90), 0, 0)))
    join(las, "Laser", (0, 0.42, z0 - 0.15))
    path = os.path.join(OUT, "Drone.fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)


build()
if PREVIEW:
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "Drone.fbx"))
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"; scn.cycles.samples = 40
    scn.render.resolution_x, scn.render.resolution_y = 700, 450
    w = bpy.data.worlds.new("W"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.7, 0.66, 0.6, 1); scn.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(30)); scn.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 50; scn.collection.objects.link(cam)
    cam.location = (1.9, 2.3, 1.4)
    cam.rotation_euler = (Vector((0, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    scn.render.filepath = os.path.join(PREVIEW, "Drone.png")
    bpy.ops.render.render(write_still=True)

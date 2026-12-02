"""Cracked pebble (plan 18: "Steine aufschlagen") -> Assets/_Game/Resources/Models/CrackHalves.fbx

blender -b --factory-startup -P tools/blender/build_crack.py -- <repo_root> [--preview <dir>]

Two halves of a river pebble split along its middle. Each half has its cut face in Blender's XZ plane, facing +Y
(= towards the camera in Unity after the FBX axis conversion). Objects:
  ShellA / ShellB   the rounded outer halves (A behind the cut, B in front of it)
  FaceA / FaceB     the grey fracture surfaces
  In_Druse          a cavity with a ring of quartz crystals (on half A)
  In_Gold           a winding gold vein across face A
  In_Fossil         a raised ammonite spiral on face A
The game shows one of the In_* (or none) and opens the halves like a book.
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
RX, RY, RZ = 0.065, 0.045, 0.048   # half extents of the pebble (x long, y the split axis, z height)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough=0.6, metal=0.0, emit=None):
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


def link(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def half_shell(name, sign, material):
    """Half ellipsoid on the side y*sign >= 0 (A: sign = -1, behind the cut)."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=24, radius=1.0)
    bmesh.ops.scale(bm, vec=(RX, RY, RZ), verts=bm.verts)
    # lumpy: a little noise so it is not a perfect egg
    for v in bm.verts:
        k = 1.0 + 0.04 * math.sin(v.co.x * 90 + v.co.z * 60) * math.cos(v.co.y * 70)
        v.co *= k
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    res = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, 0, 0), plane_no=(0, sign, 0), clear_inner=True)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = link(bpy.data.objects.new(name, me))
    o.data.materials.append(material)
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def face(name, sign, material, inset=0.0):
    """The flat fracture surface, an ellipse in the XZ plane a hair outside y = 0."""
    bm = bmesh.new()
    n = 40
    verts = [bm.verts.new((RX * 0.985 * math.cos(2 * math.pi * i / n), sign * 0.0005, RZ * 0.985 * math.sin(2 * math.pi * i / n))) for i in range(n)]
    f = bm.faces.new(verts if sign > 0 else list(reversed(verts)))
    # rough fracture: a few low bumps
    bmesh.ops.triangulate(bm, faces=[f])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = link(bpy.data.objects.new(name, me))
    o.data.materials.append(material)
    return o


def cone(name, base, tip, r, material, verts=6):
    d = Vector(tip) - Vector(base)
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=0.0, depth=d.length,
                                    location=(Vector(base) + Vector(tip)) / 2)
    o = bpy.context.active_object
    o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    o.data.materials.append(material)
    o.name = name
    return o


def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


def build():
    reset()
    shell = mat("Crack_Shell", (0.55, 0.48, 0.42), 0.7)
    inner = mat("Crack_Face", (0.62, 0.6, 0.57), 0.9)
    dark = mat("Crack_Cavity", (0.12, 0.11, 0.12), 0.8)
    crystal = mat("Crack_Crystal", (0.78, 0.86, 0.98), 0.05)
    amethyst = mat("Crack_Amethyst", (0.55, 0.36, 0.78), 0.08)
    gold = mat("Crack_Gold", (1.0, 0.76, 0.22), 0.25, 1.0)
    fossil = mat("Crack_Fossil", (0.82, 0.76, 0.62), 0.75)

    half_shell("ShellA", -1, shell)
    half_shell("ShellB", 1, shell)
    face("FaceA", 1, inner)
    face("FaceB", -1, inner)

    # druse: a dark cavity with crystals pointing out of it towards the viewer (+Y), violet tips in the middle
    parts = []
    bpy.ops.mesh.primitive_circle_add(vertices=32, radius=1.0, fill_type="NGON", location=(0, 0.0008, 0))
    cav = bpy.context.active_object
    cav.scale = (RX * 0.64, RZ * 0.64, 1)   # local XY before the 90 degree turn
    cav.rotation_euler = (math.radians(90), 0, 0)
    cav.data.materials.append(dark)
    parts.append(cav)
    import random
    rng = random.Random(5)
    for i in range(120):
        a = rng.random() * math.tau
        r = math.sqrt(rng.random())
        x, z = math.cos(a) * r * RX * 0.6, math.sin(a) * r * RZ * 0.6
        h = 0.007 + 0.01 * (1 - r) + rng.random() * 0.005
        # crystals grow from the cavity wall inwards: tilted towards the middle and towards the viewer
        tilt = Vector((-x * 6 + (rng.random() - 0.5) * 0.4, 1.0, -z * 6 + (rng.random() - 0.5) * 0.4)).normalized()
        base = Vector((x, -0.002, z))
        parts.append(cone(f"Cr{i}", base, base + tilt * h, 0.0028 + rng.random() * 0.002, amethyst if r < 0.5 else crystal, verts=6))
    join(parts, "In_Druse")

    # gold vein: a winding ribbon of small flat boxes across face A
    parts = []
    for i in range(36):
        t = i / 35.0
        x = -RX * 0.92 + t * RX * 1.84
        z = RZ * 0.35 * math.sin(t * 5.2) + RZ * 0.1 * math.sin(t * 17)
        bpy.ops.mesh.primitive_cube_add(size=1, location=(x, 0.0012, z))
        b = bpy.context.active_object
        w = 0.0035 + 0.0025 * math.sin(t * 9) ** 2
        b.scale = (RX * 1.84 / 35 * 0.75, 0.0012, w)
        b.rotation_euler = (0, -math.atan(RZ * 0.35 * 5.2 * math.cos(t * 5.2) / (RX * 1.84)), 0)
        b.data.materials.append(gold)
        parts.append(b)
    join(parts, "In_Gold")

    # fossil: a raised ammonite spiral (logarithmic) with ribs
    parts = []
    turns = 2.6
    steps = 90
    for i in range(steps):
        t = i / (steps - 1)
        ang = t * turns * math.tau
        rr = 0.004 + 0.034 * (math.exp(t * 1.25) - 1) / (math.exp(1.25) - 1)
        x, z = math.cos(ang) * rr, math.sin(ang) * rr * 0.92
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.0018 + 0.0028 * t, location=(x, 0.0008, z))
        s = bpy.context.active_object
        s.scale = (1, 0.5, 1)
        s.data.materials.append(fossil)
        parts.append(s)
        if i % 4 == 0 and t > 0.15:   # ribs across the whorl
            r2 = rr * 0.78
            beamp = Vector((math.cos(ang) * r2, 0.001, math.sin(ang) * r2 * 0.92))
            bpy.ops.mesh.primitive_cube_add(size=1, location=(beamp + Vector((x, 0.001, z))) / 2)
            rb = bpy.context.active_object
            d = Vector((x, 0, z)) - Vector((beamp.x, 0, beamp.z))
            rb.scale = (d.length / 1.0, 0.0012, 0.0012)
            rb.rotation_euler = (0, -math.atan2(d.z, d.x), 0)
            rb.data.materials.append(fossil)
            parts.append(rb)
    join(parts, "In_Fossil")

    out = os.path.join(ROOT, "Assets", "_Game", "Resources", "Models")
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, "CrackHalves.fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if PREVIEW:
        preview()


def preview():
    """One render per variant: half A face-on with the find, half B beside it (like the game shows them)."""
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"
    scn.cycles.samples = 48
    scn.render.resolution_x, scn.render.resolution_y = 640, 360
    w = bpy.data.worlds.new("W"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.25, 0.24, 0.23, 1)
    w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    scn.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 2.5
    sun.rotation_euler = (math.radians(-55), math.radians(15), math.radians(25)); link(sun)
    b_parts = [scn.objects["ShellB"], scn.objects["FaceB"]]
    for o in b_parts:   # half B opened beside A, its face also to the camera
        o.rotation_euler = (0, 0, math.radians(180)); o.location = (RX * 2.3, 0, 0)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 60; link(cam)
    cam.location = (RX * 1.15, 0.42, 0.09)
    cam.rotation_euler = (Vector((RX * 1.15, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    variants = ["In_Druse", "In_Gold", "In_Fossil", None]
    for v in variants:
        for nm in variants:
            if nm: scn.objects[nm].hide_render = nm != v
        scn.render.filepath = os.path.join(PREVIEW, f"Crack_{v or 'Plain'}.png")
        bpy.ops.render.render(write_still=True)
        print("preview", scn.render.filepath)


build()

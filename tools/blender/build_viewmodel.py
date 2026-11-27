"""First-person view models: arm with glove, 7 shovels, 3 hand containers, pebble fill.

blender -b --factory-startup -P tools/blender/build_viewmodel.py -- <repo_root> [--preview <dir>]

Conventions (Blender, Z up): the grip point is the origin. The held shaft / bucket bail runs along the Y axis.
Shovels point towards -Y (= forward after the FBX export used here, verified in Unity screenshots).
Output: Assets/_Game/Models/ViewModel/{Arm, Shovel_1..7, Bucket_0..2, BucketFill}.fbx
Materials: Glove_Leather, Glove_Cuff, Sleeve_HiVis, Sleeve_Stripe, Steel, ToolWood, Plastic_Red, Plastic_Black,
           Paint_Yellow, Gold, Bucket_Blue, Bucket_Grey, Metal_Dark, Rubber, Stone
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS else ".")
PREVIEW = ARGS[ARGS.index("--preview") + 1] if "--preview" in ARGS else None
OUT = os.path.join(ROOT, "Assets", "_Game", "Models", "ViewModel")
os.makedirs(OUT, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def smooth(o, subdiv=0):
    for p in o.data.polygons:
        p.use_smooth = True
    if subdiv:
        m = o.modifiers.new("Sub", "SUBSURF")
        m.levels = subdiv
        m.render_levels = subdiv


def place(o, loc=(0, 0, 0), rot=None, scale=None):
    M = Matrix.Identity(4)
    if scale is not None:
        M = Matrix.Diagonal((*scale, 1.0)) if hasattr(scale, "__len__") else Matrix.Scale(scale, 4)
    if rot is not None:
        M = Euler(rot).to_matrix().to_4x4() @ M
    o.data.transform(M)
    o.location = loc
    return o


def cube(name, size, loc, material, rot=None, bevel=0.0, subdiv=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    place(o, loc, rot, size)
    o.data.materials.append(mat(material))
    if bevel:
        b = o.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = 3
    smooth(o, subdiv)
    return o


def cyl(name, r, depth, loc, material, rot=None, verts=24, r2=None, subdiv=0):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=(0, 0, 0))
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    place(o, loc, rot)
    o.data.materials.append(mat(material))
    smooth(o, subdiv)
    return o


def torus(name, R, r, loc, material, rot=None, arc=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=32, minor_segments=12, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    if arc is not None:   # keep only part of the ring (angle range in radians around Z)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        kill = [v for v in bm.verts if not (arc[0] <= (math.atan2(v.co.y, v.co.x) % math.tau) <= arc[1])]
        bmesh.ops.delete(bm, geom=kill, context="VERTS")
        bm.to_mesh(o.data)
        bm.free()
    place(o, loc, rot)
    o.data.materials.append(mat(material))
    smooth(o)
    return o


def sphere(name, r, loc, material, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=24, ring_count=12, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    place(o, loc, None, scale)
    o.data.materials.append(mat(material))
    smooth(o)
    return o


def join(name):
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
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
    o.data.transform(Matrix.Translation(o.location))
    o.location = (0, 0, 0)
    return o


def export(name):
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if PREVIEW:
        preview(name)


def preview(name):
    scn = bpy.context.scene
    objs = [o for o in scn.objects if o.type == "MESH"]
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    ctr, rad = (mn + mx) / 2, (mx - mn).length / 2
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C"))
    scn.collection.objects.link(cam)
    cam.location = ctr + Vector((0.9, 1.2, 0.8)).normalized() * rad * 2.6
    cam.rotation_euler = (ctr - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    sun = bpy.data.objects.new("S", bpy.data.lights.new("S", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(45), 0, math.radians(30))
    scn.collection.objects.link(sun)
    cols = {"Glove_Leather": (0.62, 0.42, 0.2), "Glove_Cuff": (0.3, 0.22, 0.14), "Sleeve_HiVis": (0.95, 0.45, 0.05),
            "Sleeve_Stripe": (0.85, 0.85, 0.8), "Steel": (0.7, 0.7, 0.72), "ToolWood": (0.6, 0.42, 0.24),
            "Plastic_Red": (0.85, 0.15, 0.1), "Plastic_Black": (0.05, 0.05, 0.05), "Paint_Yellow": (0.95, 0.7, 0.05),
            "Gold": (1, 0.78, 0.3), "Bucket_Blue": (0.15, 0.38, 0.7), "Bucket_Grey": (0.45, 0.45, 0.47),
            "Metal_Dark": (0.15, 0.15, 0.16), "Rubber": (0.06, 0.06, 0.06), "Stone": (0.65, 0.6, 0.55)}
    for m in bpy.data.materials:
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*cols.get(m.name, (0.8, 0.2, 0.8)), 1)
    w = bpy.data.worlds.new("W")
    w.color = (0.5, 0.52, 0.55)
    scn.world = w
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scn.render.engine = eng
            break
        except TypeError:
            pass
    scn.render.resolution_x, scn.render.resolution_y = 480, 360
    os.makedirs(PREVIEW, exist_ok=True)
    scn.render.filepath = os.path.join(PREVIEW, name + ".png")
    bpy.ops.render.render(write_still=True)


# ----------------------------------------------------------------------------------------------- arm
def build_arm():
    """Right forearm in a hi-vis work jacket, leather glove making a fist around a shaft along Y."""
    reset()
    shaft_r = 0.019
    # four curled fingers: partial tori around the Y axis (the shaft), from the palm side over the top
    for k in range(4):
        y = -0.03 + k * 0.02
        R = shaft_r + 0.011 - (0.0015 if k in (0, 3) else 0)
        torus(f"Finger{k}", R, 0.0105 - 0.0008 * (k == 3), (0, y, 0), "Glove_Leather",
              rot=(math.pi / 2, 0, 0), arc=(math.radians(40), math.radians(320)))   # open towards the palm (+X)
    # palm and back of the hand (soft blocks), sitting on +X of the shaft
    cube("Palm", (0.035, 0.088, 0.075), (0.036, -0.0, -0.004), "Glove_Leather", bevel=0.012, subdiv=1)
    # thumb wraps over the top of the shaft towards -X
    cyl("Thumb1", 0.011, 0.035, (0.022, -0.04, 0.025), "Glove_Leather", rot=(0, math.radians(65), math.radians(20)), verts=12, subdiv=1)
    sphere("ThumbTip", 0.0115, (0.005, -0.046, 0.033), "Glove_Leather")
    # knuckle ridge
    cyl("Knuckles", 0.012, 0.085, (0.012, -0.0, 0.03), "Glove_Leather", rot=(math.pi / 2, 0, 0), verts=12)
    # wrist + glove cuff
    cyl("Wrist", 0.03, 0.06, (0.05, 0.065, -0.005), "Glove_Leather", rot=(math.radians(-80), 0, math.radians(-12)), verts=20)
    cyl("Cuff", 0.037, 0.05, (0.058, 0.1, -0.01), "Glove_Cuff", rot=(math.radians(-80), 0, math.radians(-12)), verts=20, r2=0.042)
    # sleeve: tapered towards the hand, long enough to leave the screen
    cyl("Sleeve", 0.07, 0.42, (0.1, 0.32, -0.05), "Sleeve_HiVis", rot=(math.radians(-80), 0, math.radians(-12)), verts=24, r2=0.046)
    cyl("Stripe", 0.065, 0.035, (0.09, 0.26, -0.045), "Sleeve_Stripe", rot=(math.radians(-80), 0, math.radians(-12)), verts=24, r2=0.062)
    cyl("SleeveCuff", 0.05, 0.04, (0.066, 0.135, -0.017), "Sleeve_HiVis", rot=(math.radians(-80), 0, math.radians(-12)), verts=24, r2=0.047)
    join("Arm")
    export("Arm")


# ----------------------------------------------------------------------------------------------- shovels
SHOVELS = [
    # level, blade width, blade length, shaft length, blade material, shaft material, extras
    (1, 0.13, 0.15, 0.42, "Plastic_Red", "Plastic_Red", "sand"),
    (2, 0.16, 0.24, 0.75, "Steel", "ToolWood", "spade"),
    (3, 0.24, 0.3, 0.85, "Steel", "ToolWood", "shovel"),
    (4, 0.3, 0.36, 0.95, "Steel", "ToolWood", "shovel"),
    (5, 0.36, 0.34, 0.95, "Paint_Yellow", "Metal_Dark", "bucket"),
    (6, 0.38, 0.38, 1.0, "Paint_Yellow", "Metal_Dark", "motor"),
    (7, 0.34, 0.4, 1.0, "Gold", "Gold", "gold"),
]


def blade(width, length, material, scoop=0.25, y0=0.0, teeth=False):
    """Curved scoop: a subdivided plane bent upwards at the sides, starting at y0 going towards -Y."""
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=10, y_subdivisions=10, size=1, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = "Blade"
    for v in o.data.vertices:
        x, y = v.co.x, v.co.y + 0.5            # y 0..1 along the blade
        v.co.x = x * width * (0.92 + 0.08 * (1 - y))
        v.co.y = y0 - y * length
        v.co.z = (abs(x) * 2) ** 2 * width * scoop - y * length * 0.12
    sol = o.modifiers.new("Solid", "SOLIDIFY")
    sol.thickness = 0.008
    o.data.materials.append(mat(material))
    smooth(o)
    if teeth:
        for k in range(5):
            x = (k - 2) / 4 * width * 0.9
            cube(f"Tooth{k}", (0.03, 0.05, 0.02), (x, y0 - length - 0.02, -length * 0.12), "Metal_Dark", bevel=0.005)
    return o


def build_shovels():
    for level, w, L, shaft, bm, sm, kind in SHOVELS:
        reset()
        r = 0.016 if kind != "sand" else 0.014
        # shaft from slightly behind the grip forward (-Y) to the blade socket
        cyl("Shaft", r, shaft, (0, -shaft / 2 + 0.12, 0), sm, rot=(math.pi / 2, 0, 0), verts=16)
        tip = -shaft + 0.12
        if kind in ("spade", "shovel", "gold"):
            # D-grip at the back end
            torus("DGrip", 0.045, 0.011, (0, 0.17, 0), sm if kind != "gold" else "Gold", rot=(0, math.pi / 2, 0))
            cyl("Socket", r * 1.35, 0.12, (0, tip + 0.02, -0.005), bm if bm != "Gold" else "Gold", rot=(math.pi / 2, 0, 0), verts=16, r2=r * 1.1)
        if kind == "sand":
            sphere("Knob", 0.022, (0, 0.13, 0), sm)
        blade(w, L, bm, scoop=0.35 if kind != "spade" else 0.05, y0=tip - 0.02, teeth=(kind == "bucket"))
        if kind == "motor":
            cube("Engine", (0.09, 0.14, 0.08), (0, tip * 0.45, 0.05), "Paint_Yellow", bevel=0.012, subdiv=1)
            cyl("Pull", 0.012, 0.05, (0.05, tip * 0.45, 0.08), "Rubber", rot=(0, math.pi / 2, 0), verts=10)
            cyl("Exhaust", 0.01, 0.06, (-0.04, tip * 0.45 + 0.05, 0.1), "Metal_Dark", verts=10)
        if kind in ("bucket", "motor"):
            cube("Grip", (0.05, 0.12, 0.05), (0, 0.0, 0), "Rubber", bevel=0.01)
        join(f"Shovel_{level}")
        export(f"Shovel_{level}")


# ----------------------------------------------------------------------------------------------- containers
def build_buckets():
    specs = [(0, 0.11, 0.24, "Bucket_Blue"), (1, 0.14, 0.3, "Bucket_Grey"), (2, 0.2, 0.22, "Bucket_Black_Tub")]
    for level, r, h, m in specs:
        reset()
        mname = "Bucket_Blue" if m == "Bucket_Blue" else "Bucket_Grey"
        top = -0.12                     # the rim hangs 12 cm below the fist
        if level < 2:
            # open bucket: tapered tube with a bottom, made from a cone with the top face removed
            bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=r * 0.82, radius2=r, depth=h, location=(0, 0, 0))
            o = bpy.context.active_object
            bm = bmesh.new()
            bm.from_mesh(o.data)
            topf = [f for f in bm.faces if f.calc_center_median().z > h / 2 - 1e-4]
            bmesh.ops.delete(bm, geom=topf, context="FACES_ONLY")
            bm.to_mesh(o.data)
            bm.free()
            sol = o.modifiers.new("Solid", "SOLIDIFY")
            sol.thickness = 0.006
            place(o, (0, 0, top - h / 2))
            o.data.materials.append(mat(mname))
            smooth(o)
            torus("Rim", r + 0.003, 0.006, (0, 0, top), mname)
            for z in (top - h * 0.35, top - h * 0.7):
                torus("Ring", r * (0.95 - 0.1 * (z - top) / -h) + 0.002, 0.004, (0, 0, z), mname)
            # wire bail from rim to the fist, in the XZ plane (the fist grips it along Y)
            torus("Bail", r + 0.01, 0.004, (0, 0, top), "Steel", rot=(math.pi / 2, 0, 0), arc=(0, math.pi))
            cyl("BailGrip", 0.012, 0.09, (0, 0, 0), "Plastic_Black", rot=(math.pi / 2, 0, 0), verts=12)
        else:
            # tub with two side handles; carried by one handle (at the origin)
            bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=r, depth=h, location=(0, 0, 0))
            o = bpy.context.active_object
            bm = bmesh.new()
            bm.from_mesh(o.data)
            topf = [f for f in bm.faces if f.calc_center_median().z > h / 2 - 1e-4]
            bmesh.ops.delete(bm, geom=topf, context="FACES_ONLY")
            bm.to_mesh(o.data)
            bm.free()
            sol = o.modifiers.new("Solid", "SOLIDIFY")
            sol.thickness = 0.008
            place(o, (-r - 0.03, 0, -0.03 - h / 2), None, (1, 0.8, 1))
            o.data.materials.append(mat("Rubber"))
            smooth(o)
            cube("Handle", (0.05, 0.11, 0.025), (-0.015, 0, -0.03), "Rubber", bevel=0.01)
        join(f"Bucket_{level}")
        export(f"Bucket_{level}")

    # pebble fill: a heap of pebbles on a disc (radius 1 m, scaled in Unity to the container)
    reset()
    import random
    rng = random.Random(9)
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1.0, depth=0.05, location=(0, 0, 0))
    base = bpy.context.active_object
    base.data.materials.append(mat("Stone"))
    for k in range(60):
        a = rng.random() * math.tau
        d = math.sqrt(rng.random()) * 0.85
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=(0, 0, 0))
        o = bpy.context.active_object
        s = rng.uniform(0.12, 0.2)
        place(o, (math.cos(a) * d, math.sin(a) * d, 0.04 + (1 - d) * 0.12), (rng.random(), rng.random(), rng.random()),
              (s * rng.uniform(1, 1.4), s, s * rng.uniform(0.5, 0.8)))
        o.data.materials.append(mat("Stone"))
        smooth(o)
    join("BucketFill")
    export("BucketFill")


build_arm()
build_shovels()
build_buckets()
print("DONE build_viewmodel")

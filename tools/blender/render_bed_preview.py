# Usage: python tools/blender/render_bed_preview.py -- <out.png> [repo_root]   (pip module bpy)
# Preview of the loose stone bed: same placement rules as PebbleScatter.BuildLoose (13 slots per layer in a
# shuffled 4x4 grid per square metre, three visible layers packed 0.45 apart, hero pebbles 30/20/15/10/10/8/7, rare sorts),
# dark ground 1.5 layers lower, a few picked gaps. Cycles render for the user.
import math, random, sys, os
import bpy
from mathutils import Vector, Euler, Matrix
ARGS = sys.argv[sys.argv.index("--") + 1:]
ROOT = os.path.abspath(ARGS[1]) if len(ARGS) > 1 else os.path.abspath(".")
OUT = os.path.abspath(ARGS[0])
TEX = ROOT + "/Assets/_Game/Textures/Generated/Pebbles"
ids = ["granit", "kalk", "sandstein", "basalt", "quarz", "gneis", "flint", "schiefer", "achat", "ammonit"]
smooth = [0.3, 0.15, 0.12, 0.3, 0.6, 0.4, 0.6, 0.35, 0.78, 0.25]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=ROOT + "/Assets/_Game/Models/PebblesHero.fbx")
src = {}
for o in list(bpy.context.scene.objects):
    if o.type != "MESH": continue
    k = int(o.name.split("_")[1][:2])
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.select_set(False)
    m = bpy.data.materials.new("M_" + ids[k]); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    a = nt.nodes.new("ShaderNodeTexImage"); a.image = bpy.data.images.load(f"{TEX}/T_Hero_{ids[k]}_Albedo.png")
    nt.links.new(a.outputs[0], b.inputs["Base Color"])
    n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(f"{TEX}/T_Hero_{ids[k]}_Normal.png"); n.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(n.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 1 - smooth[k]
    o.data.materials.clear(); o.data.materials.append(m)
    o.hide_render = True; o.location = (0, 0, -50)
    src[k] = o
plain = [0, 1, 2, 3, 5, 6, 7]; w = [30, 20, 15, 10, 10, 8, 7]
rng = random.Random(4)
P, T = 13, 13 / 64.0
N = 5                                   # 5 x 5 m patch
count = {}
for x in range(N):
    for z in range(N):
        count[(x, z)] = 13 * 6 + rng.randint(0, 12)   # ~6 layers, partially filled top
def top_layer(x, z): return (count[(x, z)] - 1) // P
def layer_top(x, z):
    x = min(max(x, 0), N - 1); z = min(max(z, 0), N - 1)
    return (top_layer(x, z) + 1) * T
def surf(px, pz):
    fx, fz = px, pz
    i, j = int(math.floor(fx)), int(math.floor(fz)); tx, tz = fx - i, fz - j
    a, b, c, d = layer_top(i, j), layer_top(i + 1, j), layer_top(i, j + 1), layer_top(i + 1, j + 1)
    return a + (b - a) * tx + (c - a) * tz + (a - b - c + d) * tx * tz
holes = set()
for _ in range(14):
    x, z = rng.randrange(1, N - 1), rng.randrange(1, N - 1); holes.add((x, z, count[(x, z)] - 1 - rng.randint(0, 9)))
coll = bpy.context.scene.collection
for x in range(N):
    for z in range(N):
        if x in (0, N - 1) or z in (0, N - 1): pass
        top = count[(x, z)]; tl = top_layer(x, z)
        cellh = rng.random()
        for slot in range(max(0, (tl - 2) * P), top):
            if (x, z, slot) in holes: continue
            layer, k = divmod(slot, P)
            g = (k * 5 + layer * 7 + int(cellh * 16)) & 15
            px = x + ((g & 3) + 0.5 + (rng.random() - 0.5) * 0.6) * 0.25
            pz = z + ((g >> 2) + 0.5 + (rng.random() - 0.5) * 0.6) * 0.25
            base = surf(px, pz) - T - (tl - layer) * T * 0.45
            u = rng.random()
            if u < 0.04: kind = 4
            elif u < 0.048: kind = 8
            elif u < 0.0485 or (x, z, slot) == (2, 2, top - 1): kind = 9
            else:
                r = rng.random() * sum(w); kind = plain[-1]
                for t, ww in zip(plain, w):
                    r -= ww
                    if r < 0: kind = t; break
            o = src[kind].copy(); o.data = src[kind].data; coll.objects.link(o); o.hide_render = False
            hs = 1.0 + 0.3 * rng.random()
            o.scale = (hs * (0.92 + 0.16 * rng.random()), hs * (0.92 + 0.16 * rng.random()), hs * (0.9 + 0.2 * rng.random()))
            tilt = 40 if rng.random() < 0.2 else 18
            if kind in (4, 8, 9): tilt = 12; o.scale = (hs, hs, hs)
            o.rotation_euler = Euler((math.radians((rng.random() * 2 - 1) * tilt), math.radians((rng.random() * 2 - 1) * tilt), rng.random() * math.tau))
            o.location = (px, pz, base + 0.01)
# dark ground one layer below the actual surface (shader _KW_BedSink)
bpy.ops.mesh.primitive_plane_add(size=N + 2, location=(N / 2, N / 2, 0))
gr = bpy.context.active_object
bm = bpy.data.materials.new("Gap"); bm.use_nodes = True
bm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.05, 0.045, 0.04, 1)
gr.data.materials.append(bm)
gr.location.z = 6 * T - 2.5 * T + 0.02
scn = bpy.context.scene
scn.render.engine = "CYCLES"; scn.cycles.device = "CPU"; scn.cycles.samples = 48; scn.cycles.use_denoising = True
scn.view_settings.view_transform = "AgX"; scn.view_settings.exposure = -0.8
world = bpy.data.worlds.new("W"); world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.62, 0.72, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.5
scn.world = world
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.2; sun.data.angle = math.radians(4)
sun.data.color = (1, 0.93, 0.82); sun.rotation_euler = (math.radians(55), 0, math.radians(-40)); coll.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.lens = 28; coll.objects.link(cam)
cam.location = (N / 2, -0.4, 6 * T + 1.65)
target = Vector((N / 2, 2.4, 6 * T - 0.2))
cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler(); scn.camera = cam
scn.render.resolution_x, scn.render.resolution_y = 1600, 900
scn.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print("rendered", OUT)

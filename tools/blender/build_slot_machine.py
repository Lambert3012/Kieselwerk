"""Slot machine "Steinreich" (plan 18 Pausenraum) and its six reel symbols.

python tools/blender/build_slot_machine.py -- <repo_root> [--render]      (pip module bpy)
blender -b --factory-startup -P tools/blender/build_slot_machine.py -- <repo_root> [--render]

Output:
  Assets/_Game/Models/Yard/SlotMachine.fbx       old wall-standing one-armed bandit, pivot bottom centre, front = -Y
                                                 child "Lever" (pivot at its hinge) for the pull animation,
                                                 children "Reel_0..2" (pivot on the reel axis) for spinning
  Assets/_Game/Resources/Slots/<id>.png          256 px reel symbols on transparent background
                                                 (kiesel, quarz, schaufel, achat, ammonit, diamant)
  docs/art/automat.png                           render of the cabinet (--render)
Material names follow the yard palette (KW.EditorTools.Palette): Paint_Orange, Paint_Yellow, Metal_Grey,
Metal_Dark, Sign_Black, Sign_Yellow, Glass, Light_Emissive, Wood, Rubber.
The reel symbols reuse the hero pebbles (PebblesHero.fbx + baked textures, build_hero_pebbles.py).
"""
import math
import os
import sys

import bpy  # first: with the pip module, bmesh/mathutils only exist after bpy is loaded
import bmesh
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS and not ARGS[0].startswith("--") else ".")
RENDER = "--render" in ARGS
MOD = os.path.join(ROOT, "Assets", "_Game", "Models")
TEX = os.path.join(ROOT, "Assets", "_Game", "Textures", "Generated", "Pebbles")
ICONS = os.path.join(ROOT, "Assets", "_Game", "Resources", "Slots")
ART = os.path.join(ROOT, "docs", "art")
for d in (os.path.join(MOD, "Yard"), ICONS, ART):
    os.makedirs(d, exist_ok=True)

PALETTE = {"Paint_Orange": (0.80, 0.30, 0.06), "Paint_Yellow": (0.95, 0.70, 0.05), "Metal_Grey": (0.75, 0.75, 0.76),
           "Metal_Dark": (0.12, 0.12, 0.13), "Sign_Black": (0.03, 0.03, 0.03), "Sign_Yellow": (1.0, 0.8, 0.1),
           "Glass": (0.35, 0.45, 0.5), "Light_Emissive": (1.0, 0.9, 0.6), "Wood": (0.45, 0.28, 0.15),
           "Rubber": (0.05, 0.05, 0.05), "Paper": (0.93, 0.9, 0.82), "Paint_Red": (0.7, 0.07, 0.05)}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def finish(o, bevel=0.01, segs=2):
    if bevel > 0:
        b = o.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = segs
        b.limit_method = "ANGLE"
        b.angle_limit = math.radians(35)
    o.modifiers.new("WN", "WEIGHTED_NORMAL").keep_sharp = True
    return o


def box(name, size, loc, material, bevel=0.01):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat(material))
    return finish(o, bevel)


def cyl(name, r, depth, loc, material, rot=(0, 0, 0), verts=32, bevel=0.005):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat(material))
    for p in o.data.polygons:
        p.use_smooth = True
    return finish(o, bevel)


def sphere(name, r, loc, material, seg=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=r, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat(material))
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def text(name, body, loc, size, material, extrude=0.004):
    bpy.ops.object.text_add(location=loc, rotation=(math.radians(90), 0, 0))
    o = bpy.context.active_object
    o.name = name
    o.data.body = body
    o.data.size = size
    o.data.align_x = "CENTER"
    o.data.align_y = "CENTER"
    o.data.extrude = extrude
    o.data.materials.append(mat(material))
    bpy.ops.object.convert(target="MESH")
    return o


def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    for o in objs:
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    return o


# ------------------------------------------------------------------------------------------------ cabinet
def build_cabinet():
    reset()
    W, D, H = 0.72, 0.55, 1.78
    fy = -D / 2
    body = [
        box("Base", (W + 0.06, D + 0.06, 0.12), (0, 0, 0.06), "Metal_Dark", 0.015),
        # lower body, an open reel bay (back wall + side cheeks), the head with the marquee
        box("Body", (W, D, 0.9), (0, 0, 0.12 + 0.45), "Paint_Orange", 0.03),
        box("BayL", (0.06, D, 0.38), (-W / 2 + 0.03, 0, 1.2), "Paint_Orange", 0.01),
        box("BayR", (0.06, D, 0.38), (W / 2 - 0.03, 0, 1.2), "Paint_Orange", 0.01),
        box("BayBack", (W, 0.1, 0.38), (0, D / 2 - 0.05, 1.2), "Paint_Orange", 0.01),
        box("Head", (W, D * 0.82, 0.34), (0, D * 0.09, 1.38 + 0.17), "Paint_Orange", 0.03),
        box("Trim_L", (0.04, D + 0.02, 1.62), (-W / 2 - 0.01, 0, 0.12 + 0.81), "Metal_Grey", 0.012),
        box("Trim_R", (0.04, D + 0.02, 1.62), (W / 2 + 0.01, 0, 0.12 + 0.81), "Metal_Grey", 0.012),
        # belly door with coin tray
        box("Belly", (W - 0.12, 0.02, 0.5), (0, fy - 0.005, 0.5), "Paint_Red", 0.01),
        box("Tray", (0.42, 0.14, 0.08), (0, fy - 0.07, 0.3), "Metal_Grey", 0.01),
        box("TrayIn", (0.38, 0.12, 0.05), (0, fy - 0.075, 0.33), "Sign_Black", 0.0),
        box("Shelf", (W + 0.02, 0.16, 0.05), (0, fy - 0.07, 0.86), "Metal_Grey", 0.012),
        box("CoinSlot", (0.12, 0.03, 0.08), (0.22, fy - 0.02, 0.97), "Metal_Grey", 0.008),
        box("CoinSlotHole", (0.008, 0.035, 0.05), (0.22, fy - 0.025, 0.97), "Sign_Black", 0.0),
        # reel window: dark frame, glass in front of the reels
        box("WinTop", (W - 0.06, 0.05, 0.04), (0, fy - 0.01, 1.35), "Metal_Grey", 0.012),
        box("WinBot", (W - 0.06, 0.05, 0.04), (0, fy - 0.01, 1.05), "Metal_Grey", 0.012),
        box("WinL", (0.04, 0.05, 0.34), (-(W - 0.1) / 2, fy - 0.01, 1.2), "Metal_Grey", 0.012),
        box("WinR", (0.04, 0.05, 0.34), ((W - 0.1) / 2, fy - 0.01, 1.2), "Metal_Grey", 0.012),
        box("Div1", (0.012, 0.03, 0.26), (-0.095, fy + 0.02, 1.2), "Metal_Dark", 0.0),
        box("Div2", (0.012, 0.03, 0.26), (0.095, fy + 0.02, 1.2), "Metal_Dark", 0.0),
        box("WindowBack", (W - 0.14, 0.03, 0.3), (0, fy + 0.4, 1.2), "Sign_Black", 0.0),
        box("PayLine", (W - 0.14, 0.006, 0.008), (0, fy - 0.05, 1.2), "Paint_Red", 0.0),
        # marquee: yellow sign with name and a row of bulbs
        box("Marquee", (W - 0.04, 0.04, 0.24), (0, fy + D * 0.18 - 0.02, 1.58), "Sign_Yellow", 0.01),
        box("MarqueeTop", (W + 0.04, D * 0.86, 0.05), (0, D * 0.09, 1.745), "Metal_Grey", 0.012),
    ]
    body.append(text("Name", "STEINREICH", (0, fy + D * 0.18 - 0.045, 1.6), 0.085, "Sign_Black"))
    body.append(text("Sub", "3 DIAMANTEN = 1000×", (0, fy + D * 0.18 - 0.045, 1.5), 0.035, "Paint_Red"))
    for i in range(9):
        x = -W / 2 + 0.06 + i * (W - 0.12) / 8
        body.append(sphere(f"Bulb{i}", 0.018, (x, fy + D * 0.18 - 0.045, 1.685), "Light_Emissive", 12))
    for i in range(6):
        z = 0.25 + i * 0.22
        for sx in (-1, 1):
            body.append(sphere(f"SideBulb{i}{sx}", 0.014, (sx * (W / 2 + 0.035), fy + 0.04, z), "Light_Emissive", 10))
    # paytable card on the belly
    body.append(box("Card", (0.36, 0.006, 0.2), (-0.12, fy - 0.017, 0.62), "Paper", 0.0))
    for k, line in enumerate(("◆◆◆ 1000", "AMMONIT 100", "ACHAT 50", "SCHAUFEL 25")):
        body.append(text(f"Pay{k}", line, (-0.12, fy - 0.022, 0.69 - k * 0.045), 0.028, "Sign_Black", 0.001))
    cab = join(body, "SlotMachine")

    # reels: three drums on a common axis behind the window (children, so the game can spin them)
    reels = []
    for i in range(3):
        x = (i - 1) * 0.19
        r = cyl(f"Reel_{i}", 0.16, 0.16, (x, fy + 0.2, 1.2), "Paper", rot=(0, math.radians(90), 0), verts=24, bevel=0.004)
        bands = []
        # the six reel symbols as decals around the drum (material "Sym_<id>" = the page's icon PNG, alpha-clipped
        # in Unity); each reel starts at another symbol so the window never shows three of a kind at rest
        syms = ("diamant", "ammonit", "achat", "schaufel", "quarz", "kiesel")
        for k in range(6):
            # 15° below the front: seen from eye height (~1.65 m, 0.9 m away) the symbol then sits right behind the
            # pay line, which is 9 cm in front of the drum
            a = k / 6 * math.tau - math.radians(15)
            sym = syms[(k + i * 2) % 6]
            bpy.ops.mesh.primitive_plane_add(size=1, location=(x, fy + 0.2 - 0.163 * math.cos(a), 1.2 + 0.163 * math.sin(a)))
            b = bpy.context.active_object
            b.name = f"Sym{i}{k}"
            b.scale = (0.13, 0.13, 1.0)
            b.rotation_euler = (math.radians(90) - a, 0, 0)   # face outwards, symbol upright at the front
            b.data.materials.append(mat("Sym_" + sym))
            bands.append(b)
        r = join([r] + bands, f"Reel_{i}")
        bpy.context.scene.cursor.location = (x, fy + 0.2, 1.2)
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
        r.parent = cab
        reels.append(r)

    # lever on the right side: hinge, arm, red ball
    hinge = (W / 2 + 0.07, 0.02, 1.0)
    lever = join([
        cyl("LeverHub", 0.05, 0.06, hinge, "Metal_Grey", rot=(0, math.radians(90), 0), verts=20),
        cyl("LeverArm", 0.014, 0.5, (hinge[0] + 0.03, hinge[1], hinge[2] + 0.25), "Metal_Grey", verts=12),
        sphere("LeverBall", 0.05, (hinge[0] + 0.03, hinge[1], hinge[2] + 0.52), "Paint_Red", 20),
    ], "Lever")
    bpy.context.scene.cursor.location = hinge
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    lever.parent = cab

    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.select_all(action="SELECT")
    path = os.path.join(MOD, "Yard", "SlotMachine.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", path)
    if RENDER:
        render_cabinet(cab)


def shade_palette():
    for m in bpy.data.materials:
        m.use_nodes = True
        bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None or m.name not in PALETTE:
            continue
        c = PALETTE[m.name]
        bsdf.inputs["Base Color"].default_value = (*c, 1)
        bsdf.inputs["Roughness"].default_value = 0.35 if m.name.startswith(("Metal", "Paint", "Glass")) else 0.6
        if m.name == "Metal_Grey":
            bsdf.inputs["Metallic"].default_value = 1.0
            bsdf.inputs["Roughness"].default_value = 0.2
        if m.name == "Light_Emissive":
            bsdf.inputs["Emission Color"].default_value = (1.0, 0.85, 0.5, 1)
            bsdf.inputs["Emission Strength"].default_value = 6.0


def studio(scn, samples=64):
    scn.render.engine = "CYCLES"
    scn.cycles.device = "CPU"
    scn.cycles.samples = samples
    scn.cycles.use_denoising = True
    scn.view_settings.view_transform = "AgX"
    scn.view_settings.exposure = -0.6
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.35, 0.38, 0.42, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
    scn.world = world
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3.0
    sun.data.angle = math.radians(8)
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
    scn.collection.objects.link(sun)


def camera(scn, target, loc, lens=50):
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = lens
    scn.collection.objects.link(cam)
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    return cam


def render_cabinet(cab):
    scn = bpy.context.scene
    shade_palette()
    studio(scn, 96)
    bpy.ops.mesh.primitive_plane_add(size=8, location=(0, 0, 0))
    floor = bpy.context.active_object
    fm = bpy.data.materials.new("Floor")
    fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.25, 0.23, 0.2, 1)
    floor.data.materials.append(fm)
    scn.render.resolution_x, scn.render.resolution_y = 900, 1200
    camera(scn, (0, 0, 0.95), (1.15, -2.6, 1.55), 45)
    scn.render.filepath = os.path.join(ART, "automat.png")
    bpy.ops.render.render(write_still=True)
    print("rendered", scn.render.filepath)


# ------------------------------------------------------------------------------------------------ reel symbols
HERO = {"kiesel": (0, "granit"), "quarz": (4, "quarz"), "achat": (8, "achat"), "ammonit": (9, "ammonit")}


def hero_material(tex_id):
    m = bpy.data.materials.new("Icon_" + tex_id)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    a = nt.nodes.new("ShaderNodeTexImage")
    a.image = bpy.data.images.load(os.path.join(TEX, f"T_Hero_{tex_id}_Albedo.png"))
    nt.links.new(a.outputs["Color"], bsdf.inputs["Base Color"])
    r = nt.nodes.new("ShaderNodeTexImage")
    r.image = bpy.data.images.load(os.path.join(TEX, f"T_Hero_{tex_id}_Rough.png"))
    r.image.colorspace_settings.name = "Non-Color"
    nt.links.new(r.outputs["Color"], bsdf.inputs["Roughness"])
    n = nt.nodes.new("ShaderNodeTexImage")
    n.image = bpy.data.images.load(os.path.join(TEX, f"T_Hero_{tex_id}_Normal.png"))
    n.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(n.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])
    return m


def symbol_object(sym):
    if sym in HERO:
        k, tex_id = HERO[sym]
        bpy.ops.import_scene.fbx(filepath=os.path.join(MOD, "PebblesHero.fbx"))
        keep = None
        for o in list(bpy.context.selected_objects):
            if o.name.startswith(f"Hero_{k:02d}"):
                keep = o
            else:
                bpy.data.objects.remove(o)
        keep.data.materials.clear()
        keep.data.materials.append(hero_material(tex_id))
        keep.location = (0, 0, 0)          # rotation/scale stay: they undo the FBX Y-up conversion
        bpy.context.view_layer.update()
        return keep
    if sym == "diamant":
        # brilliant cut: crown + pavilion from two cones
        bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.1, radius2=0.06, depth=0.04, location=(0, 0, 0.02))
        crown = bpy.context.active_object
        bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.0, radius2=0.1, depth=0.09, location=(0, 0, -0.045))
        pav = bpy.context.active_object
        d = join([crown, pav], "Diamond")
        m = bpy.data.materials.new("Diamond")
        m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (0.85, 0.95, 1.0, 1)
        b.inputs["Roughness"].default_value = 0.0
        b.inputs["Transmission Weight"].default_value = 1.0
        b.inputs["IOR"].default_value = 2.42
        d.data.materials.append(m)
        # classic side view (table up, point down), a little tilted so the crown facets catch the light
        d.rotation_euler = (math.radians(-12), 0, math.radians(11))
        return d
    if sym == "schaufel":
        blade = box("Blade", (0.12, 0.012, 0.15), (0, 0, -0.08), "Metal_Grey", 0.01)
        shaft = cyl("Shaft", 0.012, 0.26, (0, 0, 0.12), "Wood", verts=12)
        grip = box("Grip", (0.09, 0.025, 0.025), (0, 0, 0.26), "Rubber", 0.008)
        s = join([blade, shaft, grip], "Shovel")
        shade_palette()
        s.rotation_euler = (math.radians(90), 0, math.radians(35))   # lying flat, blade up to the camera
        return s
    raise ValueError(sym)


def render_icons():
    only = ARGS[ARGS.index("--symbol") + 1] if "--symbol" in ARGS else None   # e.g. --icons-only --symbol diamant
    for sym in ("kiesel", "quarz", "schaufel", "achat", "ammonit", "diamant"):
        if only and sym != only:
            continue
        reset()
        scn = bpy.context.scene
        o = symbol_object(sym)
        studio(scn, 48)
        scn.render.film_transparent = True
        scn.render.resolution_x = scn.render.resolution_y = 256
        bpy.context.view_layer.update()
        corners = [o.matrix_world @ Vector(c) for c in o.bound_box]
        ctr = sum(corners, Vector()) / 8
        rad = max((c - ctr).length for c in corners)
        view = Vector((0.0, -0.45, 1.0))
        if sym == "diamant":
            # a dark world with bright light strips: glass only reads as a gem through high-contrast reflections
            scn.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.7, 0.85, 1)
            scn.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
            scn.view_settings.exposure = 0.0
            scn.cycles.samples = 160
            scn.cycles.transmission_bounces = 16
            scn.cycles.max_bounces = 24
            for i, (loc, col, e) in enumerate((((-0.5, -0.6, 0.6), (1, 1, 1), 400), ((0.55, -0.4, 0.3), (0.6, 0.85, 1), 300),
                                               ((0.0, 0.5, 0.8), (1, 1, 1), 350), ((0.3, -0.7, -0.4), (1, 0.6, 0.9), 160))):
                bpy.ops.mesh.primitive_plane_add(size=0.6, location=loc)
                strip = bpy.context.active_object
                strip.scale = (1.0, 0.25, 1.0)
                strip.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("Z", "Y").to_euler()
                em = bpy.data.materials.new(f"Strip{i}")
                em.use_nodes = True
                nt = em.node_tree
                nt.nodes.remove(nt.nodes["Principled BSDF"])
                emis = nt.nodes.new("ShaderNodeEmission")
                emis.inputs["Color"].default_value = (*col, 1)
                emis.inputs["Strength"].default_value = e
                nt.links.new(emis.outputs[0], nt.nodes["Material Output"].inputs[0])
                strip.data.materials.append(em)
                strip.visible_camera = False   # only seen in the facets
            view = Vector((0.0, -1.0, 0.38))
        cam = camera(scn, ctr, ctr + view.normalized() * rad * (3.0 if sym == "schaufel" else 2.35), 50)
        scn.render.filepath = os.path.join(ICONS, f"{sym}.png")
        bpy.ops.render.render(write_still=True)
        print("rendered", scn.render.filepath)


ALBUM = ("granit", "kalk", "sandstein", "basalt", "quarz", "gneis", "flint", "schiefer", "achat", "ammonit")   # Hero_00..09


def render_album():
    """Pebble book pictures (plan 18 top 4): every hero pebble on a transparent background, lit like the reel
    symbols, 256 px -> Assets/_Game/Resources/Kiesel/<id>.png (AlbumPanel)."""
    out = os.path.join(ROOT, "Assets", "_Game", "Resources", "Kiesel")
    os.makedirs(out, exist_ok=True)
    for k, tex_id in enumerate(ALBUM):
        reset()
        scn = bpy.context.scene
        bpy.ops.import_scene.fbx(filepath=os.path.join(MOD, "PebblesHero.fbx"))
        keep = None
        for o in list(bpy.context.selected_objects):
            if o.name.startswith(f"Hero_{k:02d}"):
                keep = o
            else:
                bpy.data.objects.remove(o)
        keep.data.materials.clear()
        keep.data.materials.append(hero_material(tex_id))
        keep.location = (0, 0, 0)
        studio(scn, 64)
        scn.render.film_transparent = True
        scn.render.resolution_x = scn.render.resolution_y = 256
        bpy.context.view_layer.update()
        corners = [keep.matrix_world @ Vector(c) for c in keep.bound_box]
        ctr = sum(corners, Vector()) / 8
        rad = max((c - ctr).length for c in corners)
        camera(scn, ctr, ctr + Vector((0.25, -0.55, 0.8)).normalized() * rad * 2.6, 50)
        scn.render.filepath = os.path.join(out, f"{tex_id}.png")
        bpy.ops.render.render(write_still=True)
        print("rendered", scn.render.filepath)


if "--album" in ARGS:
    render_album()
    sys.exit(0)
if "--icons-only" not in ARGS:
    build_cabinet()
if "--no-icons" not in ARGS:
    render_icons()

"""Ten hand-designed pebbles ("Hero-Kiesel"), each its own rock type with baked textures.

blender -b --factory-startup -P tools/blender/build_hero_pebbles.py -- <repo_root> [--render] [--only <id>] [--size 512]
(or with the pip module: python tools/blender/build_hero_pebbles.py -- <repo_root> --render)

Per stone: a high-poly sculpt (macro shape + rock-specific relief) and a game mesh (~900 triangles, UV unwrapped).
The high-poly material is procedural; colour, roughness and tangent normals are baked onto the game mesh.

Output:
  Assets/_Game/Models/PebblesHero.fbx                       objects Hero_00..09 (pivot at the bottom, ~0.15-0.26 m)
  Assets/_Game/Models/PebblesHeroLow.fbx                    the same stones decimated to ~200 triangles (same UVs) for the
                                                            middle ring of the stone bed (--low-only: just this, from the FBX)
  Assets/_Game/Textures/Generated/Pebbles/T_Hero_<id>_Albedo.png / _Normal.png / _Rough.png
  docs/art/kiesel/<nn>_<id>.png, docs/art/kiesel/uebersicht.png   (only with --render, Cycles CPU)
Material names on the FBX: Hero_<id> (one material per stone).
"""
import math
import os
import random
import sys

import bpy  # first: with the pip module, bmesh/mathutils only exist after bpy is loaded
import bmesh
from mathutils import Vector, noise

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS and not ARGS[0].startswith("--") else ".")
RENDER = "--render" in ARGS
ONLY = ARGS[ARGS.index("--only") + 1] if "--only" in ARGS else None
SIZE = int(ARGS[ARGS.index("--size") + 1]) if "--size" in ARGS else 512
TEX = os.path.join(ROOT, "Assets", "_Game", "Textures", "Generated", "Pebbles")
MOD = os.path.join(ROOT, "Assets", "_Game", "Models")
ART = os.path.join(ROOT, "docs", "art", "kiesel")
for d in (TEX, MOD, ART):
    os.makedirs(d, exist_ok=True)

# ------------------------------------------------------------------------------------------------ the ten stones
# size: half extents in metres (x long axis, y, z height) · lumpy: macro bumps · relief: what the surface carries
STONES = [
    dict(id="granit", de="Granit-Kiesel", size=(0.115, 0.085, 0.060), lumpy=0.05, seed=11, relief="grain",
         base=(0.50, 0.47, 0.45), spots=[((0.06, 0.06, 0.07), 0.16), ((0.80, 0.76, 0.70), 0.14), ((0.70, 0.46, 0.40), 0.12)],
         rough=(0.55, 0.75)),
    dict(id="kalk", de="Kalkstein", size=(0.125, 0.090, 0.055), lumpy=0.06, seed=23, relief="pits",
         base=(0.72, 0.66, 0.55), spots=[((0.60, 0.54, 0.44), 0.10)], rough=(0.70, 0.90)),
    dict(id="sandstein", de="Roter Sandstein", size=(0.120, 0.095, 0.070), lumpy=0.05, seed=37, relief="layers",
         base=(0.50, 0.22, 0.14), spots=[((0.62, 0.36, 0.24), 0.05)], rough=(0.80, 0.95)),
    dict(id="basalt", de="Basalt", size=(0.105, 0.090, 0.075), lumpy=0.05, seed=41, relief="vesicles",
         base=(0.12, 0.12, 0.13), spots=[((0.22, 0.20, 0.18), 0.08)], rough=(0.55, 0.80)),
    dict(id="quarz", de="Milchquarz", size=(0.095, 0.075, 0.065), lumpy=0.08, seed=53, relief="facets",
         base=(0.90, 0.88, 0.84), spots=[((0.86, 0.72, 0.56), 0.12)], rough=(0.18, 0.40)),
    dict(id="gneis", de="Gebänderter Gneis", size=(0.130, 0.085, 0.060), lumpy=0.04, seed=61, relief="bands",
         base=(0.66, 0.64, 0.62), spots=[((0.16, 0.16, 0.17), 0.45)], rough=(0.45, 0.70)),
    dict(id="flint", de="Feuerstein", size=(0.110, 0.080, 0.065), lumpy=0.12, seed=71, relief="cortex",
         base=(0.20, 0.21, 0.23), spots=[((0.90, 0.88, 0.82), 0.40)], rough=(0.15, 0.85)),
    dict(id="schiefer", de="Schiefer", size=(0.135, 0.100, 0.028), lumpy=0.05, seed=83, relief="slate",
         base=(0.30, 0.33, 0.37), spots=[((0.40, 0.42, 0.45), 0.30)], rough=(0.45, 0.65)),
    dict(id="achat", de="Achat", size=(0.100, 0.085, 0.060), lumpy=0.06, seed=97, relief="agate",
         base=(0.70, 0.30, 0.12), spots=[((0.95, 0.85, 0.70), 0.0), ((0.45, 0.16, 0.07), 0.0)], rough=(0.10, 0.30)),
    dict(id="ammonit", de="Ammonit (Fossil)", size=(0.110, 0.100, 0.045), lumpy=0.05, seed=101, relief="ammonite",
         base=(0.70, 0.62, 0.48), spots=[((0.36, 0.29, 0.21), 0.0)], rough=(0.60, 0.85)),
]


# ------------------------------------------------------------------------------------------------ helpers
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def fbm(p, octaves=4):
    return noise.fractal(p, 0.6, 2.0, octaves, noise_basis="PERLIN_NEW")


def macro_shape(spec, v):
    """Rounded river-pebble shape: superellipsoid-ish scaling + low-frequency lumps + one flatter bottom."""
    sx, sy, sz = spec["size"]
    rnd = random.Random(spec["seed"])
    off = Vector((rnd.random() * 50, rnd.random() * 50, rnd.random() * 50))
    d = v.normalized()
    # a little egg asymmetry along the long axis
    egg = 1.0 + 0.10 * d.x * (1 if spec["seed"] % 2 else -1)
    # river pebbles are smooth: two broad lumps at most, no small bumps
    lump = 1.0 + spec["lumpy"] * fbm(d * 0.9 + off, 2)
    p = Vector((d.x * sx * egg, d.y * sy, d.z * sz)) * lump
    if p.z < 0:                       # pebbles rest on a slightly flattened side
        p.z *= 0.82
    return p


def pit(p, r):
    """Smooth round dent (0..1) around the nearest voronoi feature point - no steps between cells."""
    d = noise.voronoi(p)[0][0]
    k = max(0.0, 1.0 - d / r)
    return k * k * (3 - 2 * k)


def relief(spec, p, n):
    """Small-scale displacement (metres along the normal) for the high-poly sculpt."""
    r = spec["relief"]
    q = p * 40.0
    if r == "grain":
        return 0.0006 * noise.noise(q * 3.0)
    if r == "pits":
        return -0.0016 * pit(p * 70.0, 0.32) + 0.0005 * noise.noise(q * 2)
    if r == "layers":
        # fine bedding planes, kept shallow (deep ones looked like a walnut)
        return 0.0004 * math.sin(p.z * 420 + 3 * noise.noise(q * 0.5)) + 0.0004 * noise.noise(q * 4)
    if r == "vesicles":
        return -0.0026 * pit(p * 55.0, 0.24) + 0.0004 * noise.noise(q * 3)
    if r == "facets":
        # quartz: worn, slightly wavy surface with a few soft dents
        return 0.0012 * noise.noise(p * 14.0) - 0.0012 * pit(p * 18.0, 0.3)
    if r == "bands":
        return 0.0009 * math.sin((p.x * 0.4 + p.z) * 260 + 4 * noise.noise(q * 0.3))
    if r == "cortex":
        return 0.0015 * max(0.0, noise.noise(p * 14.0) - 0.1) + 0.0004 * noise.noise(q * 5)
    if r == "slate":
        return 0.0010 * abs(math.sin(p.z * 900)) * (1 if abs(n.z) < 0.6 else 0.2) + 0.0003 * noise.noise(q * 2)
    if r == "agate":
        return 0.0004 * noise.noise(q * 2)
    if r == "ammonite":
        return ammonite_height(spec, p, n)
    return 0.0


def ammonite_rel(spec, p):
    sx, sy, _ = spec["size"]
    x, y = p.x / (sx * 0.78), p.y / (sy * 0.78)
    return x, y, math.hypot(x, y)


def ammonite_pattern(spec, p):
    """Log-spiral whorl seams + radial ribs on the top face. Returns (groove 0..1, rib 0..1, inside 0..1)."""
    x, y, r = ammonite_rel(spec, p)
    if r < 1e-4:
        return 0.0, 0.0, 1.0
    th = math.atan2(y, x)
    growth = 2.2                                   # each whorl is 2.2x wider than the one inside
    t = (math.log(r) / math.log(growth)) - th / (2 * math.pi)
    seam = abs(((t % 1.0) + 1.0) % 1.0 - 0.5) * 2  # 1 at the seam, 0 between
    groove = max(0.0, (seam - 0.82) / 0.18)
    rib = 0.5 + 0.5 * math.cos(th * 34 + 6 * r)
    inside = max(0.0, min(1.0, (1.0 - r) / 0.12))
    return groove, rib, inside


def ammonite_height(spec, p, n):
    if n.z < 0.35:
        return 0.0003 * noise.noise(p * 80)
    groove, rib, inside = ammonite_pattern(spec, p)
    return inside * (-0.0045 * groove + 0.0010 * rib) * min(1.0, (n.z - 0.35) / 0.3)


def sculpt(spec, subdiv, detail):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=1.0)
    o = bpy.context.active_object
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for v in bm.verts:
        v.co = macro_shape(spec, v.co)
    if detail:
        bm.normal_update()
        base = [(v, v.co.copy(), v.normal.copy()) for v in bm.verts]
        for v, p, n in base:
            v.co = p + n * relief(spec, p, n)
    # pivot at the bottom
    zmin = min(v.co.z for v in bm.verts)
    for v in bm.verts:
        v.co.z -= zmin
    bm.to_mesh(o.data)
    bm.free()
    for poly in o.data.polygons:
        poly.use_smooth = True
    return o


# ------------------------------------------------------------------------------------------------ procedural material
def node(nt, kind, loc, **inputs):
    n = nt.nodes.new(kind)
    n.location = loc
    for k, v in inputs.items():
        n.inputs[k].default_value = v
    return n


def ramp(nt, loc, stops):
    r = nt.nodes.new("ShaderNodeValToRGB")
    r.location = loc
    els = r.color_ramp.elements
    while len(els) > 1:
        els.remove(els[-1])
    els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1)
    for pos, col in stops[1:]:
        e = els.new(pos)
        e.color = (*col, 1)
    return r


def hero_material(spec):
    """Procedural rock shader per type (used only for baking and the high-poly preview)."""
    m = bpy.data.materials.new("Proc_" + spec["id"])
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = node(nt, "ShaderNodeOutputMaterial", (900, 0))
    bsdf = node(nt, "ShaderNodeBsdfPrincipled", (600, 0))
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    tc = node(nt, "ShaderNodeTexCoord", (-900, 0))
    obj = tc.outputs["Object"]
    rel = spec["relief"]
    base, spots = spec["base"], spec["spots"]
    r0, r1 = spec["rough"]

    # broad colour variation every stone gets
    big = node(nt, "ShaderNodeTexNoise", (-600, 300), Scale=6.0, Detail=4.0, Roughness=0.55)
    nt.links.new(obj, big.inputs["Vector"])
    fine = node(nt, "ShaderNodeTexNoise", (-600, 0), Scale=120.0, Detail=6.0, Roughness=0.7)
    nt.links.new(obj, fine.inputs["Vector"])
    c_base = (base[0], base[1], base[2])
    dark = tuple(c * 0.78 for c in c_base)
    light = tuple(min(1.0, c * 1.12) for c in c_base)
    col = ramp(nt, (-300, 300), [(0.30, dark), (0.70, light)])
    nt.links.new(big.outputs["Fac"], col.inputs[0])
    color_out = col.outputs[0]

    def mix(a, b, fac, loc):
        mx = nt.nodes.new("ShaderNodeMix")
        mx.data_type = "RGBA"
        mx.location = loc
        nt.links.new(fac, mx.inputs[0])
        nt.links.new(a, mx.inputs[6])
        if isinstance(b, tuple):
            mx.inputs[7].default_value = (*b, 1)
        else:
            nt.links.new(b, mx.inputs[7])
        return mx.outputs[2]

    if rel in ("grain", "pits", "vesicles", "layers", "slate", "facets"):
        # speckles: voronoi cells coloured by mineral
        for i, (sc, amount) in enumerate(spots):
            vor = node(nt, "ShaderNodeTexVoronoi", (-600, -300 - 200 * i), Scale=(420.0 if rel == "grain" else 160.0) * (1 + 0.6 * i))
            nt.links.new(obj, vor.inputs["Vector"])
            wn = node(nt, "ShaderNodeTexWhiteNoise", (-400, -300 - 200 * i))
            wn.noise_dimensions = "3D"
            nt.links.new(vor.outputs["Position"], wn.inputs["Vector"])
            thr = ramp(nt, (-200, -300 - 200 * i), [(1.0 - amount - 0.02, (0, 0, 0)), (1.0 - amount, (1, 1, 1))])
            nt.links.new(wn.outputs["Value"], thr.inputs[0])
            color_out = mix(color_out, sc, thr.outputs[0], (100, -100 * i))
    if rel == "layers" or rel == "slate":
        wave = node(nt, "ShaderNodeTexWave", (-600, -900), Scale=14.0 if rel == "layers" else 30.0, Distortion=3.0, Detail=3.0)
        wave.bands_direction = "Z"
        nt.links.new(obj, wave.inputs["Vector"])
        lay = ramp(nt, (-300, -900), [(0.3, (0, 0, 0)), (0.9, (1, 1, 1))])
        nt.links.new(wave.outputs["Fac"], lay.inputs[0])
        color_out = mix(color_out, tuple(c * 0.8 for c in c_base), lay.outputs[0], (300, -300))
    if rel == "bands":
        # gneiss: dark and light mineral bands, folded
        wave = node(nt, "ShaderNodeTexWave", (-600, -500), Scale=9.0, Distortion=6.0, Detail=4.0, **{"Detail Scale": 1.5})
        wave.bands_direction = "DIAGONAL"
        nt.links.new(obj, wave.inputs["Vector"])
        b = ramp(nt, (-300, -500), [(0.42, (0, 0, 0)), (0.5, (1, 1, 1)), (0.62, (1, 1, 1)), (0.7, (0, 0, 0))])
        nt.links.new(wave.outputs["Fac"], b.inputs[0])
        color_out = mix(color_out, spots[0][0], b.outputs[0], (100, -300))
        vor = node(nt, "ShaderNodeTexVoronoi", (-600, -800), Scale=300.0)
        nt.links.new(obj, vor.inputs["Vector"])
        g = ramp(nt, (-300, -800), [(0.0, (1, 1, 1)), (0.12, (0, 0, 0))])
        nt.links.new(vor.outputs["Distance"], g.inputs[0])
        color_out = mix(color_out, (0.9, 0.88, 0.85), g.outputs[0], (300, -400))
    if rel == "cortex":
        # flint: glassy dark core, chalky white rind in patches
        cn = node(nt, "ShaderNodeTexNoise", (-600, -500), Scale=7.0, Detail=5.0, Roughness=0.6)
        nt.links.new(obj, cn.inputs["Vector"])
        cr = ramp(nt, (-300, -500), [(0.50, (0, 0, 0)), (0.56, (1, 1, 1))])
        nt.links.new(cn.outputs["Fac"], cr.inputs[0])
        color_out = mix(color_out, spots[0][0], cr.outputs[0], (100, -300))
        rough_fac = cr.outputs[0]
    if rel == "agate":
        # concentric translucent bands around an off-centre core, wobbly
        dist = node(nt, "ShaderNodeTexNoise", (-800, -500), Scale=4.0, Detail=2.0)
        nt.links.new(obj, dist.inputs["Vector"])
        add = node(nt, "ShaderNodeVectorMath", (-600, -500))
        add.operation = "MULTIPLY_ADD"
        add.inputs[1].default_value = (0.012, 0.012, 0.012)
        nt.links.new(dist.outputs["Color"], add.inputs[0])
        nt.links.new(obj, add.inputs[2])
        sub = node(nt, "ShaderNodeVectorMath", (-450, -500))
        sub.operation = "SUBTRACT"
        sub.inputs[1].default_value = (0.02, -0.01, 0.03)
        nt.links.new(add.outputs[0], sub.inputs[0])
        ln = node(nt, "ShaderNodeVectorMath", (-300, -500))
        ln.operation = "LENGTH"
        nt.links.new(sub.outputs[0], ln.inputs[0])
        mul = node(nt, "ShaderNodeMath", (-150, -500))
        mul.operation = "MULTIPLY"
        mul.inputs[1].default_value = 90.0
        nt.links.new(ln.outputs["Value"], mul.inputs[0])
        sn = node(nt, "ShaderNodeMath", (0, -500))
        sn.operation = "SINE"
        nt.links.new(mul.outputs[0], sn.inputs[0])
        bands = ramp(nt, (150, -500), [(-0.2, (0, 0, 0)), (0.5, (1, 1, 1))])
        nt.links.new(sn.outputs[0], bands.inputs[0])
        color_out = mix(color_out, spots[0][0], bands.outputs[0], (350, -300))
        mul2 = node(nt, "ShaderNodeMath", (-150, -700))
        mul2.operation = "MULTIPLY"
        mul2.inputs[1].default_value = 23.0
        nt.links.new(ln.outputs["Value"], mul2.inputs[0])
        sn2 = node(nt, "ShaderNodeMath", (0, -700))
        sn2.operation = "SINE"
        nt.links.new(mul2.outputs[0], sn2.inputs[0])
        b2 = ramp(nt, (150, -700), [(0.6, (0, 0, 0)), (0.8, (1, 1, 1))])
        nt.links.new(sn2.outputs[0], b2.inputs[0])
        color_out = mix(color_out, spots[1][0], b2.outputs[0], (450, -400))
    if rel == "ammonite":
        # the spiral seams are darker: read from the vertex colour the sculpt wrote
        ca = nt.nodes.new("ShaderNodeVertexColor")
        ca.layer_name = "Pattern"
        ca.location = (-600, -500)
        sep = node(nt, "ShaderNodeSeparateColor", (-400, -500))
        nt.links.new(ca.outputs["Color"], sep.inputs[0])
        color_out = mix(color_out, spots[0][0], sep.outputs[0], (100, -300))
        shine = ramp(nt, (-200, -700), [(0.0, (0, 0, 0)), (1.0, (0.9, 0.9, 0.9))])
        nt.links.new(sep.outputs[1], shine.inputs[0])
        color_out = mix(color_out, (0.86, 0.80, 0.68), shine.outputs[0], (300, -400))

    # grime in the low spots (all stones): fine noise darkens
    grime = ramp(nt, (100, 150), [(0.25, (0.82, 0.82, 0.82)), (0.6, (1, 1, 1))])
    nt.links.new(fine.outputs["Fac"], grime.inputs[0])
    mm = nt.nodes.new("ShaderNodeMix")
    mm.data_type = "RGBA"
    mm.blend_type = "MULTIPLY"
    mm.location = (350, 150)
    mm.inputs[0].default_value = 1.0
    nt.links.new(color_out, mm.inputs[6])
    nt.links.new(grime.outputs[0], mm.inputs[7])
    nt.links.new(mm.outputs[2], bsdf.inputs["Base Color"])

    # roughness
    if rel == "cortex":
        rr = node(nt, "ShaderNodeMapRange", (350, -150), **{"To Min": r0, "To Max": r1})
        nt.links.new(rough_fac, rr.inputs[0])
    else:
        rr = node(nt, "ShaderNodeMapRange", (350, -150), **{"To Min": r0, "To Max": r1})
        nt.links.new(big.outputs["Fac"], rr.inputs[0])
    nt.links.new(rr.outputs[0], bsdf.inputs["Roughness"])

    # micro bump (baked into the normal map together with the sculpt)
    bump = node(nt, "ShaderNodeBump", (350, -350), Strength=0.25 if rel not in ("agate", "quarz") else 0.08, Distance=0.0005)
    nt.links.new(fine.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs[0], bsdf.inputs["Normal"])
    if rel in ("agate", "facets"):
        bsdf.inputs["Subsurface Weight"].default_value = 0.25 if rel == "agate" else 0.15
        bsdf.inputs["Subsurface Radius"].default_value = (0.02, 0.012, 0.008)
        bsdf.inputs["Subsurface Scale"].default_value = 0.02
    return m


def write_pattern_colors(spec, obj):
    """Ammonite: groove/rib pattern stored as vertex colours on the sculpt (R = seam, G = rib highlight)."""
    me = obj.data
    lay = me.color_attributes.new("Pattern", "FLOAT_COLOR", "POINT")
    zmin = 0.0
    for i, v in enumerate(me.vertices):
        p = v.co.copy()
        p.z += zmin
        n = v.normal
        g, rib, inside = ammonite_pattern(spec, p) if n.z > 0.35 else (0.0, 0.0, 0.0)
        lay.data[i].color = (inside * g, inside * rib * 0.35, 0.0, 1.0)


# ------------------------------------------------------------------------------------------------ bake + game mesh
def bake(hi, lo, spec):
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"
    scn.cycles.device = "CPU"
    scn.cycles.samples = 4
    scn.render.bake.use_selected_to_active = True
    scn.render.bake.cage_extrusion = 0.006
    scn.render.bake.max_ray_distance = 0.02
    scn.render.bake.margin = 8
    out = {}
    lo_mat = lo.data.materials[0]
    nt = lo_mat.node_tree
    for kind, pass_type, linear in (("Albedo", "DIFFUSE", False), ("Rough", "ROUGHNESS", True), ("Normal", "NORMAL", True)):
        img = bpy.data.images.new(f"T_Hero_{spec['id']}_{kind}", SIZE, SIZE, alpha=False, float_buffer=False)
        img.colorspace_settings.name = "Non-Color" if linear else "sRGB"
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        for n in nt.nodes:
            n.select = False
        tex.select = True
        nt.nodes.active = tex
        bpy.ops.object.select_all(action="DESELECT")
        hi.select_set(True)
        lo.select_set(True)
        bpy.context.view_layer.objects.active = lo
        if pass_type == "DIFFUSE":
            scn.render.bake.use_pass_direct = False
            scn.render.bake.use_pass_indirect = False
            scn.render.bake.use_pass_color = True
        bpy.ops.object.bake(type=pass_type)
        path = os.path.join(TEX, f"T_Hero_{spec['id']}_{kind}.png")
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()
        print("wrote", path)
        out[kind] = (img, tex)
    return out


def game_material(spec, lo, baked):
    """Final material of the game mesh: just the three baked maps (what Unity will get)."""
    m = lo.data.materials[0]
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    a_img, a_tex = baked["Albedo"]
    r_img, r_tex = baked["Rough"]
    n_img, n_tex = baked["Normal"]
    nt.links.new(a_tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(r_tex.outputs["Color"], bsdf.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(n_tex.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])
    if spec["relief"] in ("agate", "facets"):
        bsdf.inputs["Subsurface Weight"].default_value = 0.2
        bsdf.inputs["Subsurface Radius"].default_value = (0.02, 0.012, 0.008)
        bsdf.inputs["Subsurface Scale"].default_value = 0.02


def build_stone(k, spec):
    hi = sculpt(spec, 7, True)
    hi.name = f"Hi_{spec['id']}"
    if spec["relief"] == "ammonite":
        write_pattern_colors(spec, hi)
    hi.data.materials.append(hero_material(spec))

    lo = sculpt(spec, 5, False)          # 5120 faces, macro shape only ...
    lo.name = f"Hero_{k:02d}"
    lo.data.name = lo.name               # Unity names the mesh asset after this
    dec = lo.modifiers.new("Dec", "DECIMATE")
    dec.ratio = 0.18                      # ... down to ~920 triangles
    bpy.context.view_layer.objects.active = lo
    bpy.ops.object.modifier_apply(modifier="Dec")
    bpy.ops.object.select_all(action="DESELECT")
    lo.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    for poly in lo.data.polygons:
        poly.use_smooth = True
    gm = bpy.data.materials.new(f"Hero_{spec['id']}")
    gm.use_nodes = True
    lo.data.materials.append(gm)
    baked = bake(hi, lo, spec)
    game_material(spec, lo, baked)
    tris = sum(len(p.vertices) - 2 for p in lo.data.polygons)
    print(f"{lo.name} {spec['id']}: {tris} triangles")
    return hi, lo


# ------------------------------------------------------------------------------------------------ renders
def studio(scn):
    scn.render.engine = "CYCLES"
    scn.cycles.device = "CPU"
    scn.cycles.samples = 64
    scn.cycles.use_denoising = True
    scn.view_settings.view_transform = "AgX"
    scn.view_settings.look = "AgX - Medium High Contrast"
    scn.view_settings.exposure = -1.1
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    sky = world.node_tree.nodes.new("ShaderNodeTexSky")
    try:
        sky.sky_type = "HOSEK_WILKIE"
    except TypeError:
        pass
    sky.sun_elevation = math.radians(35)
    world.node_tree.links.new(sky.outputs[0], bg.inputs[0])
    bg.inputs["Strength"].default_value = 0.22
    scn.world = world
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 2.0
    sun.data.angle = math.radians(6)
    sun.data.color = (1.0, 0.95, 0.86)
    sun.rotation_euler = (math.radians(48), math.radians(8), math.radians(-35))
    scn.collection.objects.link(sun)
    fill = bpy.data.objects.new("Fill", bpy.data.lights.new("Fill", "AREA"))
    fill.data.energy = 18
    fill.data.size = 1.0
    fill.data.color = (0.75, 0.85, 1.0)
    fill.location = (-0.6, 0.5, 0.5)
    fill.rotation_euler = (Vector((0, 0, 0.05)) - fill.location).to_track_quat("-Z", "Y").to_euler()
    scn.collection.objects.link(fill)
    # ground: warm sand-grey with fine grit
    bpy.ops.mesh.primitive_plane_add(size=6)
    g = bpy.context.active_object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    gt = gm.node_tree
    gb = gt.nodes["Principled BSDF"]
    gn = gt.nodes.new("ShaderNodeTexNoise")
    gn.inputs["Scale"].default_value = 300
    gr = ramp(gt, (0, 0), [(0.35, (0.16, 0.145, 0.125)), (0.65, (0.27, 0.25, 0.22))])
    gt.links.new(gn.outputs["Fac"], gr.inputs[0])
    gt.links.new(gr.outputs[0], gb.inputs["Base Color"])
    gb.inputs["Roughness"].default_value = 0.95
    gbump = gt.nodes.new("ShaderNodeBump")
    gbump.inputs["Strength"].default_value = 0.4
    gt.links.new(gn.outputs["Fac"], gbump.inputs["Height"])
    gt.links.new(gbump.outputs[0], gb.inputs["Normal"])
    g.data.materials.append(gm)
    return g


def camera(scn, target, dist, elev=32, azim=-38, lens=85):
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = lens
    cam.data.dof.use_dof = False
    scn.collection.objects.link(cam)
    e, a = math.radians(elev), math.radians(azim)
    cam.location = target + Vector((math.cos(e) * math.sin(a), -math.cos(e) * math.cos(a), math.sin(e))) * dist
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.camera = cam
    return cam


def render_single(k, spec, lo):
    scn = bpy.context.scene
    for o in list(scn.objects):
        o.hide_render = o is not lo
    lo.hide_render = False
    lo.location = (0, 0, 0)
    lo.rotation_euler = (0, 0, math.radians(20))
    for o in scn.objects:
        if o.type in ("LIGHT",) or o.name.startswith("Plane"):
            o.hide_render = False
    scn.render.resolution_x = scn.render.resolution_y = 640
    h = lo.dimensions.z
    cam = camera(scn, Vector((0, 0, h * 0.45)), 0.85, elev=34)
    scn.render.filepath = os.path.join(ART, f"{k:02d}_{spec['id']}.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    print("rendered", scn.render.filepath)


def render_overview(los):
    scn = bpy.context.scene
    for o in scn.objects:
        o.hide_render = False
    for o in scn.objects:
        if o.name.startswith("Hi_"):
            o.hide_render = True
    # two rows of five, slightly turned and jittered like they were just tipped out of the bucket
    rnd = random.Random(4)
    for i, lo in enumerate(los):
        row, col = divmod(i, 5)
        lo.location = ((col - 2) * 0.27 + rnd.uniform(-0.02, 0.02), (row - 0.5) * 0.27 + rnd.uniform(-0.02, 0.02), 0)
        lo.rotation_euler = (0, 0, rnd.uniform(0, math.tau))
    scn.render.resolution_x, scn.render.resolution_y = 1600, 900
    cam = camera(scn, Vector((0, 0.0, 0.02)), 2.05, elev=42, azim=-12, lens=60)
    scn.render.filepath = os.path.join(ART, "uebersicht.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    print("rendered", scn.render.filepath)


# ------------------------------------------------------------------------------------------------ main
def export_low(objs):
    """Decimated copies (same UVs, so the baked maps still fit) for stones a few metres away."""
    lows = []
    for o in objs:
        c = o.copy()
        c.data = o.data.copy()
        bpy.context.scene.collection.objects.link(c)
        c.name = o.name.replace("Hero_", "HeroLow_")
        c.data.name = c.name
        d = c.modifiers.new("Dec", "DECIMATE")
        d.ratio = 200 / max(1, sum(len(p.vertices) - 2 for p in o.data.polygons))
        bpy.context.view_layer.objects.active = c
        bpy.ops.object.modifier_apply(modifier="Dec")
        lows.append(c)
        print(f"{c.name}: {sum(len(p.vertices) - 2 for p in c.data.polygons)} triangles")
    bpy.ops.object.select_all(action="DESELECT")
    for c in lows:
        c.select_set(True)
    path = os.path.join(MOD, "PebblesHeroLow.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    print("wrote", path)
    for c in lows:
        bpy.data.objects.remove(c)


def low_only():
    """Rebuild PebblesHeroLow.fbx from the existing PebblesHero.fbx (no baking)."""
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(MOD, "PebblesHero.fbx"))
    objs = sorted([o for o in bpy.context.scene.objects if o.type == "MESH"], key=lambda o: o.name)
    for i, o in enumerate(objs):
        o.name = f"Hero_{i:02d}"
    # back to Blender axes so the export conversion is the same as for the full meshes
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    export_low(objs)


def main():
    if "--low-only" in ARGS:
        low_only()
        return
    reset()
    los, his = [], []
    for k, spec in enumerate(STONES):
        if ONLY and spec["id"] != ONLY:
            continue
        hi, lo = build_stone(k, spec)
        his.append(hi)
        los.append(lo)
    # export only the game meshes
    bpy.ops.object.select_all(action="DESELECT")
    for lo in los:
        lo.select_set(True)
    if not ONLY:
        path = os.path.join(MOD, "PebblesHero.fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
        print("wrote", path)
        export_low(los)
    if RENDER:
        for h in his:
            h.hide_render = True
        studio(bpy.context.scene)
        for lo, spec in zip(los, [s for s in STONES if not ONLY or s["id"] == ONLY]):
            render_single(STONES.index(spec), spec, lo)
        if not ONLY:
            render_overview(los)


main()

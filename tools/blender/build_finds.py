"""Builds the finds you dig up (treasures) as real models instead of Unity primitives.

blender -b --factory-startup -P tools/blender/build_finds.py -- <repo_root>
(or exec'd in a live Blender session: set sys.argv = ["blender", "--", <repo_root>] first)

Output: Assets/_Game/Models/Finds.fbx with one mesh per find, pivot in the middle, final size in metres:
  Find_Diamond (kind -1), Find_Nugget (0), Find_Ammonite (1), Find_Crystal (2), Find_Ring (3), Find_Coin (4),
  Find_Tooth (5), Find_Agate (6), Find_Meteorite (7)
One material per mesh; Unity puts the matching M_T_* material on it (TreasureView).
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0] if ARGS else ".")
OUT = os.path.join(ROOT, "Assets", "_Game", "Models", "Finds.fbx")


def clear():
    """Empties the scene without reloading factory settings (keeps a live MCP connection alive)."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials):
        for b in list(coll):
            if b.users == 0:
                coll.remove(b)


def obj_from_bm(name, bm, smooth=True, material="Find"):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    m = bpy.data.materials.get(material) or bpy.data.materials.new(material)
    me.materials.append(m)
    return o


def centre(o):
    """Pivot in the middle of the bounding box."""
    vs = [v.co for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    o.data.transform(Matrix.Translation(-(mn + mx) / 2))


def modifier_apply(o, kind, **kw):
    m = o.modifiers.new(kind, kind)
    for k, v in kw.items():
        setattr(m, k, v)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.modifier_apply(modifier=m.name)
    o.select_set(False)


# ----------------------------------------------------------------------------------------------- diamond
def diamond():
    """Round brilliant: table, 8 star + 8 bezel crown facets, 16 upper girdle, girdle band, 8 pavilion mains + culet."""
    r, crown, girdle, pav, table = 0.26, 0.085, 0.012, 0.23, 0.55
    bm = bmesh.new()
    n = 16
    tz = girdle / 2 + crown
    tab = [bm.verts.new((r * table * math.cos(math.tau * (i + 0.5) / 8), r * table * math.sin(math.tau * (i + 0.5) / 8), tz)) for i in range(8)]
    # bezel corners: halfway up the crown, under the table corners' angles
    mid = [bm.verts.new((r * 0.8 * math.cos(math.tau * i / 8), r * 0.8 * math.sin(math.tau * i / 8), girdle / 2 + crown * 0.42)) for i in range(8)]
    gt = [bm.verts.new((r * math.cos(math.tau * i / n), r * math.sin(math.tau * i / n), girdle / 2)) for i in range(n)]
    gb = [bm.verts.new((r * math.cos(math.tau * i / n), r * math.sin(math.tau * i / n), -girdle / 2)) for i in range(n)]
    culet = bm.verts.new((0, 0, -girdle / 2 - pav))
    bm.faces.new(tab)                                                    # table
    for i in range(8):
        bm.faces.new((tab[i - 1], mid[i], tab[i]))                         # star facets
        bm.faces.new((tab[i], mid[i], gt[2 * i + 1], mid[(i + 1) % 8]))    # bezel kites
        bm.faces.new((mid[i], gt[2 * i], gt[2 * i + 1]))                   # upper girdle facets
        bm.faces.new((gt[2 * i + 1], gt[(2 * i + 2) % n], mid[(i + 1) % 8]))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((gt[i], gb[i], gb[j], gt[j]))                        # girdle band
    for i in range(0, n, 2):                                              # pavilion: 8 mains to the culet + lower girdle halves
        a, b, c = gb[i], gb[(i + 1) % n], gb[(i + 2) % n]
        bm.faces.new((b, a, culet))
        bm.faces.new((c, b, culet))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj_from_bm("Find_Diamond", bm, smooth=False, material="T_Diamond")
    centre(o)
    return o


# ----------------------------------------------------------------------------------------------- nugget
def lumpy(name, radius, scale, amp, freq, seed, material, subdiv=4, dents=0):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    off = Vector((seed * 3.1, seed * 1.7, seed * 2.3))
    rng = random.Random(seed)
    craters = [Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized() for _ in range(dents)]
    for v in bm.verts:
        d = v.co.normalized()
        h = noise.fractal(d * freq + off, 0.6, 2.0, 4) * amp
        for c in craters:                                                 # thumbprint dents (meteorite regmaglypts)
            t = d.dot(c)
            if t > 0.9:
                h -= (t - 0.9) / 0.1 * amp * 0.9
        v.co = d * radius * (1 + h)
        v.co.x *= scale[0]
        v.co.y *= scale[1]
        v.co.z *= scale[2]
    o = obj_from_bm(name, bm, material=material)
    centre(o)
    return o


# ----------------------------------------------------------------------------------------------- ammonite
def ammonite():
    """Logarithmic spiral shell: a tube that grows along the spiral, with ribs."""
    bm = bmesh.new()
    turns, steps, ring = 3.6, 220, 14
    rings = []
    for s in range(steps + 1):
        t = s / steps
        ang = t * turns * math.tau
        grow = math.exp(0.16 * ang) * 0.01      # ~2.7x per turn: whorls nest like a real ammonite
        tube = grow * 0.42
        rib = 1 + 0.07 * max(0.0, math.sin(ang * 6)) ** 4             # ribs across the shell
        cx, cy = math.cos(ang) * grow, math.sin(ang) * grow
        radial = Vector((math.cos(ang), math.sin(ang), 0))
        verts = []
        for k in range(ring):
            a = k / ring * math.tau
            p = Vector((cx, cy, 0)) + radial * math.cos(a) * tube * rib + Vector((0, 0, 1)) * math.sin(a) * tube * 0.8 * rib
            verts.append(bm.verts.new(p))
        rings.append(verts)
    for s in range(steps):
        for k in range(ring):
            a, b = rings[s][k], rings[s][(k + 1) % ring]
            c, d = rings[s + 1][(k + 1) % ring], rings[s + 1][k]
            bm.faces.new((a, b, c, d))
    bm.faces.new(list(reversed(rings[-1])))                               # aperture cap
    bm.faces.new(rings[0])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj_from_bm("Find_Ammonite", bm, material="T_Bronze")
    centre(o)
    s = 0.3 / max(o.dimensions.x, o.dimensions.y)
    o.data.transform(Matrix.Scale(s, 4))
    return o


# ----------------------------------------------------------------------------------------------- crystal cluster
def prism_point(bm, base, axis, r, length, tip):
    axis = axis.normalized()
    side = axis.orthogonal().normalized()
    up = axis.cross(side)
    lo, hi = [], []
    for k in range(6):
        a = k / 6 * math.tau
        off = (side * math.cos(a) + up * math.sin(a)) * r
        lo.append(bm.verts.new(base + off))
        hi.append(bm.verts.new(base + axis * length + off))
    apex = bm.verts.new(base + axis * (length + tip))
    for k in range(6):
        j = (k + 1) % 6
        bm.faces.new((lo[k], lo[j], hi[j], hi[k]))
        bm.faces.new((hi[k], hi[j], apex))
    bm.faces.new(list(reversed(lo)))


def crystal():
    bm = bmesh.new()
    spec = [((0, 0), (0, 0, 1), 0.045, 0.22, 0.07), ((0.05, 0.02), (0.5, 0.2, 1), 0.03, 0.14, 0.05),
            ((-0.045, 0.03), (-0.6, 0.3, 1), 0.032, 0.16, 0.05), ((0.0, -0.05), (0.1, -0.7, 1), 0.026, 0.11, 0.04),
            ((-0.03, -0.035), (-0.5, -0.5, 1), 0.02, 0.08, 0.035), ((0.04, -0.03), (0.6, -0.4, 1), 0.018, 0.07, 0.03)]
    for (x, y), ax, r, ln, tip in spec:
        prism_point(bm, Vector((x, y, -0.01)), Vector(ax), r, ln, tip)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj_from_bm("Find_Crystal", bm, smooth=False, material="T_Crystal")
    centre(o)
    return o


# ----------------------------------------------------------------------------------------------- ring
def ring():
    bm = bmesh.new()
    R, r = 0.05, 0.011
    seg, ring_n = 48, 12
    rows = []
    for s in range(seg):
        a = s / seg * math.tau
        c = Vector((math.cos(a) * R, math.sin(a) * R, 0))
        out = Vector((math.cos(a), math.sin(a), 0))
        widen = 1 + 0.9 * max(0.0, math.cos(a - math.pi / 2)) ** 8   # wider shoulders under the setting
        rows.append([bm.verts.new(c + out * math.cos(b) * r * widen + Vector((0, 0, math.sin(b) * r * 1.3 * widen)))
                     for b in (k / ring_n * math.tau for k in range(ring_n))])
    for s in range(seg):
        for k in range(ring_n):
            bm.faces.new((rows[s][k], rows[s][(k + 1) % ring_n], rows[(s + 1) % seg][(k + 1) % ring_n], rows[(s + 1) % seg][k]))
    # setting with a round cut stone on top (same gold material, the shape still reads as a jewel)
    bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=0.016, radius2=0.02, depth=0.012,
                          matrix=Matrix.Translation((0, R + r * 1.6, 0)) @ Matrix.Rotation(-math.pi / 2, 4, "X"))
    bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.019, radius2=0.008, depth=0.014,
                          matrix=Matrix.Translation((0, R + r * 1.6 + 0.013, 0)) @ Matrix.Rotation(-math.pi / 2, 4, "X"))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj_from_bm("Find_Ring", bm, material="T_Gold")
    centre(o)
    return o


# ----------------------------------------------------------------------------------------------- coin
def coin():
    """Old coin: raised rim, a head-like bump and dots around the edge (spun profile + bumps)."""
    bm = bmesh.new()
    R, T, seg = 0.07, 0.011, 48
    prof = [(0, T * 0.5), (R * 0.35, T * 0.62), (R * 0.55, T * 0.52), (R * 0.82, T * 0.4), (R * 0.86, T * 0.62),
            (R, T * 0.55), (R, -T * 0.55), (R * 0.86, -T * 0.62), (R * 0.82, -T * 0.4), (0, -T * 0.45)]
    rows = []
    for s in range(seg):
        a = s / seg * math.tau
        wob = 1 + 0.03 * math.sin(a * 3 + 1)                            # hand-struck, not perfectly round
        rows.append([bm.verts.new((math.cos(a) * x * wob, math.sin(a) * x * wob, z)) for x, z in prof])
    for s in range(seg):
        n = (s + 1) % seg
        for k in range(len(prof) - 1):
            bm.faces.new((rows[s][k], rows[s][k + 1], rows[n][k + 1], rows[n][k]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    for k in range(18):                                                   # bead ring
        a = k / 18 * math.tau
        bmesh.ops.create_uvsphere(bm, u_segments=6, v_segments=4, radius=0.0042,
                                  matrix=Matrix.Translation((math.cos(a) * R * 0.74, math.sin(a) * R * 0.74, T * 0.42)))
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.022,                 # profile bust
                              matrix=Matrix.Translation((0.004, 0.006, T * 0.32)) @ Matrix.Diagonal((0.8, 1.0, 0.25, 1)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj_from_bm("Find_Coin", bm, material="T_Bronze")
    centre(o)
    return o


# ----------------------------------------------------------------------------------------------- tooth
def tooth():
    """Fossil shark tooth: flat triangular blade with serrated edges on a darker-looking root lobe."""
    bm = bmesh.new()
    H, W, D = 0.13, 0.09, 0.022
    n = 14
    left, right = [], []
    for i in range(n + 1):
        t = i / n
        z = t * H
        w = W / 2 * (1 - t) ** 0.9 * (1 + 0.08 * math.sin(t * math.pi))
        ser = 0.004 * (i % 2)                                             # serration
        bend = 0.018 * t * t                                              # slight hook
        left.append((-w - ser + bend, z))
        right.append((w + ser + bend, z))
    outline = left + list(reversed(right))[1:-1]
    # root: two lobes below the blade
    root = [(W / 2 + 0.008, -0.004), (W * 0.32, -0.026), (0.0, -0.014), (-W * 0.32, -0.026), (-W / 2 - 0.008, -0.004)]
    outline = [right[0]] + root + left + list(reversed(right))[:-1]
    front, back = [], []
    for x, z in outline:
        bulge = D * 0.5 * max(0.2, 1 - abs(x) / (W * 0.6))
        front.append(bm.verts.new((x, -bulge * (1 - z / H * 0.6), z)))
        back.append(bm.verts.new((x, bulge * 0.7 * (1 - z / H * 0.6), z)))
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    m = len(outline)
    for i in range(m):
        j = (i + 1) % m
        bm.faces.new((front[j], front[i], back[i], back[j]))
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj_from_bm("Find_Tooth", bm, smooth=True, material="T_Bone")
    modifier_apply(o, "SUBSURF", levels=1)
    centre(o)
    return o


# ----------------------------------------------------------------------------------------------- agate geode
def agate():
    """Half geode: rough rounded shell, flat cut face with a hollow full of small crystal points."""
    o = lumpy("Find_Agate", 0.1, (1.0, 0.85, 0.8), 0.08, 2.4, 6, "T_Agate", subdiv=4)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    # cut the top off flat
    zc = max(v.co.z for v in bm.verts) * 0.2
    for v in bm.verts:
        if v.co.z > zc:
            v.co.z = zc
    # hollow: push the middle of the cut face down
    for v in bm.verts:
        if abs(v.co.z - zc) < 1e-6:
            d = math.hypot(v.co.x / 1.0, v.co.y / 0.85)
            if d < 0.068:
                v.co.z -= 0.035 * (1 - (d / 0.068) ** 2)
    rng = random.Random(3)
    for _ in range(26):                                                   # crystal points in the hollow
        a = rng.uniform(0, math.tau)
        d = rng.uniform(0.0, 0.055)
        p = Vector((math.cos(a) * d, math.sin(a) * d * 0.85, zc - 0.03 * (1 - (d / 0.068) ** 2)))
        bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=0.006, radius2=0.0, depth=0.016,
                              matrix=Matrix.Translation(p + Vector((0, 0, 0.007))) @ Matrix.Rotation(rng.uniform(-0.4, 0.4), 4, "X"))
    bm.to_mesh(o.data)
    bm.free()
    centre(o)
    return o


def build():
    clear()
    finds = [
        diamond(),
        lumpy("Find_Nugget", 0.1, (1.15, 0.8, 0.6), 0.28, 2.2, 1, "T_Gold", subdiv=4),
        ammonite(),
        crystal(),
        ring(),
        coin(),
        tooth(),
        agate(),
        lumpy("Find_Meteorite", 0.14, (1.1, 0.95, 0.85), 0.12, 1.6, 9, "T_Meteorite", subdiv=5, dents=14),
    ]
    for i, o in enumerate(finds):                                         # lay them out in a row for previews
        o.location = (i * 0.4, 0, 0)
    bpy.ops.object.select_all(action="DESELECT")
    for o in finds:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("wrote", OUT, [(o.name, tuple(round(d, 3) for d in o.dimensions)) for o in finds])


build()

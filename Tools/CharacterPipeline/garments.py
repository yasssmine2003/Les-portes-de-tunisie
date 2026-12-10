"""
Vêtements construits sur la morphologie réelle du personnage (MPFB2).

Principe : le corps est découpé en régions (tronc, bras, jambes, tête, pieds) d'après les poids du squelette ; pour chaque
vêtement on mesure des coupes du corps par lancer de rayons (de l'extérieur vers l'intérieur pour le tronc, ce qui donne
l'enveloppe que le tissu « ponte » ; de l'intérieur vers l'extérieur pour les membres), on y ajoute l'aisance du
vêtement, ses plis (fronces, drapés, plis d'aisance), ses coutures (côtés, épaules), ses ourlets, puis on lui donne une
épaisseur. Les UV suivent la construction (périmètre × longueur, à l'échelle réelle), les textures de tissu se répètent
à la taille réelle du fil. Enfin chaque vêtement reçoit les poids du corps le plus proche (lissés pour les tissus amples)
et suit le squelette.

Conventions : Blender Z haut, le personnage regarde -Y, sa gauche est +X.
"""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import fabrics

TAU = math.tau
P = "mixamorig:"


# ============================================================================ outils
def _bone(rig, n, end="head"):
    b = rig.data.bones[P + n]
    return rig.matrix_world @ (b.head_local if end == "head" else b.tail_local)


def _smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))) if b != a else (1.0 if x >= b else 0.0)
    return t * t * (3 - 2 * t)


def _circ_smooth(vals, k=2, passes=2):
    v = list(vals)
    n = len(v)
    for _ in range(passes):
        v = [sum(v[(i + j) % n] for j in range(-k, k + 1)) / (2 * k + 1) for i in range(n)]
    return v


def _fill(vals):
    n = len(vals)
    known = [i for i, x in enumerate(vals) if x is not None]
    if not known:
        return None
    out = list(vals)
    for i in range(n):
        if out[i] is None:
            # interpolation circulaire entre les deux mesures connues les plus proches
            a = max((k for k in known if k < i), default=known[-1] - n)
            b = min((k for k in known if k > i), default=known[0] + n)
            va, vb = vals[a % n], vals[b % n]
            out[i] = va + (vb - va) * (i - a) / (b - a)
    return out


def _convexify(rs):
    """Enveloppe convexe d'un anneau (rayons à angles réguliers) : le tissu ponte les creux (entre les cuisses)."""
    n = len(rs)
    pts = [(r * math.cos(TAU * i / n), r * math.sin(TAU * i / n)) for i, r in enumerate(rs)]
    srt = sorted(pts)
    def cross(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p_ in srt:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], p_) <= 0: lo.pop()
        lo.append(p_)
    for p_ in reversed(srt):
        while len(up) >= 2 and cross(up[-2], up[-1], p_) <= 0: up.pop()
        up.append(p_)
    hull = lo[:-1] + up[:-1]
    out = []
    for i in range(n):
        a = TAU * i / n; dx, dy = math.cos(a), math.sin(a)
        best = rs[i]
        for j in range(len(hull)):
            (x1, y1), (x2, y2) = hull[j], hull[(j + 1) % len(hull)]
            ex_, ey_ = x2 - x1, y2 - y1
            den = dx * ey_ - dy * ex_
            if abs(den) < 1e-12: continue
            t = (x1 * ey_ - y1 * ex_) / den
            u = (x1 * dy - y1 * dx) / den
            if t > 0 and -1e-6 <= u <= 1 + 1e-6:
                best = max(best, t)
        out.append(best)
    return out


class Body:
    """Le corps évalué (cibles appliquées, aides masquées), découpé en régions avec un BVH par région."""

    REGIONS = ("torso", "armL", "armR", "legL", "legR", "head", "footL", "footR")

    def __init__(self, basemesh, rig):
        dg = bpy.context.evaluated_depsgraph_get()
        ev = basemesh.evaluated_get(dg)
        me = ev.to_mesh()
        mw = basemesh.matrix_world
        self.verts = [mw @ v.co for v in me.vertices]
        names = {g.index: g.name for g in basemesh.vertex_groups}
        region = []
        for v in me.vertices:
            best, bw = None, 0.0
            for g in v.groups:
                n = names.get(g.group, "")
                if n.startswith(P) and g.weight > bw:
                    best, bw = n[len(P):], g.weight
            region.append(self._region(best or ""))
        self.region = region
        polys = {r: [] for r in self.REGIONS}
        for p in me.polygons:
            rs = [region[i] for i in p.vertices]
            r = max(set(rs), key=rs.count)
            polys[r].append(list(p.vertices))
        self.bvh = {r: BVHTree.FromPolygons(self.verts, polys[r]) for r in self.REGIONS if polys[r]}
        self.polys = polys
        ev.to_mesh_clear()
        self.rig = rig

    @staticmethod
    def _region(b):
        if b.startswith("Left") and any(k in b for k in ("Arm", "ForeArm", "Hand")):
            return "armL"
        if b.startswith("Right") and any(k in b for k in ("Arm", "ForeArm", "Hand")):
            return "armR"
        if b in ("LeftFoot", "LeftToeBase"):
            return "footL"
        if b in ("RightFoot", "RightToeBase"):
            return "footR"
        if b.startswith("Left") and ("UpLeg" in b or b == "LeftLeg"):
            return "legL"
        if b.startswith("Right") and ("UpLeg" in b or b == "RightLeg"):
            return "legR"
        if b in ("Head", "Jaw") or "Eye" in b or "Orbicularis" in b or "Tongue" in b:
            return "head"
        return "torso"

    def merged(self, regions):
        key = tuple(sorted(regions))
        cache = self.__dict__.setdefault("_merged", {})
        if key not in cache:
            polys = [p for r in regions for p in self.polys.get(r, [])]
            cache[key] = BVHTree.FromPolygons(self.verts, polys)
        return cache[key]

    def ring(self, bvh, c, ex, ey, n, maxd, outside_in):
        r = self._ring(bvh, c, ex, ey, n, maxd, outside_in)
        if r is None:
            print("RING EMPTY at", tuple(round(x, 3) for x in c))
        return r

    def _ring(self, bvh, c, ex, ey, n, maxd, outside_in):
        """Distances au corps dans n directions autour du point c, dans le plan (ex, ey)."""
        out = []
        for i in range(n):
            a = TAU * i / n
            d = (ex * math.cos(a) + ey * math.sin(a)).normalized()
            if outside_in:
                hit = bvh.ray_cast(c + d * maxd, -d, maxd)
                out.append(maxd - hit[3] if hit[0] is not None else None)
            else:
                hit = bvh.ray_cast(c, d, maxd)
                out.append(hit[3] if hit[0] is not None else None)
        return _fill(out)


# ============================================================================ maillage tubulaire
class Tube:
    """Anneaux de points → maillage quad avec UV à l'échelle réelle (1 unité UV = `tile` mètres)."""

    def __init__(self, name, tile):
        self.name, self.tile, self.rings, self.keep = name, tile, [], None

    def add(self, pts):
        self.rings.append(pts)

    def build(self, cap_end=False, closed=True, face_filter=None):
        verts, faces, uvs = [], [], []
        n = len(self.rings[0])
        cols = n if closed else n - 1
        for r in self.rings:
            verts.extend(r)
        # longueur cumulée (v) et périmètre (u) mesurés sur le modèle
        vlen = [0.0]
        for k in range(1, len(self.rings)):
            d = sum((self.rings[k][i] - self.rings[k - 1][i]).length for i in range(n)) / n
            vlen.append(vlen[-1] + d)
        for k in range(len(self.rings) - 1):
            r = self.rings[k]
            per = [0.0]
            for i in range(1, n + 1):
                per.append(per[-1] + (r[i % n] - r[i - 1]).length)
            for i in range(cols):
                if face_filter and not face_filter(k, i):
                    continue
                a, b = k * n + i, k * n + (i + 1) % n
                c, d = (k + 1) * n + (i + 1) % n, (k + 1) * n + i
                faces.append((a, b, c, d))
                u0, u1 = per[i] / self.tile, per[i + 1] / self.tile
                v0, v1 = vlen[k] / self.tile, vlen[k + 1] / self.tile
                uvs.append([(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
        if cap_end:
            last = len(self.rings) - 1
            ctr = sum(self.rings[last], Vector()) / n
            verts.append(ctr); ci = len(verts) - 1
            for i in range(n):
                faces.append((last * n + i, last * n + (i + 1) % n, ci))
                uvs.append([(0, 0), (0.1, 0), (0.05, 0.1)])
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(v) for v in verts], [], faces)
        uvl = me.uv_layers.new(name="UV")
        li = 0
        for p, uv in zip(me.polygons, uvs):
            for j, _ in enumerate(p.loop_indices):
                uvl.data[li].uv = uv[j]; li += 1
        me.validate()
        # sommets orphelins (faces filtrées)
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
        for p in me.polygons:
            p.use_smooth = True
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def _orient_outward(ob, center_fn):
    """Normales vers l'extérieur (loin de l'axe du vêtement)."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    flip = 0
    for f in bm.faces:
        c = f.calc_center_median()
        if f.normal.dot(c - center_fn(c)) < 0:
            flip += 1
    if flip > len(bm.faces) / 2:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(ob.data); bm.free()


def _solidify(ob, t, offset=-1.0):
    m = ob.modifiers.new("Epaisseur", "SOLIDIFY")
    m.thickness = t; m.offset = offset; m.use_even_offset = False; m.use_rim = True; m.use_quality_normals = True
    _apply(ob, m.name)
    _sanity(ob)


def _sanity(ob, limit=2.2):
    """Garde-fou : aucun sommet aberrant (hors de la silhouette du personnage)."""
    bad = [v.index for v in ob.data.vertices if abs(v.co.x) > 0.9 or abs(v.co.y) > 0.9 or not (-0.05 < v.co.z < limit)]
    if bad:
        print("SANITY", ob.name, len(bad), "sommets aberrants supprimés")
        bm = bmesh.new(); bm.from_mesh(ob.data); bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in bad], context="VERTS"); bm.to_mesh(ob.data); bm.free()


def _apply(ob, name):
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier=name)


def _subsurf(ob, levels=1):
    m = ob.modifiers.new("Lisse", "SUBSURF"); m.levels = levels; m.render_levels = levels
    _apply(ob, m.name)


# ============================================================================ matériaux
_MATS = {}


def material(name, kind, color, tile_dir, prefix, palette=None, seed=0, alpha_clip=False):
    key = (name, kind)
    if key in _MATS:
        return _MATS[key]
    alb, nrm, ms = fabrics.make(kind, color, palette, seed)
    paths = {}
    for tag, arr in (("albedo", alb), ("normal", nrm), ("ms", ms)):
        p = os.path.join(tile_dir, f"{prefix}_{name}_{tag}.png")
        fabrics.save_rgb(p, arr)
        paths[tag] = p
    mat = bpy.data.materials.new(f"{prefix}_{name}")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    ta = nt.nodes.new("ShaderNodeTexImage"); ta.label = "albedo"; ta.image = bpy.data.images.load(paths["albedo"])
    nt.links.new(ta.outputs["Color"], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.label = "normal"; tn.image = bpy.data.images.load(paths["normal"])
    tn.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    tm = nt.nodes.new("ShaderNodeTexImage"); tm.label = "ms"; tm.image = bpy.data.images.load(paths["ms"])
    tm.image.colorspace_settings.name = "Non-Color"
    sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(tm.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    nt.links.new(tm.outputs["Alpha"], inv.inputs[1]); nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    mat["garment_kind"] = kind
    _MATS[key] = mat
    return mat


def _assign(ob, mat):
    ob.data.materials.clear(); ob.data.materials.append(mat)


# ============================================================================ mesures du personnage
class Frame:
    def __init__(self, body, rig):
        self.b = body
        self.hips = _bone(rig, "Hips")
        self.spine1 = _bone(rig, "Spine1")
        self.spine2 = _bone(rig, "Spine2")
        self.neck = _bone(rig, "Neck")
        self.head = _bone(rig, "Head")
        self.sh = {s: _bone(rig, f"{s}Arm") for s in ("Left", "Right")}
        self.elbow = {s: _bone(rig, f"{s}ForeArm") for s in ("Left", "Right")}
        self.wrist = {s: _bone(rig, f"{s}Hand") for s in ("Left", "Right")}
        self.hipj = {s: _bone(rig, f"{s}UpLeg") for s in ("Left", "Right")}
        self.knee = {s: _bone(rig, f"{s}Leg") for s in ("Left", "Right")}
        self.ankle = {s: _bone(rig, f"{s}Foot") for s in ("Left", "Right")}
        self.toe = {s: _bone(rig, f"{s}ToeBase") for s in ("Left", "Right")}
        self.toe_end = {s: _bone(rig, f"{s}ToeBase", "tail") for s in ("Left", "Right")}
        self.side = {"Left": 1.0 if self.sh["Left"].x > 0 else -1.0}
        self.side["Right"] = -self.side["Left"]
        # sommet du crâne
        top = body.bvh["head"].ray_cast(Vector((self.head.x, self.head.y, 3.0)), Vector((0, 0, -1)), 5)
        self.crown = top[0]
        # taille (creux de la taille) : entre hanches et Spine1
        self.z_waist = self.hips.z + 0.55 * (self.spine1.z - self.hips.z)
        self.z_neck = self.neck.z + 0.01
        self.z_shoulder = (self.sh["Left"].z + self.sh["Right"].z) / 2

    def torso_center(self, z):
        """Axe du tronc à la hauteur z (interpolé le long de la colonne)."""
        pts = [self.hips, self.spine1, self.spine2, self.neck]
        if z <= pts[0].z:
            c = pts[0]
        elif z >= pts[-1].z:
            c = pts[-1]
        else:
            for a, b in zip(pts, pts[1:]):
                if a.z <= z <= b.z:
                    c = a.lerp(b, (z - a.z) / max(b.z - a.z, 1e-6)); break
        return Vector((0.0, c.y, z))


FRONT, LEFTX = Vector((0, -1, 0)), Vector((1, 0, 0))


def _angle_of(i, n):
    """Angle (0 = devant, +90° = gauche du personnage) de la direction i d'un anneau du tronc."""
    return TAU * i / n


# ============================================================================ les vêtements
def build(spec, basemesh, rig, out_dir, prefix):
    tex = os.path.join(out_dir, prefix + "_textures")
    os.makedirs(tex, exist_ok=True)
    body = Body(basemesh, rig)
    fr = Frame(body, rig)
    made = []
    pal = spec.get("colors", {})
    # tenue : « sidibou » (tenue d'origine, inchangée), « medina » (jebba arbi), « sahara » (gandoura du Nefzaoua)
    outfit = spec.get("outfit", "sidibou")
    robe_ease = {"sash": 0.0, "chest": 0.0, "hips": 0.0}   # aisance de la robe (pour poser ceinture et besace dessus)

    def M(name, kind, color, palette=None, seed=0):
        return material(name, kind, color, tex, prefix, palette, seed)

    shirt_off = []  # aisance de la chemise par hauteur (pour poser gilet et ceinture par-dessus)

    # ------------------------------------------------------------ chemise (qmajja) de lin
    N_T = 64
    torso_legs = body.merged(["torso", "legL", "legR"])
    torso_only = body.merged(["torso"])
    z_hem = fr.knee["Left"].z + 0.5 * (fr.hipj["Left"].z - fr.knee["Left"].z)
    z_sash = fr.z_waist
    # Médina : chemise plus courte (haut des cuisses), le seroual se voit davantage sous la farmla
    z_hem_sh = fr.hips.z - 0.10 if outfit == "medina" else z_hem
    if outfit != "sahara":
        shirt = Tube("Chemise", 0.06)
        levels = 40
        zs = [z_hem_sh + (fr.z_neck - z_hem_sh) * (k / (levels - 1)) ** 0.95 for k in range(levels)]
        shirt_rings = {}
        prev_shirt = None
        for k, z in enumerate(zs):
            c = fr.torso_center(z)
            bvh = torso_legs if z < fr.hips.z + 0.02 else torso_only
            rs = body.ring(bvh, c, FRONT, LEFTX, N_T, 0.6, True)
            if z < z_sash:
                rs = _convexify(rs)
            rs = _circ_smooth(rs, 2, 2)
            # au-dessus de l'aisselle, la pente de l'épaule ne fait que se resserrer vers le cou (pas de pointes)
            if prev_shirt is not None and z > fr.z_shoulder - 0.12:
                rs = [min(r, pr * 1.01) for r, pr in zip(rs, prev_shirt)]
            prev_shirt = rs
            pts = []
            for i, r in enumerate(rs):
                a = _angle_of(i, N_T)
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                # aisance : ajustée en haut, blousante au-dessus de la ceinture, ample et évasée vers l'ourlet
                ease = 0.010
                ease += 0.016 * _smoothstep(z_sash + 0.02, z_sash + 0.16, z) * (1 - _smoothstep(fr.spine2.z, fr.z_shoulder, z))
                ease += 0.05 * (1 - _smoothstep(z_hem_sh, z_sash - 0.04, z)) ** 1.2
                ease = max(0.006, ease - 0.012 * (1 - abs(z - z_sash) / 0.05) * (abs(z - z_sash) < 0.05))  # serrée sous la ceinture
                # fronces sous et au-dessus de la ceinture, plis de drapé vers l'ourlet
                gather = 0.006 * math.sin(a * 13 + 0.6) * math.exp(-((z - z_sash) / 0.09) ** 2)
                drape = 0.010 * math.sin(a * 7 + 1.3 * math.sin(a * 2)) * (1 - _smoothstep(z_hem_sh, z_sash - 0.05, z))
                # couture de côté : léger creux sur la ligne de couture (±90°)
                da = min(abs(math.remainder(a - TAU / 4, TAU)), abs(math.remainder(a + TAU / 4, TAU)))
                seam = -0.0016 * max(0.0, 1 - da / math.radians(2.5))
                pts.append(c + d * (r + ease + gather + drape + seam))
            shirt_rings[z] = (c, rs)
            shirt_off.append((z, 0.010))
            shirt.add(pts)
        # col (petite bande) : deux anneaux resserrés autour du cou
        cn = fr.torso_center(fr.z_neck)
        rn = body.ring(torso_only, Vector((0, fr.neck.y, fr.z_neck + 0.03)), FRONT, LEFTX, N_T, 0.4, True)
        for dz, extra in ((0.006, 0.011), (0.022, 0.010)):
            shirt.add([Vector((0, fr.neck.y, fr.z_neck + dz)) + (FRONT * math.cos(_angle_of(i, N_T)) + LEFTX * math.sin(_angle_of(i, N_T))) * (rn[i] + extra) for i in range(N_T)])
        sh = shirt.build()
        _orient_outward(sh, lambda p: fr.torso_center(p.z))
        _ourlet(sh, 0.008)
        _solidify(sh, 0.0025)
        _assign(sh, M("lin", "lin", pal.get("chemise", [0.86, 0.83, 0.76])))
        made.append(sh)

    # ------------------------------------------------------------ manches retroussées (au coude)
    if outfit == "sidibou":
        for s in ("Left", "Right"):
            reg = "armL" if s == "Left" else "armR"
            a0, a1 = fr.sh[s], fr.elbow[s]
            axis = (a1 - a0).normalized()
            ex = (FRONT - axis * FRONT.dot(axis)).normalized(); ey = axis.cross(ex)
            tube = Tube(f"Manche_{s}", 0.06)
            n = 32
            prev_sl = [0.06] * n
            L = (a1 - a0).length
            start = a0 - axis * 0.06
            for k in range(18):
                t = k / 17
                c = start.lerp(a1 + axis * 0.035, t)
                rs = body.ring(body.merged([reg, "torso"]) if t < 0.3 else body.bvh[reg], c, ex, ey, n, 0.25, False) or prev_sl
                rs = _circ_smooth([min(r, 0.085) for r in rs], 2, 2)
                prev_sl = rs
                pts = []
                for i, r in enumerate(rs):
                    ang = TAU * i / n
                    d = ex * math.cos(ang) + ey * math.sin(ang)
                    ease = 0.016 + 0.012 * (1 - t) ** 2   # emmanchure ample qui se fond dans le corps de chemise
                    roll = 0.0
                    if t > 0.78:  # manche roulée : bourrelet de tissu avec deux tours
                        u = (t - 0.78) / 0.22
                        roll = 0.006 + 0.007 * abs(math.sin(u * math.pi * 2))
                    fold = 0.004 * math.sin(ang * 5 + t * 9) * (0.3 + t)
                    pts.append(c + d * (r + ease + roll + fold))
                tube.add(pts)
            ob = tube.build()
            _orient_outward(ob, lambda p, a0=a0, axis=axis: a0 + axis * (p - a0).dot(axis))
            _solidify(ob, 0.0025)
            _assign(ob, M("lin", "lin", pal.get("chemise", [0.86, 0.83, 0.76])))
            made.append(ob)

    if outfit == "medina":
        # souriya (chemise de dessous) : manches longues jusqu'au poignet, poignet resserré ; elles sortent des emmanchures
        for s in ("Left", "Right"):
            def ease_long(t, ang):
                e = 0.015 + 0.018 * (1 - t) ** 2 + 0.003 * math.sin(ang * 5 + t * 12) * (0.4 + t)
                return e if t < 0.9 else 0.008 + 0.002 * math.sin(ang * 9)
            ob = _sleeve(f"Manche_{s}", body, fr, s, 1.02, ease_long, top_extra=0.022, back=0.08)
            _ourlet(ob, 0.006); _solidify(ob, 0.0022)
            _assign(ob, M("lin", "lin", pal.get("chemise", [0.9, 0.88, 0.82])))
            made.append(ob)
    # ------------------------------------------------------------ sarouel (jambes amples, resserrées au bas du mollet)
    # L'ampleur est une AISANCE en centimètres ajoutée à la jambe réelle (et non un multiple de son rayon) : la silhouette
    # suit la cuisse, le genou et le mollet comme un vrai tissu porté, sans ballon. L'ancienne coupe (rayon × 1,45 à 1,75
    # au genou, fronces de 2 cm, revers à mi-mollet) gonflait deux bulles qui ballottaient à chaque pas.
    for s in ("Left", "Right"):
        reg = "legL" if s == "Left" else "legR"
        sgn = fr.side[s]
        h, kn, an = fr.hipj[s], fr.knee[s], fr.ankle[s]
        z_cuff = an.z + 0.22 * (kn.z - an.z)
        tube = Tube(f"Sarouel_{s}", 0.05)
        n = 40
        prev_leg = [0.07] * n
        steps = 34
        z_top = (z_hem_sh if outfit == "medina" else z_hem) + 0.03   # caché sous la chemise
        for k in range(steps):
            t = k / (steps - 1)
            z = z_top + (z_cuff - z_top) * t
            # point sur l'axe de la jambe (hanche → genou → cheville)
            if z >= kn.z:
                c = h.lerp(kn, (h.z - z) / max(h.z - kn.z, 1e-6))
            else:
                c = kn.lerp(an, (kn.z - z) / max(kn.z - an.z, 1e-6))
            c = Vector((c.x, c.y, z))
            # en haut, la coupe passe dans le bassin : on mesure jambe + tronc
            rs = body.ring(body.bvh[reg], c, FRONT, LEFTX, n, 0.25, False) or prev_leg
            rs = [min(r, 0.12) for r in rs]
            rs = _circ_smooth(rs, 2, 2)
            prev_leg = rs
            # aisance (m) : 3,2 cm sur la cuisse, 2,6 cm au genou (la jambe plie dedans), 1,6 cm sur le mollet, bande ajustée
            z_knee_t = (z_top - kn.z) / max(z_top - z_cuff, 1e-6)
            ease = (0.032 * (1 - _smoothstep(0.0, z_knee_t, t)) + 0.026 * _smoothstep(0.0, z_knee_t, t)) \
                * (1 - _smoothstep(z_knee_t, 0.92, t)) + 0.016 * _smoothstep(z_knee_t, 0.92, t)
            pts = []
            for i, r in enumerate(rs):
                a = TAU * i / n
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                # côté intérieur (vers l'autre jambe) : moitié moins d'aisance, les jambes ne se touchent pas
                inward = max(0.0, -d.x * sgn)
                R = r + ease * (1 - 0.5 * inward) + 0.004
                # plis de drapé verticaux doux (le tissu tombe de la hanche), quelques fronces légères au-dessus de la bande
                drape = 0.004 * math.sin(a * 5 + 0.8 + t * 1.5) * (1 - _smoothstep(0.75, 0.92, t))
                gath = 0.003 * math.sin(a * 9 + 1.7 * math.sin(t * 5)) * _smoothstep(0.75, 0.9, t) * (1 - _smoothstep(0.92, 0.96, t))
                # bande du bas : ajustée, sans plis
                if t > 0.94:
                    R = r + 0.008; gath = drape = 0.0
                # les plis creusent le tissu, jamais jusque sous la peau
                pts.append(c + d * max(R + gath + drape, r + 0.006))
            tube.add(pts)
        ob = tube.build()
        _orient_outward(ob, lambda p, h=h, an=an: Vector((h.lerp(an, 0.5).x, h.lerp(an, 0.5).y, p.z)))
        _ourlet(ob, 0.007)
        _solidify(ob, 0.0025)
        _assign(ob, M("coton", "coton", pal.get("sarouel", [0.62, 0.52, 0.38]), seed=3))
        made.append(ob)

    # ------------------------------------------------------------ gilet court (sedria) de drap, galonné
    vest_obj = None
    if outfit in ("sidibou", "medina"):
        farmla = outfit == "medina"
        # sedria (Sidi Bou) : ouverture en V ; farmla (Médina) : encolure plus fermée, devant droit
        def half_deg(t):
            return 5 + 20 * _smoothstep(0.55, 1.0, t) if farmla else 7 + 32 * _smoothstep(0.5, 1.0, t)
        vest = Tube("Gilet", 0.05)
        z_v0 = z_sash + 0.05
        z_arm = fr.z_shoulder - 0.15
        vlev = 52
        prev_vest = None
        NV = 110
        z_vtop = fr.z_neck - 0.03
        for k in range(vlev):
            t = k / (vlev - 1)
            z = z_v0 + (z_vtop - z_v0) * t
            c = fr.torso_center(z)
            half = math.radians(half_deg(t))   # ouverture en V vers le haut
            angs = [half + (TAU - 2 * half) * i / (NV - 1) for i in range(NV)]
            pts, rr = [], []
            for a in angs:
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                hit = torso_only.ray_cast(c + d * 0.6, -d, 0.6)
                rr.append(0.6 - hit[3] if hit[0] is not None else None)
            rr = _fill(rr)
            rr = [sum(rr[max(0, i - 2):i + 3]) / len(rr[max(0, i - 2):i + 3]) for i in range(NV)]
            if prev_vest is not None and z > fr.z_shoulder - 0.12:
                rr = [min(r, pr * 1.01) for r, pr in zip(rr, prev_vest)]
            prev_vest = rr
            for a, r in zip(angs, rr):
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                ease = 0.024 + 0.012 * _smoothstep(z_sash + 0.12, fr.spine2.z, z) * (1 - _smoothstep(fr.spine2.z, fr.z_shoulder, z))
                ease += 0.02 * (1 - _smoothstep(z_v0, z_v0 + 0.14, z))   # recouvre la chemise blousante au-dessus de la ceinture
                pts.append(c + d * (r + ease))
            vest.add(pts)

        def vest_keep(k, i):
            t = k / (vlev - 1)
            z = z_v0 + (z_vtop - z_v0) * t
            half = half_deg(t)
            a = half + (360 - 2 * half) * (i + 0.5) / (NV - 1)
            a = a - 360 if a > 180 else a
            # emmanchure elliptique
            zc, hz = (z_arm + fr.z_shoulder) / 2 + 0.01, (fr.z_shoulder - z_arm) / 2 + 0.005
            if ((abs(a) - 90) / 27) ** 2 + ((z - zc) / hz) ** 2 < 1.0:
                return False
            return True
        ve = vest.build(face_filter=vest_keep, closed=False)
        if farmla:
            _snap_ellipse(ve, fr, (z_arm + fr.z_shoulder) / 2 + 0.01, (fr.z_shoulder - z_arm) / 2 + 0.005, math.radians(27))
        _orient_outward(ve, lambda p: fr.torso_center(p.z))
        _solidify(ve, 0.004)
        _assign(ve, M("drap", "drap", pal.get("gilet", [0.11, 0.15, 0.27]), seed=5))
        made.append(ve)
        vest_obj = ve
        if not farmla:
            trim = _border_cord(ve, "Galon_Gilet", 0.0032)
            _assign(trim, M("galon", "galon", pal.get("galon", [0.78, 0.6, 0.28]), seed=7))
            made.append(trim)
        else:
            # broderie de la farmla : cordonnet de soie mordorée sur tous les bords, deux rangs de soutache le long du
            # devant et du bas, boutons de passementerie (‘aqad) en colonne de chaque côté de l'ouverture
            silk = M("harj", "soie", pal.get("harj", [0.72, 0.58, 0.32]), seed=25)
            dark = M("harj_fonce", "soie", pal.get("harj_fonce", [0.3, 0.12, 0.08]), seed=26)
            trim = _border_cord(ve, "Harj_Farmla_Bord", 0.0026)
            _assign(trim, silk); made.append(trim)
            R = vest.rings
            def lift(p, h=0.0018):
                c = fr.torso_center(p.z); q = Vector((p.x - c.x, p.y - c.y, 0))
                return p + q.normalized() * h
            k_top = vlev - 1
            for j, (ii, mat) in enumerate(((3, silk), (6, dark))):
                kb = 2 + j * 2
                left = [lift(R[k][ii]) for k in range(k_top - 1, kb - 1, -1)]
                hem = [lift(R[kb][i]) for i in range(ii + 1, NV - ii - 1)]
                right = [lift(R[k][NV - 1 - ii]) for k in range(kb, k_top)]
                cp = _cord_path(f"Harj_Farmla_Rang_{j}", left + hem + right, 0.0019 if j == 0 else 0.0016)
                _assign(cp, mat); made.append(cp)
            btns = []
            for side_i in (1, NV - 2):
                for q in range(9):
                    k = int(round(6 + (k_top - 14) * q / 8))
                    pnt = lift(R[k][side_i], 0.004)
                    d = pnt - fr.torso_center(pnt.z); d.z = 0
                    btns.append(_blob(f"Harj_Farmla_Bouton_{side_i}_{q}", pnt, d.normalized(), (0.005, 0.005, 0.005)))
            with bpy.context.temp_override(active_object=btns[0], selected_editable_objects=btns):
                bpy.ops.object.join()
            btns[0].name = "Harj_Farmla_Boutons"
            if not btns[0].data.uv_layers:
                btns[0].data.uv_layers.new(name="UV")
            _assign(btns[0], silk); made.append(btns[0])

    if outfit == "sahara":
        jeb = False
        rname = "Jebba" if jeb else "Gandoura"
        # ourlet : bas du mollet (jebba de Tunis), un peu plus bas pour la gandoura de marche du Sud
        z_rhem = fr.ankle["Left"].z + (0.36 if jeb else 0.28) * (fr.knee["Left"].z - fr.ankle["Left"].z)
        if jeb:
            # jebba : tombe droite et ample des épaules, sans taille marquée, s'évase vers le bas
            prof = [(z_rhem, 0.115), (fr.knee["Left"].z, 0.095), (fr.hips.z, 0.07), (fr.z_waist, 0.06), (fr.spine2.z, 0.046),
                    (fr.z_shoulder - 0.1, 0.032), (fr.z_neck, 0.024)]
        else:
            # gandoura : resserrée par la ceinture, blousante au-dessus, ample en bas
            prof = [(z_rhem, 0.1), (fr.knee["Left"].z, 0.082), (fr.hips.z, 0.05), (fr.z_waist - 0.02, 0.02), (fr.z_waist + 0.03, 0.022),
                    (fr.z_waist + 0.14, 0.05), (fr.spine2.z, 0.045), (fr.z_shoulder - 0.1, 0.034), (fr.z_neck, 0.022)]
        pz = [a for a, _ in prof]; pe = [b for _, b in prof]
        def ease_at(z):
            return float(np.interp(z, pz, pe))
        robe_ease["sash"] = ease_at(z_sash) + 0.004
        robe_ease["chest"] = ease_at(fr.spine2.z) + 0.006
        robe_ease["hips"] = ease_at(fr.hips.z + 0.02)
        robe_ease["fn"] = ease_at
        z_slit = fr.z_neck - (0.2 if jeb else 0.14)       # fente d'encolure devant
        slit_half = math.radians(2.4)
        z_ahc, ahz, aha = fr.z_shoulder - 0.115, 0.13, math.radians(27)   # emmanchures de la jebba (sans manches)
        N_R = 96
        tube = Tube(rname, 0.05)
        levels = 64
        zs = [z_rhem + (fr.z_neck - z_rhem) * (k / (levels - 1)) ** 0.9 for k in range(levels)]
        # 1) coupes mesurées sur le corps (tronc, bassin) ; sous le bassin la robe ne touche plus le corps : elle tombe
        #    en cône lisse depuis la coupe des hanches jusqu'à l'ourlet (sinon chaque coupe des jambes fait un bourrelet)
        z_cone = fr.hips.z - 0.03
        def measure(z):
            c = fr.torso_center(z)
            bvh = torso_legs if z < fr.hips.z + 0.02 else torso_only
            rs = body.ring(bvh, c, FRONT, LEFTX, N_R, 0.6, True)
            if z < z_sash + 0.02:
                rs = _convexify(rs)
            return _circ_smooth(rs, 2, 2)
        r_hip = measure(z_cone)
        radii, prev = [], None
        for k, z in enumerate(zs):
            if z < z_cone:
                radii.append(None); continue
            rs = measure(z)
            if prev is not None and z > fr.z_shoulder - 0.12:
                rs = [min(r, pr * 1.01) for r, pr in zip(rs, prev)]
            prev = rs
            radii.append(rs)
        # lissage vertical des coupes mesurées (pas de vaguelettes d'une coupe à l'autre)
        meas = [k for k, r in enumerate(radii) if r is not None]
        sm = {}
        for k in meas:
            if zs[k] > fr.z_shoulder - 0.12:
                sm[k] = radii[k]; continue
            win = [radii[j] for j in range(k - 2, k + 3) if j in meas and zs[j] <= fr.z_shoulder - 0.12]
            sm[k] = [sum(w[i] for w in win) / len(win) for i in range(N_R)]
        e_cone = ease_at(z_cone)
        ring_pts = []
        for k, z in enumerate(zs):
            c = fr.torso_center(z)
            low = 1 - _smoothstep(z_rhem, fr.hips.z, z)          # 1 à l'ourlet, 0 aux hanches
            s_c = max(0.0, (z_cone - z) / (z_cone - z_rhem))      # 0 au haut du cône, 1 à l'ourlet
            pts = []
            for i in range(N_R):
                a = _angle_of(i, N_R)
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                side = abs(math.sin(a))
                if z < z_cone:
                    # évasement : plus d'ampleur devant et derrière (le pas) que sur les côtés
                    flare = (0.03 + 0.03 * math.cos(a) ** 2) if jeb else (0.028 + 0.032 * math.cos(a) ** 2)
                    rr = r_hip[i] + e_cone + flare * s_c ** 1.15
                else:
                    e = ease_at(z)
                    # flancs : le bras pend le long du corps, la robe y reste plus près
                    e -= (0.02 if jeb else 0.018) * side ** 2 * _smoothstep(fr.hips.z - 0.05, fr.z_waist, z) * (1 - _smoothstep(fr.spine2.z, fr.z_shoulder, z))
                    rr = sm[k][i] + max(0.012, e)
                # plis de chute (verticaux), plus creusés vers le bas ; plis plats du dos de la jebba
                fold = (0.004 + 0.011 * low) * math.sin(a * 9 + 1.1 * math.sin(a * 2) + 0.4)
                if jeb and math.cos(a) < -0.6:
                    fold += 0.003 * math.sin(a * 22) * (1 - low)
                if not jeb:
                    fold += 0.005 * math.sin(a * 15 + 0.7) * math.exp(-((z - z_sash) / 0.08) ** 2)
                da = min(abs(math.remainder(a - TAU / 4, TAU)), abs(math.remainder(a + TAU / 4, TAU)))
                seam = -0.0018 * max(0.0, 1 - da / math.radians(2.5))
                pts.append(c + d * (rr + fold + seam))
            ring_pts.append(pts)
            tube.add(pts)
        # encolure ronde : bande de col posée sur celle de la chemise
        rn = body.ring(torso_only, Vector((0, fr.neck.y, fr.z_neck + 0.03)), FRONT, LEFTX, N_R, 0.4, True)
        for dz, extra in ((0.004, 0.016), (0.016, 0.0145)):
            pts = [Vector((0, fr.neck.y, fr.z_neck + dz)) + (FRONT * math.cos(_angle_of(i, N_R)) + LEFTX * math.sin(_angle_of(i, N_R))) * (rn[i] + extra) for i in range(N_R)]
            ring_pts.append(pts); tube.add(pts)
        zs_all = zs + [fr.z_neck + 0.004, fr.z_neck + 0.016]

        def robe_keep(k, i):
            z = 0.5 * (zs_all[k] + zs_all[min(k + 1, len(zs_all) - 1)])
            a = math.remainder(TAU * (i + 0.5) / N_R, TAU)
            if z > z_slit and abs(a) < slit_half:
                return False
            if jeb and ((abs(a) - TAU / 4) / aha) ** 2 + ((z - z_ahc) / ahz) ** 2 < 1.0:
                return False
            return True
        ob = tube.build(face_filter=robe_keep)
        if jeb:
            _snap_armholes(ob, fr, ring_pts, zs, N_R, z_ahc, ahz, aha)
        _orient_outward(ob, lambda p: fr.torso_center(p.z))
        _ourlet(ob, 0.009)
        _solidify(ob, 0.0035 if jeb else 0.003)
        robe_mat = M("jebba", "jebba", pal.get("jebba", [0.86, 0.82, 0.72]), seed=21) if jeb else \
            M("gandoura", "laine", pal.get("gandoura", [0.74, 0.64, 0.5]), seed=23)
        _assign(ob, robe_mat)
        made.append(ob)
        silk = M("harj", "soie", pal.get("harj", [0.8, 0.7, 0.48]), seed=25)
        # harj : cordonnet de soie le long de tous les bords (encolure, fente, emmanchures, ourlet)
        cord = _border_cord(ob, f"Harj_{rname}", 0.0024 if jeb else 0.0018)
        _assign(cord, silk); made.append(cord)
        # sur la poitrine de la jebba : deux rangs de broderie qui encadrent la fente et se rejoignent sous elle
        if jeb:
            def on_robe(ang, k, lift=0.0016):
                f = (ang % TAU) / TAU * N_R
                i0 = int(math.floor(f)) % N_R; u = f - math.floor(f)
                p0 = ring_pts[k][i0].lerp(ring_pts[k][(i0 + 1) % N_R], u)
                c = fr.torso_center(p0.z)
                return p0 + (Vector((p0.x - c.x, p0.y - c.y, 0))).normalized() * lift
            k_lo = max(k for k, z in enumerate(zs) if z < z_slit - 0.035)
            ks = [k for k in range(k_lo, levels)]
            for j, off in enumerate((math.radians(6.5), math.radians(10.5))):
                kb = k_lo - 2 * j
                left = [on_robe(slit_half + off, k) for k in range(kb, levels)]
                right = [on_robe(-(slit_half + off), k) for k in range(kb, levels)]
                bottom = [on_robe((slit_half + off) * (1 - 2 * q / 8), kb) for q in range(1, 8)]
                path = list(reversed(left)) + bottom + right
                pc = _cord_path(f"Harj_Plastron_{j}", path, 0.0021)
                _assign(pc, silk); made.append(pc)
            # petits boutons de soie (‘aqad) le long de la fente
            btns = []
            for q in range(7):
                z = z_slit + 0.012 + (fr.z_neck - 0.012 - z_slit) * q / 6
                k = min(range(levels), key=lambda kk: abs(zs[kk] - z))
                pnt = on_robe(-(slit_half + math.radians(1.2)), k, 0.004)
                d = (pnt - fr.torso_center(pnt.z)); d.z = 0
                btns.append(_blob(f"Harj_Bouton_{q}", pnt, d.normalized(), (0.0055, 0.0055, 0.0055)))
            with bpy.context.temp_override(active_object=btns[0], selected_editable_objects=btns):
                bpy.ops.object.join()
            btns[0].name = "Harj_Boutons"
            if not btns[0].data.uv_layers:
                btns[0].data.uv_layers.new(name="UV")
            _assign(btns[0], silk); made.append(btns[0])
        else:
            # gandoura : manches larges jusqu'à mi-avant-bras
            for s in ("Left", "Right"):
                def ease_wide(t, ang):
                    return 0.026 + 0.05 * t ** 1.6 + 0.006 * math.sin(ang * 4 + t * 7) * (0.3 + t)
                sl = _sleeve(f"Manche_Gandoura_{s}", body, fr, s, 0.52, ease_wide, cap=0.075)
                _ourlet(sl, 0.008); _solidify(sl, 0.003)
                _assign(sl, robe_mat); made.append(sl)
    # ------------------------------------------------------------ ceinture tissée (hzam) nouée sur le côté
    if outfit in ("sidibou", "sahara", "medina"):
        sash_h = 0.075 if outfit == "medina" else 0.1    # Médina : ceinture plus étroite, silhouette nette
        sash = Tube("Ceinture", 0.08)
        for k in range(8):
            z = z_sash - sash_h / 2 + sash_h * k / 7
            c = fr.torso_center(z)
            rs = _circ_smooth(body.ring(torso_only, c, FRONT, LEFTX, N_T, 0.6, True), 2, 2)
            pts = []
            for i, r in enumerate(rs):
                a = _angle_of(i, N_T)
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                wr = 0.0035 * math.sin(a * 17 + k) + 0.004 * math.sin(k / 7 * math.pi)   # tours de l'étoffe
                pts.append(c + d * (r + 0.02 + robe_ease["sash"] + wr))
            sash.add(pts)
        sa = sash.build()
        _orient_outward(sa, lambda p: fr.torso_center(p.z))
        _solidify(sa, 0.003)
        sash_mat = M("tisse", "tisse", pal.get("ceinture", [0.5, 0.08, 0.06]), palette=pal.get("ceinture_bandes"), seed=9)
        _assign(sa, sash_mat)
        made.append(sa)
        # nœud et deux pans tombants, à la hanche gauche
        knot_c = fr.torso_center(z_sash)
        rs = body.ring(torso_only, knot_c, FRONT, LEFTX, N_T, 0.6, True)
        ang = math.radians(55)
        i_k = int(round(ang / TAU * N_T)) % N_T
        kd = FRONT * math.cos(ang) + LEFTX * math.sin(ang)
        kp = knot_c + kd * (rs[i_k] + 0.035 + robe_ease["sash"])
        knot = _blob("Ceinture_Noeud", kp, kd, (0.05, 0.045, 0.035))
        _assign(knot, sash_mat); made.append(knot)
        # Médina : pans plus courts, écartés de la chemise qui bouffe sous la ceinture
        tails = ((-0.015, 0.15), (0.02, 0.19)) if outfit == "medina" else ((-0.015, 0.24), (0.02, 0.3))
        t_out = kd * 0.035 if outfit == "medina" else Vector()
        for j, (dx, L) in enumerate(tails):
            tail = _ribbon(f"Ceinture_Pan_{j}", kp + t_out + Vector((0, 0, -0.01)) + kd.cross(Vector((0, 0, 1))) * dx, kd, L, 0.07 - 0.01 * j)
            _assign(tail, sash_mat); made.append(tail)

    # ------------------------------------------------------------ balgha (babouches de cuir, talon rabattu)
    for s in ("Left", "Right"):
        reg = "footL" if s == "Left" else "footR"
        an, te = fr.ankle[s], fr.toe_end[s]
        heel = Vector((an.x, an.y, 0.0)) + (Vector((an.x, an.y, 0)) - Vector((te.x, te.y, 0))).normalized() * 0.075
        tip = Vector((te.x, te.y, 0.0)) + (Vector((te.x, te.y, 0)) - Vector((an.x, an.y, 0))).normalized() * 0.03
        axis = (tip - heel).normalized()
        side = axis.cross(Vector((0, 0, 1))).normalized()
        L = (tip - heel).length
        sandal = outfit == "sahara"
        tube = Tube(f"{'Sandale' if sandal else 'Balgha'}_{s}", 0.05)
        n = 28
        steps = 20
        prev_rs = None
        for k in range(steps):
            t = k / (steps - 1)
            c = heel.lerp(tip, t) + Vector((0, 0, 0.03 - 0.012 * t))
            rs = body.ring(body.bvh[reg], c, Vector((0, 0, 1)), side, n, 0.15, True)
            if rs:
                rs = [min(r, 0.08) for r in rs]
            # hors du pied (derrière le talon, devant les orteils) : on reprend la coupe voisine, un peu réduite
            rs = _circ_smooth(rs, 1, 2) if rs else [x * 0.9 for x in (prev_rs or [0.035] * n)]
            prev_rs = rs
            taper = 1.0 - 0.75 * _smoothstep(0.82, 1.0, t)   # bout arrondi, légèrement pointu
            pts = []
            for i, r in enumerate(rs):
                ang = TAU * i / n
                d = Vector((0, 0, 1)) * math.cos(ang) + side * math.sin(ang)
                p = c + d * ((r + 0.006) * taper)
                p.z = max(p.z, -0.012)          # semelle plate
                if t > 0.92:
                    p.z += 0.012 * (t - 0.92) / 0.08 * (d.z > -0.3)   # pointe relevée
                pts.append(p)
            tube.add(pts)

        def keep(k, i, steps=steps, n=n):
            t = k / (steps - 1)
            ang = TAU * (i + 0.5) / n
            up = math.cos(ang)
            if sandal:
                # na'l du Sud : semelle, large bride sur le cou-de-pied, bride d'orteil
                return up < -0.2 or 0.5 < t < 0.64 or 0.8 < t < 0.87
            # arrière : talon rabattu, il ne reste que la semelle et un rebord bas
            if t < 0.38 and up > -0.15:
                return False
            return True
        ob = tube.build(face_filter=keep, cap_end=True)
        _orient_outward(ob, lambda p, heel=heel, axis=axis: heel + axis * (p - heel).dot(axis) + Vector((0, 0, 0.035)))
        _solidify(ob, 0.006 if sandal else 0.004)
        _assign(ob, M("cuir_sandale" if sandal else "cuir_balgha", "cuir", pal.get("balgha", [0.72, 0.52, 0.16]), seed=11))
        made.append(ob)

    # ------------------------------------------------------------ chéchia (feutre rouge) et son gland noir
    if fr.crown is not None and outfit == "sahara":
        made += _cheche(body, fr, M, pal, robe_ease.get("fn"))
    elif fr.crown is not None:
        top = fr.crown
        z_base = top.z - 0.07
        hc = Vector((fr.head.x, fr.head.y - 0.005, z_base))
        n = 40
        rs = _circ_smooth(body.ring(body.bvh["head"], hc, FRONT, LEFTX, n, 0.3, True), 2, 3)
        cap = Tube("Chechia", 0.05)
        prof = [(0.0, 1.0), (0.008, 1.0), (0.03, 0.99), (0.052, 0.975), (0.066, 0.955), (0.076, 0.92), (0.084, 0.86), (0.089, 0.77), (0.093, 0.62), (0.095, 0.4), (0.096, 0.0001)]
        for dz, sc in prof:
            pts = []
            for i, r in enumerate(rs):
                a = TAU * i / n
                d = FRONT * math.cos(a) + LEFTX * math.sin(a)
                rr = (r + 0.007) * sc
                # portée un peu en arrière : la base remonte devant
                tilt = 0.012 * math.cos(a)
                pts.append(hc + d * rr + Vector((0, 0, dz + tilt)))
            cap.add(pts)
        ch = cap.build()
        _orient_outward(ch, lambda p, hc=hc: Vector((hc.x, hc.y, p.z)))
        _solidify(ch, 0.004)
        _assign(ch, M("feutre", "feutre", pal.get("chechia", [0.55, 0.05, 0.05]), seed=13))
        made.append(ch)
        # gland (kobbita) : cordon fixé au sommet, retombant à l'arrière gauche
        tc = hc + Vector((0, 0, 0.096))
        g = _tassel("Chechia_Gland", tc, Vector((0.35, 0.5, -0.8)).normalized(), 0.1)
        _assign(g, M("soie_noire", "coton", [0.02, 0.02, 0.025], seed=15))
        made.append(g)
        spec["_z_cap"] = z_base
        spec["_cap_center"] = hc

    # ------------------------------------------------------------ besace de cuir et bandoulière
    if outfit != "medina":
        zb = fr.hips.z + 0.02
        cb = fr.torso_center(zb)
        rsb = body.ring(torso_legs, cb, FRONT, LEFTX, N_T, 0.6, True)
        side_i = int(N_T / 4) if fr.side["Left"] > 0 else int(3 * N_T / 4)
        bag_pos = cb + Vector((fr.side["Left"], 0, 0)) * (rsb[side_i] + 0.075 + robe_ease["hips"])
        bag = _box("Besace", bag_pos, (0.07, 0.24, 0.2), 0.02)
        leather = M("cuir_besace", "cuir", pal.get("besace", [0.32, 0.19, 0.1]), seed=17)
        _assign(bag, leather); made.append(bag)
        flap = _box("Besace_Rabat", bag_pos + Vector((fr.side["Left"] * 0.038, 0, 0.04)), (0.012, 0.245, 0.14), 0.006)
        _assign(flap, leather); made.append(flap)
        # bandoulière : de l'épaule droite à la hanche gauche, posée sur le gilet
        def on_torso(ang_deg, z, lift=0.034):
            if "fn" in robe_ease:
                lift += robe_ease["fn"](z) + 0.006   # posée sur la robe, à l'aisance de la robe à cette hauteur
            c = fr.torso_center(min(z, fr.z_neck - 0.02))
            a = math.radians(ang_deg)
            d = FRONT * math.cos(a) + LEFTX * math.sin(a)
            bvh = torso_legs if z < fr.hips.z else torso_only
            hit = bvh.ray_cast(Vector((c.x, c.y, z)) + d * 0.7, -d, 0.7)
            return (hit[0] + d * lift) if hit[0] is not None else Vector((c.x, c.y, z)) + d * 0.2
        r_side = -90.0 * fr.side["Left"]          # épaule droite (côté -X si la gauche est +X)
        l_side = 90.0 * fr.side["Left"]
        z0, z1 = fr.z_shoulder + 0.03, bag_pos.z + 0.09
        sgn = fr.side["Left"]
        front_path = [on_torso(r_side * (1 - t) * 0.72 + (l_side - 15 * sgn) * t, z0 + (z1 - z0) * t ** 0.85) for t in [k / 27 for k in range(28)]]
        # sur l'épaule : on relie l'avant et l'arrière par le haut
        top = on_torso(r_side, z0 + 0.02, 0.03)
        # dans le dos : de l'épaule droite, par le milieu du dos (±180°), jusqu'à la hanche gauche
        back_path = [on_torso(r_side * 1.28 - sgn * (165 - 0.28 * 90) * t, z0 + (z1 - z0) * t ** 0.85) for t in [k / 27 for k in range(28)]]
        path = list(reversed(back_path)) + [top] + front_path
        strap = _strip("Bandouliere", path, 0.035)
        _assign(strap, leather); made.append(strap)

    # ------------------------------------------------------------ poids du squelette, parentage
    robe_obj = next((o for o in made if o.name in ("Jebba", "Gandoura")), None)
    cord_src = robe_obj or vest_obj
    for ob in made:
        if cord_src is not None and ob.name.startswith("Harj"):
            continue   # broderies : poids repris de la robe, plus bas
        _skin(ob, basemesh, rig, smooth=ob.name.startswith(("Chemise", "Sarouel", "Ceinture", "Gilet", "Galon", "Jebba", "Gandoura", "Harj", "Cheche")),
              # le sarouel suit maintenant la jambe de près : il plie avec elle (peu de lissage, sinon le genou flotte)
              iterations=2 if ob.name.startswith("Sarouel") else 6)
    # bas de chemise : il pend du bassin plus qu'il ne colle aux cuisses (sinon il s'étire à chaque pas)
    for ob in made:
        if ob.name == "Chemise":
            # Devant et derrière chaque cuisse, le bas suit la cuisse à 40 % (sinon la cuisse qui avance traverse le tissu).
            # La bande centrale, tendue entre les deux jambes, pend du bassin (92 %) : elle ne suit plus l'intérieur des
            # cuisses, qui la pinçaient en poche à l'entrejambe dès que les jambes se rapprochent (attente).
            hx = fr.hips.x
            _blend_to_bone(ob, P + "Hips", fr.hips.z + 0.02, z_hem_sh if outfit == "medina" else z_hem, 0.6,
                           alpha_of=lambda p: 0.6 + 0.32 * (1 - _smoothstep(0.035, 0.075, abs(p.x - hx))))
    # robes longues : sous le bassin, le tissu pend des hanches et suit les cuisses (jamais les tibias, qui le perceraient)
    for ob in made:
        if ob is robe_obj:
            _robe_weights(ob, fr, rig)
    for ob in made:
        if cord_src is not None and ob.name.startswith("Harj"):
            _skin_from(ob, cord_src, rig)
    # cheveux sous la chéchia : on retire ce qui la traverserait
    if "_z_cap" in spec:
        _trim_hair(rig, spec["_z_cap"], spec["_cap_center"], rs)
    return made


# ============================================================================ pièces annexes
def _ourlet(ob, h):
    """Ourlet : léger bourrelet le long des bords libres (double pli du tissu)."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    border = [v for v in bm.verts if v.is_boundary]
    for v in border:
        v.co += v.normal * 0.0012
    bm.to_mesh(ob.data); bm.free()


def _border_cord(ob, name, radius):
    """Cordon (galon) qui suit tous les bords libres d'un vêtement (après épaisseur : bord extérieur)."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bm.normal_update()
    # après solidify, les bords sont des bandes ; on prend les arêtes du bord extérieur d'origine :
    edges = [e for e in bm.edges if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.2]
    me = bpy.data.meshes.new(name)
    vmap, verts, es = {}, [], []
    for e in edges:
        ids = []
        for v in e.verts:
            if v.index not in vmap:
                vmap[v.index] = len(verts); verts.append(v.co.copy())
            ids.append(vmap[v.index])
        es.append(tuple(ids))
    bm.free()
    me.from_pydata([tuple(v) for v in verts], es, [])
    cu_ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(cu_ob)
    with bpy.context.temp_override(object=cu_ob, active_object=cu_ob, selected_objects=[cu_ob], selected_editable_objects=[cu_ob]):
        bpy.ops.object.convert(target="CURVE")
    cu_ob.data.bevel_depth = radius; cu_ob.data.bevel_resolution = 2; cu_ob.data.use_fill_caps = True
    with bpy.context.temp_override(object=cu_ob, active_object=cu_ob, selected_objects=[cu_ob], selected_editable_objects=[cu_ob]):
        bpy.ops.object.convert(target="MESH")
    me = cu_ob.data
    uvl = me.uv_layers.new(name="UV") if not me.uv_layers else me.uv_layers[0]
    for li, l in enumerate(me.loops):
        co = me.vertices[l.vertex_index].co
        uvl.data[li].uv = ((co.x + co.y) * 20, co.z * 20)
    for p in me.polygons:
        p.use_smooth = True
    return cu_ob


def _blob(name, c, d, size):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, location=c)
    ob = bpy.context.active_object; ob.name = name
    ob.rotation_euler = d.to_track_quat("X", "Z").to_euler()
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for p in ob.data.polygons:
        p.use_smooth = True
    return ob


def _ribbon(name, top, out_dir, length, width):
    """Pan d'étoffe qui pend (léger mouvement de tissu) avec une frange au bout."""
    verts, faces = [], []
    across = out_dir.cross(Vector((0, 0, 1))).normalized()
    rows = 12
    for k in range(rows + 1):
        t = k / rows
        p = top + Vector((0, 0, -length * t)) + out_dir * (0.012 + 0.02 * math.sin(t * 2.4)) + across * 0.01 * math.sin(t * 5)
        w = width * (1 - 0.25 * t)
        for j in range(5):
            u = j / 4 - 0.5
            verts.append(p + across * u * w + out_dir * 0.004 * math.sin(u * 6 + t * 4))
    for k in range(rows):
        for j in range(4):
            a = k * 5 + j
            faces.append((a, a + 1, a + 6, a + 5))
    # frange : fines lanières sous le pan
    base = rows * 5
    for j in range(9):
        u = j / 8 - 0.5
        p0 = verts[base] .lerp(verts[base + 4], j / 8)
        i0 = len(verts)
        verts += [p0, p0 + across * 0.003, p0 + across * 0.003 + Vector((0, 0, -0.04)), p0 + Vector((0, 0, -0.04))]
        faces.append((i0, i0 + 1, i0 + 2, i0 + 3))
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    uvl = me.uv_layers.new(name="UV")
    for li, l in enumerate(me.loops):
        co = me.vertices[l.vertex_index].co
        uvl.data[li].uv = (co.x * 12 + co.y * 12, co.z * 12)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    _solidify(ob, 0.002, 0.0)
    for p in ob.data.polygons:
        p.use_smooth = True
    return ob


def _tassel(name, top, direction, length):
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.003, depth=length * 0.6, location=top + direction * length * 0.3)
    cord = bpy.context.active_object
    cord.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.016, radius2=0.004, depth=length * 0.5, location=top + direction * length * 0.82)
    tuft = bpy.context.active_object
    tuft.rotation_euler = (-direction).to_track_quat("Z", "Y").to_euler()
    with bpy.context.temp_override(active_object=cord, selected_editable_objects=[cord, tuft]):
        bpy.ops.object.join()
    cord.name = name
    with bpy.context.temp_override(object=cord, active_object=cord, selected_objects=[cord], selected_editable_objects=[cord]):
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    me = cord.data
    if not me.uv_layers:
        me.uv_layers.new(name="UV")
    return cord


def _box(name, c, size, bevel):
    bpy.ops.mesh.primitive_cube_add(size=1, location=c)
    ob = bpy.context.active_object; ob.name = name; ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    m = ob.modifiers.new("Bevel", "BEVEL"); m.width = bevel; m.segments = 3
    _apply(ob, m.name)
    uvl = ob.data.uv_layers[0]
    for li, l in enumerate(ob.data.loops):
        co = ob.data.vertices[l.vertex_index].co
        uvl.data[li].uv = ((co.x + co.y) * 8, co.z * 8)
    for p in ob.data.polygons:
        p.use_smooth = True
    return ob


def _strip(name, path, width):
    verts, faces = [], []
    for k, p in enumerate(path):
        tang = (path[min(k + 1, len(path) - 1)] - path[max(k - 1, 0)]).normalized()
        out = Vector((p.x, p.y + 0.0, 0)).normalized() if Vector((p.x, p.y, 0)).length > 1e-4 else Vector((0, -1, 0))
        side = tang.cross(out).normalized()
        verts += [p - side * width / 2, p + side * width / 2]
        if k:
            a = 2 * (k - 1); faces.append((a, a + 1, a + 3, a + 2))
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    uvl = me.uv_layers.new(name="UV")
    for li, l in enumerate(me.loops):
        vi = l.vertex_index
        uvl.data[li].uv = ((vi % 2) * 0.4, (vi // 2) * 0.4)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    _solidify(ob, 0.003, 0.0)
    for p in ob.data.polygons:
        p.use_smooth = True
    return ob


# ============================================================================ poids et parentage
def _skin(ob, basemesh, rig, smooth, iterations=6):
    dt = ob.modifiers.new("Poids", "DATA_TRANSFER")
    dt.object = basemesh
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    dt.layers_vgroup_select_src = "ALL"
    dt.layers_vgroup_select_dst = "NAME"
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.datalayout_transfer(modifier=dt.name)
    _apply(ob, dt.name)
    # on ne garde que les os du squelette
    for g in list(ob.vertex_groups):
        if not g.name.startswith(P) or g.name not in rig.data.bones or not rig.data.bones[g.name].use_deform:
            ob.vertex_groups.remove(g)
    if smooth:
        _smooth_weights(ob, iterations=iterations)
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    ob.parent = rig
    ob.matrix_parent_inverse = rig.matrix_world.inverted()
    am = ob.modifiers.new("Armature", "ARMATURE"); am.object = rig


def _blend_to_bone(ob, bone, z_top, z_bottom, max_alpha, alpha_of=None):
    """Sous z_top, transfère progressivement les poids vers un os (jusqu'à max_alpha à z_bottom, ou alpha_of(p) : part
    maximale propre à chaque sommet)."""
    if bone not in ob.vertex_groups:
        ob.vertex_groups.new(name=bone)
    target = ob.vertex_groups[bone]
    mw = ob.matrix_world
    for v in ob.data.vertices:
        z = (mw @ v.co).z
        if z >= z_top:
            continue
        a = (alpha_of(mw @ v.co) if alpha_of else max_alpha) * _smoothstep(z_top, z_bottom, z)
        for g in v.groups:
            if g.group != target.index:
                ob.vertex_groups[g.group].add([v.index], g.weight * (1 - a), "REPLACE")
        cur = next((g.weight for g in v.groups if g.group == target.index), 0.0)
        target.add([v.index], cur * (1 - a) + a, "REPLACE")


def _smooth_weights(ob, iterations=6, factor=0.5):
    """Lissage laplacien des poids (tissu ample : il ne doit pas suivre chaque muscle)."""
    me = ob.data
    nv = len(me.vertices)
    groups = [g.index for g in ob.vertex_groups]
    if not groups:
        return
    W = np.zeros((nv, len(groups)))
    col = {g: j for j, g in enumerate(groups)}
    for v in me.vertices:
        for g in v.groups:
            if g.group in col:
                W[v.index, col[g.group]] = g.weight
    nbr = [[] for _ in range(nv)]
    for e in me.edges:
        a, b = e.vertices
        nbr[a].append(b); nbr[b].append(a)
    for _ in range(iterations):
        Wn = W.copy()
        for i in range(nv):
            if nbr[i]:
                Wn[i] = (1 - factor) * W[i] + factor * W[nbr[i]].mean(axis=0)
        W = Wn
    for j, g in enumerate(groups):
        vg = ob.vertex_groups[ob.vertex_groups.find(ob.vertex_groups[g].name)]
        for i in range(nv):
            w = float(W[i, j])
            if w > 0.002:
                vg.add([i], w, "REPLACE")
            else:
                vg.remove([i])


def _trim_hair(rig, z_cap, center, rs):
    for ob in rig.children_recursive:
        if ob.type != "MESH" or "hair" not in ob.name.lower() and "short" not in ob.name.lower():
            continue
        bm = bmesh.new(); bm.from_mesh(ob.data)
        mw = ob.matrix_world
        rm = max(rs) + 0.01
        kill = [v for v in bm.verts if (mw @ v.co).z > z_cap - 0.045 or
                ((mw @ v.co).z > z_cap - 0.03 and Vector(((mw @ v.co).x - center.x, (mw @ v.co).y - center.y)).length > rm - 0.004)]
        bmesh.ops.delete(bm, geom=kill, context="VERTS")
        bm.to_mesh(ob.data); bm.free()
        print("hair trimmed", ob.name, len(kill))


# ============================================================================ corps sous les vêtements
def cull_body(export_base, garment_objs, keep_regions=("head",), z_max=None):
    """Retire la peau entièrement couverte par les vêtements (elle traverserait le tissu en mouvement)."""
    dg = bpy.context.evaluated_depsgraph_get()
    polys, verts = [], []
    for g in garment_objs:
        ev = g.evaluated_get(dg); me = ev.to_mesh()
        off = len(verts)
        verts += [g.matrix_world @ v.co for v in me.vertices]
        polys += [[off + i for i in p.vertices] for p in me.polygons]
        ev.to_mesh_clear()
    if not polys:
        return 0
    bvh = BVHTree.FromPolygons(verts, polys)
    bm = bmesh.new(); bm.from_mesh(export_base.data)
    bm.normal_update()
    mw = export_base.matrix_world
    covered = set()
    for v in bm.verts:
        p = mw @ v.co; n = (mw.to_3x3() @ v.normal).normalized()
        if z_max is not None and p.z > z_max:
            continue
        # couvert si le tissu est au-dessus de la peau dans la direction de la normale, et aussi un peu de biais
        # couvert : le tissu est devant la peau (normale) et aussi vers le haut ou vers le bas (pas un bord de vêtement)
        def hit(dvec, dist):
            return bvh.ray_cast(p + dvec * 0.0005, dvec, dist)[0] is not None
        if hit(n, 0.12) and (hit((n + Vector((0, 0, 0.5))).normalized(), 0.12) or hit((n + Vector((0, 0, -0.5))).normalized(), 0.12)):
            covered.add(v.index)
    # on garde une marge : un sommet n'est retiré que si tous ses voisins sont couverts
    kill = [v for v in bm.verts if v.index in covered and all(e.other_vert(v).index in covered for e in v.link_edges)]
    bmesh.ops.delete(bm, geom=kill, context="VERTS")
    bm.to_mesh(export_base.data); bm.free()
    return len(kill)


# ============================================================================ tenues régionales (Médina, Sahara)
def _sleeve(name, body, fr, s, end_t, ease_fn, n=32, steps=26, cap=0.085, top_extra=0.0, back=0.06):
    """Manche le long du bras (épaule → coude → avant-bras) ; end_t : 0 = coude, 1 = poignet."""
    reg = "armL" if s == "Left" else "armR"
    a0, el, wr = fr.sh[s], fr.elbow[s], fr.wrist[s]
    start = a0 - (el - a0).normalized() * back
    end = el + (wr - el) * end_t
    l1, l2 = (el - start).length, (end - el).length

    def at(u):
        d = u * (l1 + l2)
        return start.lerp(el, d / l1) if d <= l1 else el.lerp(end, (d - l1) / max(l2, 1e-6))
    tube = Tube(name, 0.06)
    prev = [0.05] * n
    for k in range(steps):
        t = k / (steps - 1)
        c = at(t)
        axis = (at(min(1.0, t + 0.04)) - at(max(0.0, t - 0.04))).normalized()
        ex = (FRONT - axis * FRONT.dot(axis)).normalized(); ey = axis.cross(ex)
        rs = body.ring(body.merged([reg, "torso"]) if t < 0.3 else body.bvh[reg], c, ex, ey, n, 0.25, False) or prev
        rs = _circ_smooth([min(r, cap) for r in rs], 2, 2)
        prev = rs
        pts = []
        for i, r in enumerate(rs):
            d = ex * math.cos(TAU * i / n) + ey * math.sin(TAU * i / n)
            # haut de l'épaule (acromion) : la tête de manche le recouvre franchement
            up = top_extra * max(0.0, d.z) * max(0.0, 1 - t / 0.3)
            pts.append(c + d * (r + ease_fn(t, TAU * i / n) + up))
        tube.add(pts)
    ob = tube.build()
    _orient_outward(ob, lambda p, a0=a0, el=el: a0 + (el - a0).normalized() * (p - a0).dot((el - a0).normalized()))
    return ob


def _cord_path(name, path, radius):
    """Cordonnet (broderie) le long d'un chemin de points."""
    cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"
    sp = cu.splines.new("POLY"); sp.points.add(len(path) - 1)
    for p_, q in zip(sp.points, path):
        p_.co = (q.x, q.y, q.z, 1.0)
    cu.bevel_depth = radius; cu.bevel_resolution = 2; cu.use_fill_caps = True
    ob = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(ob)
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.convert(target="MESH")
    me = ob.data
    uvl = me.uv_layers.new(name="UV") if not me.uv_layers else me.uv_layers[0]
    for li, l in enumerate(me.loops):
        co = me.vertices[l.vertex_index].co
        uvl.data[li].uv = ((co.x + co.y) * 20, co.z * 20)
    for p_ in me.polygons:
        p_.use_smooth = True
    return ob


def _band(name, path, width, tile, taper=0.0):
    """Bande d'étoffe le long d'un chemin (UV à l'échelle réelle)."""
    verts, faces, uvs = [], [], []
    dist = 0.0
    for k, p in enumerate(path):
        tang = (path[min(k + 1, len(path) - 1)] - path[max(k - 1, 0)]).normalized()
        out = Vector((p.x, p.y, 0)).normalized() if Vector((p.x, p.y, 0)).length > 1e-4 else Vector((0, 1, 0))
        side = tang.cross(out).normalized()
        if k:
            dist += (p - path[k - 1]).length
        w = width * (1 - taper * k / max(1, len(path) - 1))
        verts += [p - side * w / 2, p + side * w / 2]
        uvs.append(dist / tile)
        if k:
            a = 2 * (k - 1); faces.append((a, a + 1, a + 3, a + 2))
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    uvl = me.uv_layers.new(name="UV")
    for li, l in enumerate(me.loops):
        vi = l.vertex_index
        uvl.data[li].uv = ((vi % 2) * width / tile, uvs[vi // 2])
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    _solidify(ob, 0.003, 0.0)
    for p_ in ob.data.polygons:
        p_.use_smooth = True
    return ob


def _cheche(body, fr, M, pal, robe_fn=None):
    """Chèche du Nefzaoua : longue étoffe de coton enroulée en tours lâches autour de la tête, un pan retombant dans le dos."""
    made = []
    top = fr.crown
    z_base = top.z - 0.098
    hc = Vector((fr.head.x, fr.head.y - 0.003, z_base))
    n = 56
    rs = _circ_smooth(body.ring(body.bvh["head"], hc, FRONT, LEFTX, n, 0.3, True), 2, 3)
    wrap = Tube("Cheche", 0.06)
    # (hauteur, échelle de l'anneau de base, épaisseur des tours)
    prof = [(0.0, 1.0, 0.006), (0.006, 1.0, 0.016), (0.02, 1.0, 0.024), (0.04, 0.99, 0.025), (0.06, 0.975, 0.025),
            (0.08, 0.94, 0.026), (0.097, 0.87, 0.022), (0.11, 0.76, 0.018), (0.12, 0.6, 0.014), (0.128, 0.4, 0.01),
            (0.132, 0.2, 0.006), (0.134, 0.001, 0.0)]
    rows = []
    for j, (dz, sc, th) in enumerate(prof):
        sub = 3 if j < len(prof) - 1 else 1
        for q in range(sub):
            if j == len(prof) - 1 and q:
                break
            if q:
                dz2, sc2, th2 = prof[j + 1]
                f = q / sub
                rows.append((dz + (dz2 - dz) * f, sc + (sc2 - sc) * f, th + (th2 - th) * f))
            else:
                rows.append((dz, sc, th))
    rows.sort()
    for dz, sc, th in rows:
        pts = []
        for i, r in enumerate(rs):
            a = TAU * i / n
            d = FRONT * math.cos(a) + LEFTX * math.sin(a)
            # tours en hélice : bourrelets de l'étoffe enroulée, plus marqués à mi-hauteur
            turns = 0.004 * (0.5 + 0.5 * math.sin(TAU * (dz / 0.03 + a / TAU) + 0.7 * math.sin(a * 3 + 0.5))) * min(1.0, th / 0.02)
            # le dernier tour croise le front en biais (de la tempe droite vers le haut gauche)
            if math.cos(a) > 0:
                line = 0.05 + 0.035 * math.sin(a)
                turns += 0.006 * math.exp(-((dz - line) / 0.011) ** 2) * math.cos(a) ** 0.5
            # le chèche se porte un peu plus bas derrière
            tilt = 0.014 * math.cos(a) * (1 - dz / 0.134)
            pts.append(hc + d * (r * sc + th + turns + 0.004) + Vector((0, 0, dz + tilt)))
        wrap.add(pts)
    ob = wrap.build()
    _orient_outward(ob, lambda p, hc=hc: Vector((hc.x, hc.y, p.z)))
    _ourlet(ob, 0.006)
    _solidify(ob, 0.004)
    mat = M("cheche", "lin", pal.get("cheche", [0.88, 0.83, 0.72]), seed=27)
    _assign(ob, mat); made.append(ob)
    # pan retombant dans le dos : de l'arrière du chèche jusqu'aux omoplates, il pend puis se pose sur le dos
    hn = body.merged(["head", "torso"])
    back = Vector((0, 1, 0))
    path, y_prev = [], None
    z0 = z_base + 0.01 - 0.014
    z1 = fr.spine2.z + 0.02
    for k in range(30):
        z = z0 + (z1 - z0) * k / 29
        c = Vector((fr.head.x, fr.torso_center(min(z, fr.z_neck)).y if z < fr.z_neck else fr.head.y, z))
        hit = hn.ray_cast(c + back * 0.5, -back, 0.5)
        lift = 0.03 if z > fr.z_neck else 0.018 + (robe_fn(z) if robe_fn else 0.0)
        y = (hit[0].y if hit[0] is not None else c.y + 0.1) + lift
        y = y if y_prev is None else max(y, y_prev - 0.004)   # l'étoffe pend : elle ne rentre pas dans le creux de la nuque
        y_prev = y
        path.append(Vector((fr.head.x + 0.012 * math.sin(k / 29 * 2.2), y, z)))
    tail = _band("Cheche_Pan", path, 0.075, 0.06, taper=-0.75)   # étroit sous le chèche, s'élargit en tombant
    _assign(tail, mat); made.append(tail)
    return made


def _robe_weights(ob, fr, rig):
    """Robe longue : le bras ne tire pas le tissu (poids des bras rendus à l'épaule) ; sous le bassin la robe pend des
    hanches et suit les cuisses, jusqu'à ne plus suivre qu'elles sous le genou (le tibia et le pied n'y ont aucun poids)."""
    H, Lg, Rg = P + "Hips", P + "LeftUpLeg", P + "RightUpLeg"
    for nm in (H, Lg, Rg, P + "LeftShoulder", P + "RightShoulder"):
        if nm not in ob.vertex_groups and nm in rig.data.bones:
            ob.vertex_groups.new(name=nm)
    names = {g.index: g.name for g in ob.vertex_groups}
    idx = {g.name: g.index for g in ob.vertex_groups}
    mw = ob.matrix_world
    z_top, z_knee = fr.hips.z + 0.04, (fr.knee["Left"].z + fr.knee["Right"].z) / 2
    sgn = fr.side["Left"]
    share = 0.72
    for v in ob.data.vertices:
        wd = {}
        for g in v.groups:
            nm = names[g.group]
            side = "Left" if nm.startswith(P + "Left") else "Right" if nm.startswith(P + "Right") else None
            if side and ("Arm" in nm or "Hand" in nm) and (P + side + "Shoulder") in idx:
                nm = P + side + "Shoulder"
            wd[nm] = wd.get(nm, 0.0) + g.weight
        p = mw @ v.co
        a = _smoothstep(z_top, z_knee, p.z) if p.z < z_top else 0.0
        if a > 0:
            sL = _smoothstep(-0.06, 0.06, (p.x - fr.hips.x) * sgn)
            wd = {k: w * (1 - a) for k, w in wd.items()}
            for k, w in ((H, 1 - share), (Lg, share * sL), (Rg, share * (1 - sL))):
                wd[k] = wd.get(k, 0.0) + w * a
        for g in list(v.groups):
            ob.vertex_groups[g.group].remove([v.index])
        for k, w in wd.items():
            if w > 0.002 and k in idx:
                ob.vertex_groups[idx[k]].add([v.index], w, "REPLACE")
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)


def _skin_from(ob, src, rig):
    """Broderie posée sur la robe : mêmes poids que le tissu qui la porte (elle ne s'en détache pas en mouvement)."""
    dt = ob.modifiers.new("Poids", "DATA_TRANSFER")
    dt.object = src; dt.use_vert_data = True; dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"; dt.layers_vgroup_select_src = "ALL"; dt.layers_vgroup_select_dst = "NAME"
    # la robe porte déjà son modificateur d'armature : on transfère depuis le maillage au repos
    am = src.modifiers.get("Armature")
    if am:
        am.show_viewport = False
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.datalayout_transfer(modifier=dt.name)
    _apply(ob, dt.name)
    if am:
        am.show_viewport = True
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    ob.parent = rig
    ob.matrix_parent_inverse = rig.matrix_world.inverted()
    am2 = ob.modifiers.new("Armature", "ARMATURE"); am2.object = rig


def _snap_armholes(ob, fr, ring_pts, zs, N, zc, hz, ha):
    """Bord d'emmanchure : les sommets du bord (en escalier, à cause de la grille) sont replacés sur l'ellipse, en restant
    sur la surface de la robe (interpolation dans la grille des coupes)."""
    zs_np = np.array(zs)
    def surf(a, z):
        kf = float(np.interp(z, zs_np, np.arange(len(zs))))
        k0 = min(int(kf), len(zs) - 2); u = kf - k0
        f = (a % TAU) / TAU * N; i0 = int(math.floor(f)) % N; w = f - math.floor(f)
        p0 = ring_pts[k0][i0].lerp(ring_pts[k0][(i0 + 1) % N], w)
        p1 = ring_pts[k0 + 1][i0].lerp(ring_pts[k0 + 1][(i0 + 1) % N], w)
        return p0.lerp(p1, u)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    moved = 0
    for v in bm.verts:
        if not v.is_boundary:
            continue
        p = v.co; c = fr.torso_center(p.z); q = p - c
        a = math.atan2(q.dot(LEFTX), q.dot(FRONT))
        sa = 1.0 if a >= 0 else -1.0
        da, dz = (abs(a) - TAU / 4) / ha, (p.z - zc) / hz
        f = math.sqrt(da * da + dz * dz)
        if not (0.55 < f < 1.6) or p.z > zs[-1] - 0.02:
            continue
        a2 = sa * (TAU / 4 + da / f * ha); z2 = zc + dz / f * hz
        v.co = surf(a2, z2); moved += 1
    bm.to_mesh(ob.data); bm.free()
    print("ARMHOLE snapped", moved)


def _snap_ellipse(ob, fr, zc, hz, ha):
    """Bord d'emmanchure en escalier (grille) replacé sur l'ellipse (angle autour du tronc, hauteur), à rayon constant."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    moved = 0
    for v in bm.verts:
        if not v.is_boundary:
            continue
        p = v.co; c = fr.torso_center(p.z); q = p - c
        a = math.atan2(q.dot(LEFTX), q.dot(FRONT))
        da, dz = (abs(a) - TAU / 4) / ha, (p.z - zc) / hz
        f = math.sqrt(da * da + dz * dz)
        if not (0.6 < f < 1.5):
            continue
        sa = 1.0 if a >= 0 else -1.0
        a2 = sa * (TAU / 4 + da / f * ha); z2 = zc + dz / f * hz
        r = Vector((q.x, q.y, 0)).length
        c2 = fr.torso_center(z2)
        v.co = c2 + (FRONT * math.cos(a2) + LEFTX * math.sin(a2)) * r
        moved += 1
    bm.to_mesh(ob.data); bm.free()
    print("ELLIPSE snapped", ob.name, moved)

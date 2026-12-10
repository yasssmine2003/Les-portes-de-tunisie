"""
Peau : barbe courte peinte dans la texture du visage, grain de peau (carte de normales de détail, raccordable).

La zone de barbe est calculée sur la géométrie réelle du visage (menton, mâchoire, joues sous la pommette, moustache,
lèvres exclues) puis rastérisée dans l'espace UV de la texture du corps : les poils suivent exactement le visage.
"""
import bpy, math
import numpy as np
from mathutils import Vector
import fabrics


def _sm(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def _landmarks(basemesh, rig):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = basemesh.evaluated_get(dg)
    me = ev.to_mesh()
    mw = basemesh.matrix_world
    co = np.array([tuple(mw @ v.co) for v in me.vertices])
    head = rig.matrix_world @ rig.data.bones["mixamorig:Head"].head_local
    near = (np.abs(co[:, 0] - head.x) < 0.1) & (co[:, 2] > head.z - 0.12) & (co[:, 2] < head.z + 0.3)
    idx = np.where(near)[0]
    nose = co[idx[np.argmin(co[idx, 1])]]
    front = idx[(co[idx, 1] < head.y - 0.02) & (co[idx, 2] < nose[2])]
    chin_z = co[front, 2].min()
    return ev, me, co, head, near, nose, chin_z


def _raster(me, w, W, H):
    mask = np.zeros((H, W), dtype=np.float32)
    uvl = me.uv_layers.active.data
    for p in me.polygons:
        vs = list(p.vertices)
        if w[vs].max() <= 0.01:
            continue
        uv = np.array([tuple(uvl[li].uv) for li in p.loop_indices]) * [W, H]
        ws = w[vs]
        for t in range(1, len(vs) - 1):
            tri = uv[[0, t, t + 1]]; tw = ws[[0, t, t + 1]]
            x0, y0 = np.floor(tri.min(0)).astype(int); x1, y1 = np.ceil(tri.max(0)).astype(int)
            x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W - 1), min(y1, H - 1)
            if x1 < x0 or y1 < y0:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            (ax, ay), (bx, by), (cx, cy) = tri
            den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
            if abs(den) < 1e-9:
                continue
            l1 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / den
            l2 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / den
            l3 = 1 - l1 - l2
            inside = (l1 >= -0.01) & (l2 >= -0.01) & (l3 >= -0.01)
            val = l1 * tw[0] + l2 * tw[1] + l3 * tw[2]
            sub = mask[y0:y1 + 1, x0:x1 + 1]
            sub[inside] = np.maximum(sub[inside], val[inside])
    return mask


def _apply(img, mask, strength, color, density, seed):
    W, H = img.size
    rng = np.random.default_rng(seed)
    hairs = (rng.random((H, W)) < density * 0.55).astype(np.float32)
    fine = fabrics._noise(900, seed, n=H) if H == W else np.full((H, W), 0.5)
    k = mask * (0.62 + 0.25 * hairs + 0.13 * fine) * strength
    px = np.empty(W * H * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
    px[..., :3] = px[..., :3] * (1 - k[..., None]) + np.array(color)[None, None] * k[..., None]
    img.pixels.foreach_set(px.ravel())


def beard(basemesh, rig, img, strength=0.55, color=(0.10, 0.075, 0.06), density=0.8):
    ev, me, co, head, near, nose, chin_z = _landmarks(basemesh, rig)
    mouth_z = nose[2] - 0.035
    x = co[:, 0] - head.x; y = co[:, 1]; z = co[:, 2]
    top = nose[2] - 0.012 + 0.03 * np.clip(np.abs(x) / 0.07, 0, 1)
    w = _sm(chin_z - 0.045, chin_z - 0.015, z) * (1 - _sm(top - 0.008, top + 0.008, z))
    w *= 1 - _sm(head.y + 0.015, head.y + 0.045, y)
    w *= 1 - _sm(0.062, 0.075, np.abs(x))
    lip = ((x / 0.028) ** 2 + ((z - mouth_z) / 0.011) ** 2) < 1.0
    w[lip] = 0.0
    w[~near] = 0
    W, H = img.size
    mask = _raster(me, w, W, H)
    ev.to_mesh_clear()
    _apply(img, mask, strength, color, density, 21)
    print("beard pixels", int((mask > 0.05).sum()))


def scalp(basemesh, rig, img, strength=0.75, color=(0.05, 0.04, 0.035), density=0.95):
    """Cheveux coupés ras (portés sous la chéchia) : tout le crâne au-dessus de la ligne d'implantation naturelle."""
    ev, me, co, head, near, nose, chin_z = _landmarks(basemesh, rig)
    x = co[:, 0] - head.x; y = co[:, 1] - head.y; z = co[:, 2]
    brow = nose[2] + 0.075                    # ligne frontale
    ear_top = nose[2] + 0.02
    # front : au-dessus de la ligne frontale ; tempes et côtés : au-dessus du haut de l'oreille, en avant de celle-ci
    # un peu plus bas (pattes) ; nuque : jusqu'au bas du crâne
    line = np.where(y < -0.05, brow,                                     # front
           np.where(y < 0.0, ear_top - 0.025 * np.clip(-y / 0.05, 0, 1) * 0 - 0.03,  # pattes devant l'oreille
           head.z - 0.025))                                              # derrière l'oreille et nuque
    w = _sm(line - 0.006, line + 0.01, z)
    # oreilles exclues
    ear = (np.abs(x) > 0.066) & (np.abs(y) < 0.03) & (z > nose[2] - 0.03) & (z < nose[2] + 0.035)
    w[ear] = 0
    w[~near] = 0
    W, H = img.size
    mask = _raster(me, w, W, H)
    ev.to_mesh_clear()
    _apply(img, mask, strength, color, density, 23)
    print("scalp pixels", int((mask > 0.05).sum()))


def pores(path):
    """Grain de peau raccordable (pores + micro-rides), à répéter ~40 fois sur le corps (carte de détail)."""
    h = 0.55 * (1 - np.abs(fabrics._noise(320, 31) - 0.5) * 2) + 0.3 * fabrics._noise(120, 32) + 0.15 * fabrics._noise(40, 33)
    pits = fabrics._noise(500, 34); h -= 0.35 * (pits > 0.78)
    fabrics.save_rgb(path, fabrics._normal(h, 0.9))

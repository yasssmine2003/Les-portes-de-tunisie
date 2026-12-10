"""
Textures de tissus et de cuirs générées (numpy), toutes raccordables (tileables) :
albédo (sRGB), carte de normales (convention OpenGL, comme Unity), carte « metallic-smoothness » (R = métal, A = lissé).

Chaque matière est décrite par un relief (hauteur) et une variation de teinte :
  lin    : toile (armure unie) de fils irréguliers (« flammes » du lin), ton cassé
  coton  : toile plus serrée et plus régulière
  drap   : drap de laine foulé (sergé fin sous un léger feutrage)
  feutre : feutre de laine (chéchia), fibres courtes et denses
  cuir   : grain de cuir (cellules), plis fins
  tisse  : tissage à bandes (ceinture) — les couleurs des bandes viennent de la palette
  galon  : galon de passementerie (chevrons), métallique
  jebba  : sergé fin laine et soie de la jebba de Tunis, rayures ton sur ton, léger lustre
  laine  : laine tissée à la main (gandoura du Sud), fil irrégulier, chiné
  soie   : cordonnet de soie torsadé (harj, broderie de la jebba)
"""
import numpy as np

N = 1024
RNG = np.random.default_rng(1750)


def _noise(scale, seed=None, n=N):
    """Bruit périodique : champ aléatoire filtré en fréquence (raccordable par construction)."""
    rng = np.random.default_rng(seed) if seed is not None else RNG
    f = np.fft.fft2(rng.standard_normal((n, n)))
    ky = np.fft.fftfreq(n)[:, None]; kx = np.fft.fftfreq(n)[None, :]
    k = np.sqrt(kx * kx + ky * ky) * n
    f *= np.exp(-(k / scale) ** 2)
    out = np.real(np.fft.ifft2(f))
    out -= out.min(); out /= max(out.max(), 1e-9)
    return out


def _grid(n=N):
    y, x = np.mgrid[0:n, 0:n] / n
    return x, y


def _weave(threads, twill=False, slub=0.0, seed=0):
    """Hauteur d'une armure toile (ou sergé) : fils de chaîne et de trame qui passent dessus/dessous."""
    x, y = _grid()
    fx, fy = x * threads, y * threads
    ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    # profil arrondi de chaque fil
    warp = np.sin(np.pi * (fx - ix)) ** 0.6
    weft = np.sin(np.pi * (fy - iy)) ** 0.6
    over = ((ix + iy) % 3 == 0) if twill else ((ix + iy) % 2 == 0)
    # le fil du dessus bombe au milieu de sa flotte
    h = np.where(over, 0.55 + 0.45 * warp * np.sin(np.pi * (fy - iy)) ** 0.3,
                 0.55 + 0.45 * weft * np.sin(np.pi * (fx - ix)) ** 0.3)
    h *= np.where(over, warp, weft) * 0.5 + 0.5
    if slub > 0:
        # irrégularité du fil : épaisseur qui varie le long du fil
        sx = _noise(threads * 0.8, seed + 1)[:, :1] * np.ones((1, N))
        sy = (_noise(threads * 0.8, seed + 2)[:1, :] * np.ones((N, 1)))
        h *= 1 + slub * (np.where(over, sy, sx) - 0.5)
    return np.clip(h, 0, 1)


def _normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength * N / 256
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength * N / 256
    n = np.dstack([-dx, dy, np.ones_like(h)])  # image : ligne 0 en haut → +Y vers le haut (OpenGL)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def _srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)


def make(kind, color, palette=None, seed=0):
    """Retourne (albedo RGB linéaire→sRGB [0..1], normale RGB, ms RGBA) en tableaux N×N."""
    color = np.array(color[:3], dtype=float)
    metal, smooth_base, smooth_var = 0.0, 0.2, 0.1
    if kind == "lin":
        h = _weave(90, slub=0.9, seed=seed); var = _noise(40, seed + 3) * 0.6 + _noise(8, seed + 4) * 0.4
        alb = color[None, None] * (0.92 + 0.08 * h[..., None]) * (0.95 + 0.08 * var[..., None]); ns = 1.1; smooth_base = 0.18
    elif kind == "coton":
        h = _weave(72, slub=0.3, seed=seed); var = _noise(30, seed + 3)
        alb = color[None, None] * (0.82 + 0.18 * h[..., None]) * (0.95 + 0.08 * var[..., None]); ns = 1.8; smooth_base = 0.16
    elif kind == "drap":
        tw = _weave(110, twill=True, seed=seed); felt = _noise(160, seed + 5)
        h = 0.45 * tw + 0.55 * felt; var = _noise(25, seed + 6)
        alb = color[None, None] * (0.86 + 0.14 * h[..., None]) * (0.93 + 0.12 * var[..., None]); ns = 1.4; smooth_base = 0.22
    elif kind == "feutre":
        h = 0.6 * _noise(220, seed + 7) + 0.4 * _noise(60, seed + 8); var = _noise(18, seed + 9)
        alb = color[None, None] * (0.85 + 0.15 * h[..., None]) * (0.9 + 0.15 * var[..., None]); ns = 1.6; smooth_base = 0.12
    elif kind == "cuir":
        cells = _noise(90, seed + 10); grain = np.abs(cells - 0.5) * 2  # crêtes du grain
        creases = _noise(12, seed + 11)
        h = 0.7 * (1 - grain) + 0.3 * creases; var = _noise(10, seed + 12)
        alb = color[None, None] * (0.8 + 0.2 * h[..., None]) * (0.85 + 0.25 * var[..., None]); ns = 2.5
        smooth_base, smooth_var = 0.45, 0.2
    elif kind == "tisse":
        h = _weave(64, twill=True, seed=seed); x, y = _grid()
        pal = np.array(palette if palette else [color], dtype=float)
        # bandes horizontales de largeurs variées, répétées deux fois par tuile
        widths = np.array([5, 1, 2, 1, 7, 1, 3, 1], dtype=float); edges = np.cumsum(widths) / widths.sum()
        band = np.searchsorted(edges, (y * 2) % 1.0)
        base = pal[band % len(pal)]
        alb = base * (0.8 + 0.2 * h[..., None]) * (0.94 + 0.1 * _noise(30, seed + 13)[..., None]); ns = 2.0; smooth_base = 0.18
    elif kind == "galon":
        x, y = _grid()
        chevron = np.abs(((x * 16 + np.abs((y * 2 % 1) - 0.5) * 4) % 1) - 0.5) * 2
        h = 0.5 * chevron + 0.5 * _weave(96, seed=seed); var = _noise(40, seed + 14)
        alb = color[None, None] * (0.7 + 0.3 * h[..., None]) * (0.92 + 0.1 * var[..., None]); ns = 3.0
        metal, smooth_base, smooth_var = 0.85, 0.5, 0.25
    elif kind == "jebba":
        x, y = _grid()
        h = _weave(130, twill=True, slub=0.25, seed=seed); var = _noise(35, seed + 15) * 0.7 + _noise(6, seed + 16) * 0.3
        # rayures « mahsoub » ton sur ton : fils plus brillants tous les 4 mm environ (sens de la hauteur du vêtement)
        stripe = (((x * 24) % 1.0) < 0.16).astype(float)
        alb = color[None, None] * (0.9 + 0.08 * h[..., None]) * (1 - 0.04 * stripe[..., None]) * (0.97 + 0.05 * var[..., None])
        h = h * (1 - 0.3 * stripe) + 0.3 * stripe; ns = 1.0; smooth_base, smooth_var = 0.3, 0.14
    elif kind == "laine":
        h = _weave(46, slub=1.1, seed=seed); var = _noise(110, seed + 17) * 0.5 + _noise(9, seed + 18) * 0.5
        alb = color[None, None] * (0.83 + 0.17 * h[..., None]) * (0.9 + 0.17 * var[..., None]); ns = 2.2; smooth_base = 0.12
    elif kind == "soie":
        x, y = _grid()
        h = np.abs(((x * 48 + y * 48) % 1.0) - 0.5) * 2; var = _noise(30, seed + 19)
        alb = color[None, None] * (0.72 + 0.28 * h[..., None]) * (0.95 + 0.08 * var[..., None]); ns = 2.4
        smooth_base, smooth_var = 0.5, 0.2
    else:
        raise ValueError(kind)
    nrm = _normal(h, ns)
    ms = np.zeros((N, N, 4))
    ms[..., 0] = metal * (0.85 + 0.15 * h)
    ms[..., 3] = np.clip(smooth_base + smooth_var * (h - 0.5), 0, 1)
    return np.clip(alb, 0, 1), nrm, ms   # couleurs données en sRGB


def save_rgb(path, arr, alpha=None):
    """Écrit une image PNG via Blender (bpy), sans dépendance externe."""
    import bpy
    h, w = arr.shape[:2]
    img = bpy.data.images.new("tmp_" + str(abs(hash(path)) % 10 ** 8), w, h, alpha=True, float_buffer=False)
    px = np.ones((h, w, 4), dtype=np.float32)
    px[..., :3] = arr[..., :3]
    if arr.shape[2] == 4:
        px[..., 3] = arr[..., 3]
    if alpha is not None:
        px[..., 3] = alpha
    img.colorspace_settings.name = "Non-Color"  # les valeurs sont déjà encodées
    img.pixels.foreach_set(px[::-1].ravel())     # Blender : ligne 0 en bas
    img.filepath_raw = path; img.file_format = "PNG"; img.save()
    bpy.data.images.remove(img)

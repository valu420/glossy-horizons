# Marcos fotográficos del modo cámara (HU-48, épica E11 · Cámara fotográfica).
# Estética Frutiger Aero y sus primos (los mundos del Hub): vidrio, burbujas y agua, degradados, naturaleza,
# vectores Y2K y Frutiger Evil. El de cubos negros (Dark Aero) se renderiza en Blender (marco_dark_aero_blender.py).
#
# Se corre con Python 3 (numpy + Pillow):
#   python ArteFuente/UI/marcos_camara.py <carpeta del proyecto> [--preview carpeta]
# Genera en Assets/_Project/Player/UI/Marcos (1920x1080, PNG con transparencia; el centro queda libre):
#   T_Marco_Vidrio.png      bisel de vidrio Aero con brillo azul por dentro
#   T_Marco_Burbujas.png    burbujas iridiscentes, agua con espuma y mariposas de cristal
#   T_Marco_Aurora.png      degradado tipo aurora, cintas de luz y destellos
#   T_Marco_Primavera.png   cintas verdes, tulipán, enredaderas, dientes de león y mariposas
#   T_Marco_Vector.png      Y2K: dianas, estrellas, espirales, semitonos y rayas
#   T_Marco_Evil.png        Frutiger Evil: humo, murciélagos, cometa, brasas y líquido rojo
#   T_Marco_Muestra.png     paisajito para las miniaturas del panel (384x216)
# Todo se dibuja con formas (distancias con signo y polígonos), sin imágenes de internet.
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H = 1920, 1080
raiz = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else os.getcwd()
SALIDA = os.path.join(raiz, "Assets/_Project/Player/UI/Marcos")
os.makedirs(SALIDA, exist_ok=True)
PREVIEW = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None

X, Y = np.meshgrid(np.arange(W, dtype=np.float32) + 0.5, np.arange(H, dtype=np.float32) + 0.5)
TODO = (slice(None), slice(None))
SSM = 3   # supermuestreo de los polígonos


# ================================================================== utilidades
def nuevo():
    return np.zeros((H, W, 4), np.float32)          # RGBA premultiplicado


def pintar(img, sl, color, alfa):
    """'over' de un color (tupla o arreglo h,w,3) con alfa (h,w) sobre la región sl."""
    alfa = np.clip(alfa, 0, 1)
    a = alfa[..., None]
    reg = img[sl]
    c = np.asarray(color, np.float32)
    if c.ndim == 1:
        c = c[None, None, :]
    reg[..., :3] = c * a + reg[..., :3] * (1 - a)
    reg[..., 3:] = a + reg[..., 3:] * (1 - a)


def cubrir(d, suave=1.0):
    return np.clip(0.5 - d / suave, 0, 1)


def suave(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def mezcla(c0, c1, t):
    t = np.asarray(t, np.float32)[..., None]
    return np.asarray(c0, np.float32) * (1 - t) + np.asarray(c1, np.float32) * t


def hsv(h, s, v):
    h = np.asarray(h, np.float32) % 1.0
    i = np.floor(h * 6)
    f = h * 6 - i
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    i = i.astype(int) % 6
    r = np.choose(i, [v, q, p, p, t, v]); g = np.choose(i, [t, v, v, q, p, p]); b = np.choose(i, [p, p, t, v, v, q])
    return np.stack([r, g, b], -1).astype(np.float32)


def caja_redondeada(x, y, cx, cy, w, h, r):
    qx = np.abs(x - cx) - (w / 2 - r)
    qy = np.abs(y - cy) - (h / 2 - r)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def region(x0, y0, x1, y1):
    x0, y0 = max(0, int(x0)), max(0, int(y0))
    x1, y1 = min(W, int(math.ceil(x1))), min(H, int(math.ceil(y1)))
    if x1 <= x0 or y1 <= y0:
        return None
    return (slice(y0, y1), slice(x0, x1))


def mascara(pts_todos, dibujar, pad=4, desenfoque=0.0):
    """Dibuja con PIL (supermuestreado) en la caja de los puntos y devuelve (región, alfa)."""
    xs = [p[0] for p in pts_todos]; ys = [p[1] for p in pts_todos]
    pad = pad + desenfoque * 3
    sl = region(min(xs) - pad, min(ys) - pad, max(xs) + pad, max(ys) + pad)
    if sl is None:
        return None, None
    x0, y0 = sl[1].start, sl[0].start
    w, h = sl[1].stop - x0, sl[0].stop - y0
    im = Image.new("L", (w * SSM, h * SSM), 0)
    d = ImageDraw.Draw(im)
    dibujar(d, lambda p: ((p[0] - x0) * SSM, (p[1] - y0) * SSM))
    im = im.resize((w, h), Image.BOX)
    if desenfoque > 0:
        im = im.filter(ImageFilter.GaussianBlur(desenfoque))
    return sl, np.asarray(im, np.float32) / 255.0


def m_poligono(pts, **kw):
    return mascara(pts, lambda d, T: d.polygon([T(p) for p in pts], fill=255), **kw)


def m_linea(pts, ancho, **kw):
    def dib(d, T):
        q = [T(p) for p in pts]
        d.line(q, fill=255, width=max(1, int(ancho * SSM)), joint="curve")
        r = ancho * SSM / 2
        for e in (q[0], q[-1]):
            d.ellipse([e[0] - r, e[1] - r, e[0] + r, e[1] + r], fill=255)
    return mascara(pts, dib, pad=ancho + 4, **kw)


def elipse_pts(cx, cy, rx, ry, ang=0.0, n=72):
    c, s = math.cos(ang), math.sin(ang)
    return [(cx + rx * math.cos(t) * c - ry * math.sin(t) * s, cy + rx * math.cos(t) * s + ry * math.sin(t) * c)
            for t in np.linspace(0, 2 * math.pi, n, endpoint=False)]


def bezier(p0, p1, p2, p3, n=80):
    t = np.linspace(0, 1, n)[:, None]
    p0, p1, p2, p3 = (np.array(p, np.float32) for p in (p0, p1, p2, p3))
    return ((1 - t) ** 3 * p0 + 3 * (1 - t) ** 2 * t * p1 + 3 * (1 - t) * t ** 2 * p2 + t ** 3 * p3)


def cinta(curva, ancho0, ancho1, punta=True):
    """Polígono de una cinta que se afina a lo largo de la curva (los 'swooshes')."""
    c = np.asarray(curva, np.float32)
    tang = np.gradient(c, axis=0)
    tang /= np.linalg.norm(tang, axis=1, keepdims=True) + 1e-6
    nor = np.stack([-tang[:, 1], tang[:, 0]], 1)
    t = np.linspace(0, 1, len(c))[:, None]
    w = ancho0 * (1 - t) + ancho1 * t
    if punta:
        w = w * np.sin(np.clip(t, 0, 1) * math.pi) ** 0.35
    izq = c + nor * w / 2
    der = c - nor * w / 2
    return [tuple(p) for p in np.concatenate([izq, der[::-1]])]


def espiral(cx, cy, r0, vueltas, ang0=0.0, sentido=1, n=120):
    t = np.linspace(0, 1, n)
    a = ang0 + sentido * t * vueltas * 2 * math.pi
    r = r0 * (1 - t) ** 1.1
    return [(cx + r[i] * math.cos(a[i]), cy + r[i] * math.sin(a[i])) for i in range(n)]


def ruido(escala, semilla, octavas=4):
    rng = np.random.default_rng(semilla)
    total = np.zeros((H, W), np.float32)
    amp, suma = 1.0, 0.0
    for o in range(octavas):
        gw, gh = max(2, int(W / escala * 2 ** o)), max(2, int(H / escala * 2 ** o))
        g = Image.fromarray((rng.random((gh, gw)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)
        total += np.asarray(g, np.float32) / 255 * amp
        suma += amp
        amp *= 0.5
    return total / suma


def guardar(img, nombre, w=None, h=None):
    rgb, a = img[..., :3], img[..., 3:]
    salida = np.concatenate([np.where(a > 1e-5, rgb / np.maximum(a, 1e-5), 0), a], -1)
    im = Image.fromarray((np.clip(salida, 0, 1) * 255 + 0.5).astype(np.uint8))
    if w:
        im = im.resize((w, h), Image.LANCZOS)
    ruta = os.path.join(SALIDA, nombre + ".png")
    im.save(ruta, optimize=True)
    print("  ", nombre)
    return im


# ------------------------------------------------------------------ piezas reutilizables
def burbuja(img, cx, cy, r, tono=0.0, fuerza=1.0):
    sl = region(cx - r - 3, cy - r - 3, cx + r + 3, cy + r + 3)
    if sl is None:
        return
    x, y = X[sl], Y[sl]
    dx, dy = (x - cx) / r, (y - cy) / r
    dist = np.hypot(dx, dy)
    dentro = cubrir((dist - 1) * r)
    borde = np.clip(dist, 0, 1) ** 5
    ang = np.arctan2(dy, dx)
    iris = hsv(tono + 0.5 + 0.18 * np.sin(ang * 2 + dist * 3), 0.35, 1.0)
    pintar(img, sl, iris, dentro * (0.06 + 0.6 * borde) * fuerza)
    pintar(img, sl, (1, 1, 1), cubrir(np.abs(dist - 0.985) * r - 0.6) * 0.75 * fuerza)
    # brillo grande arriba a la izquierda (media luna) y chispa abajo a la derecha
    hx, hy = (x - (cx - r * 0.36)) / (r * 0.42), (y - (cy - r * 0.42)) / (r * 0.26)
    hl = np.clip(1 - np.hypot(hx * np.cos(-0.6) - hy * np.sin(-0.6), hx * np.sin(-0.6) + hy * np.cos(-0.6)), 0, 1)
    pintar(img, sl, (1, 1, 1), suave(0.0, 0.6, hl) * 0.85 * dentro * fuerza)
    sx = np.hypot(x - (cx + r * 0.45), y - (cy + r * 0.5)) / (r * 0.13)
    pintar(img, sl, (1, 1, 1), suave(1.0, 0.0, sx) * 0.7 * dentro * fuerza)


def mariposa(img, cx, cy, tam, ang, colores, vidrio=True):
    """Mariposa: dos alas de arriba grandes, dos abajo chicas, cuerpo y antenas."""
    c_arriba, c_abajo, c_borde = colores
    s, cs = math.sin(ang), math.cos(ang)

    def P(px, py):
        return (cx + (px * cs - py * s) * tam, cy + (px * s + py * cs) * tam)

    for lado in (-1, 1):
        for (ex, ey, rx, ry, rot, col) in ((0.55, -0.42, 0.62, 0.42, -0.55, c_arriba), (0.42, 0.38, 0.40, 0.30, 0.6, c_abajo)):
            pc = P(lado * ex, ey)
            pts = elipse_pts(pc[0], pc[1], rx * tam, ry * tam, ang + lado * rot)
            sl, m = m_poligono(pts)
            if sl is None:
                continue
            x, y = X[sl], Y[sl]
            t = np.clip(np.hypot(x - cx, y - cy) / (tam * 1.1), 0, 1)
            colr = mezcla(col, (1, 1, 1), (1 - t) * 0.45 if vidrio else 0)
            pintar(img, sl, colr, m * (0.82 if vidrio else 0.92))
            borde = np.clip(m * (1 - m) * 4, 0, 1)
            pintar(img, sl, c_borde, borde * 0.8)
            if vidrio:   # reflejo
                hp = P(lado * (ex - 0.12), ey - 0.12)
                sl2, m2 = m_poligono(elipse_pts(hp[0], hp[1], rx * tam * 0.45, ry * tam * 0.28, ang + lado * rot))
                if sl2 is not None:
                    pintar(img, sl2, (1, 1, 1), m2 * 0.6)
    cuerpo = [P(0, -0.42), P(0, 0.55)]
    sl, m = m_linea(cuerpo, tam * 0.13)
    if sl is not None:
        pintar(img, sl, c_borde, m)
    for lado in (-1, 1):
        ant = [P(0, -0.42), P(lado * 0.18, -0.8), P(lado * 0.32, -0.98)]
        sl, m = m_linea(ant, max(1.5, tam * 0.03))
        if sl is not None:
            pintar(img, sl, c_borde, m * 0.9)


def estrella_pts(cx, cy, r_ext, r_int, puntas=5, ang=-math.pi / 2):
    pts = []
    for i in range(puntas * 2):
        r = r_ext if i % 2 == 0 else r_int
        a = ang + i * math.pi / puntas
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def destello(img, cx, cy, r, color=(1, 1, 1), fuerza=1.0):
    """Destello de 4 puntas con halo."""
    sl = region(cx - r, cy - r, cx + r, cy + r)
    if sl is None:
        return
    x, y = np.abs(X[sl] - cx) / r, np.abs(Y[sl] - cy) / r
    rayos = np.clip(1 - (x * 12 * y + x * 0.9 + y * 0.9) * 0 - (np.minimum(x, y) * 14 + np.maximum(x, y) * 0.95), 0, 1)
    halo = np.clip(1 - np.hypot(x, y) * 2.2, 0, 1) ** 2
    pintar(img, sl, color, np.clip(rayos + halo * 0.8, 0, 1) * fuerza)


def liquido(img, nivel, amp, color_sup, color_fondo, alfa_sup, alfa_fondo, semilla, espuma=(1, 1, 1)):
    """Agua/líquido en el borde de abajo con olas, espuma y reflejos."""
    rng = np.random.default_rng(semilla)
    f = [rng.uniform(0, 6.28) for _ in range(3)]
    sup = nivel + amp * np.sin(X[0] / 260 + f[0]) + amp * 0.45 * np.sin(X[0] / 97 + f[1]) + amp * 0.2 * np.sin(X[0] / 41 + f[2])
    d = Y - sup[None, :]
    prof = np.clip(d / (H - nivel + amp), 0, 1)
    dentro = cubrir(-d)
    pintar(img, TODO, mezcla(color_sup, color_fondo, prof), dentro * (alfa_sup + (alfa_fondo - alfa_sup) * prof))
    caust = (np.sin(X / 23 + np.sin(Y / 17) * 2) * np.sin(Y / 19 + np.sin(X / 31) * 2))
    pintar(img, TODO, espuma, dentro * suave(0.55, 0.95, caust) * 0.16 * (1 - prof))
    pintar(img, TODO, espuma, cubrir(np.abs(d - 1) - 2.2) * 0.95)
    pintar(img, TODO, espuma, cubrir(np.abs(d - 12) - 1.2) * 0.35 * dentro)
    return sup


def gota(img, gx, gy, r, ang, color, brillo, alfa=0.9):
    """Gota con forma de lágrima: la punta mira hacia 'ang' (de donde viene)."""
    pts = []
    for t in np.linspace(0, 2 * math.pi, 48, endpoint=False):
        k = max(0.0, math.cos(t))                  # estira el lado de la punta
        rr = r * (1 + 1.6 * k ** 6)
        pts.append((gx + rr * math.cos(t + ang), gy + rr * math.sin(t + ang)))
    sl, m = m_poligono(pts)
    if sl is not None:
        pintar(img, sl, color, m * alfa)
        pintar(img, sl, brillo, cubrir(np.hypot(X[sl] - (gx - r * 0.35), Y[sl] - (gy - r * 0.35)) - r * 0.32, 1.5) * 0.9)


def salpicadura(img, x0, base, lado, alto, color, color2, semilla):
    """Salpicadura grande: lenguas anchas de líquido que suben y se curvan hacia afuera, con gotas redondas."""
    rng = np.random.default_rng(semilla)
    for k in range(5):
        h = alto * rng.uniform(0.45, 1.0)
        sx = x0 + lado * rng.uniform(-40, 160)
        abre = lado * rng.uniform(40, 200)
        curva = bezier((sx, base + 30), (sx + abre * 0.05, base - h * 0.55), (sx + abre * 0.55, base - h * 0.95), (sx + abre, base - h * 0.88))
        ancho = rng.uniform(70, 110)
        sl, m = m_poligono(cinta(curva, ancho, 10, punta=False))
        if sl is not None:
            pintar(img, sl, mezcla(color, color2, suave(base, base - h, Y[sl]) * 0.6), m * 0.95)
            pintar(img, sl, (0.45, 0.0, 0.02), np.clip(m * (1 - m) * 4, 0, 1) * 0.5)
        sl, m = m_poligono(cinta(curva + np.array([-lado * ancho * 0.18, 0], np.float32), ancho * 0.18, 2, punta=True))
        if sl is not None:
            pintar(img, sl, (1, 0.8, 0.8), m * 0.55)
        pc = curva[-1]
        for j in range(4):
            dist = rng.uniform(20, 60) * (j + 1) * 0.55
            gx = pc[0] + np.sign(abre) * dist * rng.uniform(0.5, 1.0)
            gy = pc[1] - dist * rng.uniform(0.2, 0.8)
            r = rng.uniform(6, 15) * (1 - j * 0.15)
            sl, m = m_poligono(elipse_pts(gx, gy, r, r))
            if sl is not None:
                pintar(img, sl, color, m)
                pintar(img, sl, (1, 0.8, 0.8), cubrir(np.hypot(X[sl] - (gx - r * 0.35), Y[sl] - (gy - r * 0.35)) - r * 0.3, 1.2))


def nubes_humo(img, semilla):
    """Nubes de humo negro (muchos círculos unidos) arriba, con borde iluminado de naranja."""
    rng = np.random.default_rng(semilla)
    pts, circulos = [(0, 0), (W, 420)], []
    for i in range(90):
        x = rng.uniform(-60, W + 60)
        borde = 120 + 170 * math.exp(-(x / 330) ** 2) + 190 * math.exp(-((x - W) / 360) ** 2) + 40 * math.sin(x / 150)
        y = rng.uniform(-80, borde - 30)
        r = rng.uniform(45, 115)
        circulos.append((x, y, r))
    sl, m = mascara(pts, lambda d, T: [d.ellipse([T((x - r, y - r))[0], T((x - r, y - r))[1], T((x + r, y + r))[0], T((x + r, y + r))[1]], fill=255) for (x, y, r) in circulos], desenfoque=1.5)
    glow = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(26)), np.float32) / 255
    n = ruido(120, semilla, 4)[sl]
    pintar(img, sl, (1.0, 0.42, 0.06), np.clip(glow - m, 0, 1) * 0.9)
    pintar(img, sl, mezcla((0.02, 0.015, 0.015), (0.22, 0.12, 0.06), suave(0.45, 0.8, n)), m)
    borde_m = np.clip(m - np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(9)), np.float32) / 255, 0, 1)
    pintar(img, sl, (0.45, 0.20, 0.08), borde_m * 0.6)


def gotas(img, cx, base, n, alto, ancho, semilla, color=(1, 1, 1), brillo=(1, 1, 1), alfa=0.9):
    """Salpicadura: corona de gotas que saltan desde la superficie."""
    rng = np.random.default_rng(semilla)
    for i in range(n):
        a = math.pi * (0.15 + 0.7 * i / max(1, n - 1)) + rng.uniform(-0.12, 0.12)
        dist = rng.uniform(0.5, 1.0)
        gx = cx - math.cos(a) * ancho * dist
        gy = base - math.sin(a) * alto * dist
        r = rng.uniform(4, 11) * (1.2 - dist * 0.4)
        gota(img, gx, gy, r, math.atan2(math.sin(a), math.cos(a)), color, brillo, alfa)


# ================================================================== marcos
def marco_vidrio():
    img = nuevo()
    a, b, n = W / 2 - 74, H / 2 - 74, 5.0
    f = (np.abs(X - W / 2) / a) ** n + (np.abs(Y - H / 2) / b) ** n
    s = (f ** (1 / n) - 1) * b                                  # >0 fuera del hueco (en el bisel)
    bisel = np.clip(0.5 + s, 0, 1)
    v = Y / H
    base = mezcla((1.0, 1.0, 1.0), (0.80, 0.93, 1.0), v)
    pintar(img, TODO, base, bisel * (0.90 - 0.08 * v))
    ang = np.arctan2(Y - H / 2, X - W / 2)
    peso = 0.55 + 0.45 * np.clip(-np.sin(ang) * 0.8 + np.cos(ang) * 0.35, -1, 1)     # más fuerte arriba y a la derecha
    pintar(img, TODO, (0.55, 0.85, 1.0), bisel * np.exp(-np.maximum(s, 0) / 90) * 0.45)
    pintar(img, TODO, (0.25, 0.62, 1.0), bisel * np.exp(-np.maximum(s, 0) / 48) * 0.75 * peso)
    pintar(img, TODO, (0.06, 0.28, 0.95), bisel * np.exp(-np.maximum(s, 0) / 22) * 1.0 * peso)
    # brillo de vidrio arriba y luz suave abajo
    pintar(img, TODO, (1, 1, 1), bisel * suave(46, 4, Y) * 0.85)
    pintar(img, TODO, (1, 1, 1), bisel * suave(H - 60, H - 6, Y) * 0.55)
    pintar(img, TODO, (1, 1, 1), bisel * suave(40, 4, X) * 0.5 + bisel * suave(W - 40, W - 4, X) * 0.4)
    pintar(img, TODO, (0.04, 0.16, 0.45), cubrir(np.abs(s - 0.6) - 0.9) * 0.85)
    pintar(img, TODO, (0.2, 0.45, 0.85), cubrir(np.minimum.reduce([X, Y, W - X, H - Y]) - 1.5) * 0.5)
    # reflejo curvo arriba a la izquierda
    sl, m = m_poligono(cinta(bezier((60, 190), (70, 70), (180, 40), (420, 36)), 14, 6), desenfoque=1.5)
    pintar(img, sl, (1, 1, 1), m * 0.75)
    destello(img, 1790, 46, 46, fuerza=0.9)
    return img


def marco_burbujas():
    img = nuevo()
    borde = np.minimum.reduce([X, Y, W - X, H - Y])
    pintar(img, TODO, mezcla((0.75, 0.97, 1.0), (0.35, 0.80, 0.98), Y / H), suave(26, 6, borde) * 0.65)
    pintar(img, TODO, (1, 1, 1), cubrir(np.abs(borde - 22) - 1.4) * 0.85)
    # agua abajo
    sup = liquido(img, H - 140, 14, (0.55, 0.95, 1.0), (0.0, 0.42, 0.85), 0.72, 0.92, 4)
    gotas(img, 300, H - 150, 9, 120, 110, 1, color=(0.75, 0.97, 1.0))
    gotas(img, W - 420, H - 145, 8, 100, 95, 2, color=(0.75, 0.97, 1.0))
    # burbujas por los lados, más grandes en las esquinas
    rng = np.random.default_rng(48)
    for i in range(70):
        lado = rng.choice([0, 1])
        x = rng.uniform(20, 240) if lado == 0 else W - rng.uniform(20, 240)
        y = rng.uniform(40, H - 120)
        r = rng.uniform(8, 34) * (1.0 + 0.6 * (abs(x - W / 2) / (W / 2)))
        burbuja(img, x, y, r, tono=rng.uniform(0, 1), fuerza=rng.uniform(0.7, 1.0))
    for (x, y, r) in ((120, 120, 92), (300, 70, 46), (W - 150, 150, 104), (W - 330, 80, 40), (W - 110, H - 320, 70),
                      (110, H - 330, 62), (640, H - 120, 26), (1320, H - 110, 30), (980, H - 70, 18)):
        burbuja(img, x, y, r, tono=rng.uniform(0, 1))
    # burbujitas dentro del agua
    for i in range(40):
        x = rng.uniform(30, W - 30)
        y = rng.uniform(H - 110, H - 15)
        burbuja(img, x, y, rng.uniform(3, 10), fuerza=0.8)
    mariposa(img, 330, 230, 58, -0.35, ((0.20, 0.55, 1.0), (0.35, 0.80, 1.0), (0.05, 0.20, 0.55)))
    mariposa(img, W - 270, H - 260, 72, 0.3, ((0.15, 0.50, 0.98), (0.40, 0.85, 1.0), (0.04, 0.18, 0.50)))
    destello(img, 214, 80, 40)
    destello(img, W - 225, 230, 34)
    return img


def marco_aurora():
    img = nuevo()
    d = caja_redondeada(X, Y, W / 2, H / 2, W - 120, H - 120, 70)
    ang = np.arctan2(Y - H / 2, (X - W / 2) * H / W)
    tono = 0.48 + 0.22 * np.sin(ang * 1.0 + 0.6) + 0.08 * np.sin(ang * 3)
    col = hsv(tono, 0.55, 1.0)
    pintar(img, TODO, col, suave(-60, 70, d) * 0.88)
    pintar(img, TODO, hsv(tono + 0.12, 0.35, 1.0), suave(20, 60, d) * 0.5)
    # cintas de luz (swooshes) cruzando las esquinas
    for (p, w0, w1, a) in (((-60, 300), 70, 10, 0.5), ((-40, 380), 40, 6, 0.35), ((W + 40, H - 340), 80, 12, 0.45),
                           ((W + 60, H - 250), 36, 6, 0.35)):
        if p[0] < 0:
            curva = bezier(p, (250, p[1] - 120), (420, 40), (760, -30))
        else:
            curva = bezier(p, (W - 260, p[1] + 110), (W - 480, H - 30), (W - 820, H + 30))
        sl, m = m_poligono(cinta(curva, w0, w1), desenfoque=2.5)
        if sl is not None:
            pintar(img, sl, (1, 1, 1), m * a)
    # bokeh y destellos
    rng = np.random.default_rng(9)
    for i in range(55):
        lado = rng.integers(4)
        x = rng.uniform(0, W) if lado < 2 else (rng.uniform(0, 110) if lado == 2 else W - rng.uniform(0, 110))
        y = (rng.uniform(0, 100) if lado == 0 else H - rng.uniform(0, 100)) if lado < 2 else rng.uniform(0, H)
        r = rng.uniform(6, 26)
        sl = region(x - r - 2, y - r - 2, x + r + 2, y + r + 2)
        if sl is None:
            continue
        dist = np.hypot(X[sl] - x, Y[sl] - y)
        pintar(img, sl, (1, 1, 1), cubrir(dist - r, 2.5) * rng.uniform(0.12, 0.35))
        pintar(img, sl, (1, 1, 1), cubrir(np.abs(dist - r) - 0.8) * 0.3)
    for (x, y, r) in ((150, 120, 70), (W - 130, 90, 50), (W - 210, H - 120, 80), (230, H - 90, 46), (960, 40, 34)):
        destello(img, x, y, r)
    pintar(img, TODO, (1, 1, 1), cubrir(np.abs(caja_redondeada(X, Y, W / 2, H / 2, W - 92, H - 92, 56)) - 1.6) * 0.85)
    return img


def marco_primavera():
    img = nuevo()
    # resplandor blanco en las esquinas de abajo-izquierda y arriba-derecha
    r1 = np.hypot(X / 1.3, (H - Y)) / 620
    r2 = np.hypot((W - X) / 1.3, Y) / 430
    pintar(img, TODO, (1.0, 1.0, 0.97), suave(1.0, 0.25, r1) * 0.85)
    pintar(img, TODO, (1.0, 1.0, 0.97), suave(1.0, 0.25, r2) * 0.7)
    borde = np.minimum.reduce([X, Y, W - X, H - Y])
    pintar(img, TODO, (0.93, 1.0, 0.85), suave(18, 2, borde) * 0.8)
    # anillos finos verdes
    for (cx, cy, rs) in ((560, H - 70, (40, 62, 84)), (1500, H - 40, (30, 50)), (W - 170, 290, (26, 42))):
        for r in rs:
            sl = region(cx - r - 3, cy - r - 3, cx + r + 3, cy + r + 3)
            pintar(img, sl, (0.62, 0.85, 0.35), cubrir(np.abs(np.hypot(X[sl] - cx, Y[sl] - cy) - r) - 1.0) * 0.55)
    # cintas verdes desde la esquina de abajo a la izquierda
    cintas = [
        (bezier((-30, H - 40), (300, H - 150), (700, H - 10), (1150, H - 70)), 46, 4, (0.55, 0.85, 0.15), (0.80, 0.97, 0.35)),
        (bezier((-30, H - 10), (380, H - 80), (900, H + 20), (1500, H - 20)), 30, 3, (0.40, 0.75, 0.12), (0.70, 0.92, 0.30)),
        (bezier((20, H + 20), (60, H - 400), (10, H - 600), (90, H - 760)), 40, 3, (0.50, 0.82, 0.18), (0.82, 0.98, 0.45)),
        (bezier((-20, H - 120), (150, H - 380), (40, H - 520), (200, H - 640)), 22, 2, (0.35, 0.70, 0.10), (0.65, 0.90, 0.25)),
        (bezier((W + 30, 60), (W - 200, 140), (W - 380, 20), (W - 640, 60)), 28, 3, (0.55, 0.85, 0.20), (0.82, 0.98, 0.40)),
        (bezier((W + 20, 10), (W - 80, 200), (W - 30, 320), (W - 110, 460)), 24, 2, (0.45, 0.78, 0.15), (0.75, 0.95, 0.35)),
    ]
    cintas += [
        (bezier((-40, H - 70), (260, H - 260), (520, H - 150), (820, H - 260)), 34, 3, (0.48, 0.80, 0.15), (0.85, 0.98, 0.45)),
        (bezier((60, H + 10), (200, H - 230), (120, H - 420), (330, H - 520)), 26, 2, (0.42, 0.76, 0.14), (0.78, 0.96, 0.38)),
        (bezier((W + 30, 150), (W - 140, 120), (W - 260, 220), (W - 470, 170)), 22, 2, (0.50, 0.82, 0.18), (0.80, 0.97, 0.40)),
    ]
    for curva, w0, w1, c0, c1 in cintas:
        w0 *= 1.5
        sl, m = m_poligono(cinta(curva, w0, w1))
        if sl is None:
            continue
        t = suave(0, 1, (X[sl] - sl[1].start) / max(1, sl[1].stop - sl[1].start))
        pintar(img, sl, mezcla(c0, c1, t), m * 0.92)
        sl2, m2 = m_poligono(cinta(curva + np.array([0, -w0 * 0.18], np.float32), w0 * 0.35, 1))
        if sl2 is not None:
            pintar(img, sl2, (1, 1, 0.9), m2 * 0.45)
    # enredaderas rosadas con remolino al final
    for (p0, p1, p2, p3, giro) in (((40, H - 300), (90, H - 520), (220, H - 600), (330, H - 760), 1),
                                    ((150, H - 200), (330, H - 380), (420, H - 330), (560, H - 470), -1),
                                    ((W - 60, 330), (W - 200, 250), (W - 260, 330), (W - 380, 240), 1)):
        curva = list(map(tuple, bezier(p0, p1, p2, p3)))
        dx, dy = p3[0] - p2[0], p3[1] - p2[1]
        a0 = math.atan2(dy, dx) - giro * math.pi / 2
        cx = p3[0] - math.cos(a0) * 26; cy = p3[1] - math.sin(a0) * 26
        curva += espiral(cx, cy, 26, 1.2, a0, giro)[1:]
        sl, m = m_poligono(cinta(np.array(curva), 9, 2, punta=False))
        if sl is not None:
            pintar(img, sl, (0.95, 0.42, 0.62), m * 0.9)
    # dientes de león
    for (cx, cy, r) in ((90, H - 860, 48), (W - 120, 520, 44), (780, H - 150, 30)):
        tallo = [(cx, cy + r * 0.2), (cx + 8, cy + r * 2.4)]
        sl, m = m_linea(tallo, 2.5)
        pintar(img, sl, (0.55, 0.80, 0.30), m * 0.8)
        for k in range(26):
            a = k / 26 * 2 * math.pi
            fin = (cx + math.cos(a) * r, cy + math.sin(a) * r)
            sl, m = m_linea([(cx, cy), fin], 1.6)
            pintar(img, sl, (0.62, 0.86, 0.35), m * 0.75)
            sl, m = m_poligono(elipse_pts(fin[0], fin[1], 4, 4))
            pintar(img, sl, (0.62, 0.86, 0.35), m * 0.85)
        sl, m = m_poligono(elipse_pts(cx, cy, 6, 6))
        pintar(img, sl, (0.55, 0.80, 0.30), m)
    # tulipán rosado en la esquina con hojas y gotitas
    for (curva, w0, col) in ((bezier((40, H + 20), (80, H - 120), (190, H - 160), (300, H - 140)), 64, (0.30, 0.68, 0.12)),
                             (bezier((0, H - 30), (40, H - 200), (-10, H - 300), (60, H - 380)), 54, (0.40, 0.76, 0.15))):
        sl, m = m_poligono(cinta(curva, w0, 2))
        t = suave(0, 1, (H - Y[sl]) / 380)
        pintar(img, sl, mezcla(col, (0.75, 0.95, 0.35), t), m)
    cx, cy = 120, H - 190
    for (dx, rx, ry, rot, c0, c1) in ((-46, 58, 104, -0.32, (0.86, 0.20, 0.42), (1.0, 0.62, 0.72)),
                                      (46, 58, 104, 0.32, (0.86, 0.20, 0.42), (1.0, 0.62, 0.72)),
                                      (0, 62, 118, 0.0, (0.95, 0.32, 0.52), (1.0, 0.78, 0.84))):
        sl, m = m_poligono(elipse_pts(cx + dx, cy - 70, rx, ry, rot))
        t = suave(cy + 30, cy - 170, Y[sl])
        pintar(img, sl, mezcla(c0, c1, t), m)
        pintar(img, sl, (0.6, 0.08, 0.25), np.clip(m * (1 - m) * 4, 0, 1) * 0.5)
    sl, m = m_poligono(elipse_pts(cx - 14, cy - 140, 14, 46, 0.25), desenfoque=2)
    pintar(img, sl, (1, 1, 1), m * 0.7)
    for (gx, gy, r) in ((cx + 22, cy - 40, 9), (cx - 50, cy - 20, 6), (cx + 10, cy - 120, 7)):
        sl, m = m_poligono(elipse_pts(gx, gy, r, r))
        pintar(img, sl, (1, 0.85, 0.9), m * 0.55)
        pintar(img, sl, (1, 1, 1), cubrir(np.hypot(X[sl] - (gx - r * 0.3), Y[sl] - (gy - r * 0.3)) - r * 0.35, 1.2))
    # mariposas pastel
    for (x, y, t, a, c) in ((420, 120, 30, -0.3, (1.0, 0.92, 0.45)), (560, 260, 22, 0.4, (1.0, 0.66, 0.78)),
                            (W - 430, 190, 34, 0.25, (1.0, 0.92, 0.45)), (W - 260, 420, 26, -0.4, (1.0, 0.66, 0.78)),
                            (W - 520, H - 140, 24, 0.2, (0.70, 0.95, 0.55)), (300, H - 420, 20, -0.2, (0.70, 0.95, 0.55)),
                            (680, 90, 18, 0.3, (1.0, 0.66, 0.78)), (W - 150, 640, 22, -0.3, (1.0, 0.92, 0.45)),
                            (900, H - 90, 20, 0.1, (1.0, 0.92, 0.45))):
        mariposa(img, x, y, t, a, (c, tuple(min(1, v + 0.12) for v in c), tuple(v * 0.75 for v in c)), vidrio=False)
    return img


def marco_vector():
    img = nuevo()
    r1 = np.hypot(W - X, H - Y) / 640
    r2 = np.hypot(X, Y) / 520
    fondo = mezcla((0.0, 0.08, 0.22), (0.10, 0.55, 0.95), np.clip(Y / H, 0, 1))
    pintar(img, TODO, fondo, suave(1.0, 0.45, r1) * 0.92)
    pintar(img, TODO, mezcla((0.02, 0.06, 0.18), (0.15, 0.60, 0.95), 1 - np.clip(Y / H, 0, 1)), suave(1.0, 0.45, r2) * 0.9)
    borde = np.minimum.reduce([X, Y, W - X, H - Y])
    pintar(img, TODO, (0.05, 0.35, 0.85), suave(16, 3, borde) * 0.9)
    # semitono
    paso = 22
    cx, cy = (X // paso + 0.5) * paso, (Y // paso + 0.5) * paso
    rad = np.clip((1 - np.hypot(X - 420, Y - (H - 80)) / 380), 0, 1) * paso * 0.42
    pintar(img, TODO, (0.45, 0.85, 1.0), cubrir(np.hypot(X - cx, Y - cy) - rad) * 0.7)
    rad2 = np.clip((1 - np.hypot(X - (W - 520), Y - 70) / 320), 0, 1) * paso * 0.42
    pintar(img, TODO, (0.45, 0.85, 1.0), cubrir(np.hypot(X - cx, Y - cy) - rad2) * 0.7)
    # rayas diagonales arriba a la izquierda
    diag = (X + Y)
    for (a, b, col) in ((0, 34, (0.10, 0.45, 0.95)), (48, 72, (0.95, 0.98, 1.0)), (86, 112, (0.45, 0.80, 1.0))):
        pintar(img, TODO, col, cubrir(np.maximum(a - diag, diag - b)) * 0.95)
    # dianas
    rng = np.random.default_rng(5)
    colores = [(0.02, 0.05, 0.12), (1, 1, 1), (0.15, 0.60, 1.0), (1, 1, 1), (0.55, 0.85, 1.0)]
    for (x, y, r) in ((W - 170, H - 150, 150), (W - 400, H - 60, 92), (W - 80, H - 420, 84), (W - 330, H - 300, 54),
                      (W - 590, H - 40, 46), (130, 140, 96), (330, 60, 52), (70, 360, 44), (W - 120, 120, 58)):
        sl = region(x - r - 2, y - r - 2, x + r + 2, y + r + 2)
        dist = np.hypot(X[sl] - x, Y[sl] - y)
        anillos = int(rng.integers(3, 6))
        for k in range(anillos):
            rr = r * (1 - k / anillos)
            pintar(img, sl, colores[(k + int(x)) % len(colores)], cubrir(dist - rr))
    # estrellas
    for (x, y, r, relleno, contorno) in ((470, 170, 70, (1, 1, 1), (0.02, 0.05, 0.12)), (W - 700, 110, 54, (0.02, 0.05, 0.12), (1, 1, 1)),
                                         (260, H - 200, 60, (0.15, 0.6, 1.0), (0.02, 0.05, 0.12)), (W - 760, H - 120, 40, (1, 1, 1), (0.02, 0.05, 0.12)),
                                         (110, H - 520, 36, (0.02, 0.05, 0.12), (1, 1, 1)), (W - 60, 330, 30, (1, 1, 1), (0.15, 0.6, 1.0))):
        ang = rng.uniform(-0.3, 0.3) - math.pi / 2
        sl, m = m_poligono(estrella_pts(x, y, r + 7, (r + 7) * 0.45, ang=ang))
        pintar(img, sl, contorno, m)
        sl, m = m_poligono(estrella_pts(x, y, r, r * 0.45, ang=ang))
        pintar(img, sl, relleno, m)
    # espirales con ramitas
    for (cx, cy, r, g) in ((620, H - 130, 60, 1), (W - 980, 60, 46, -1), (180, 560, 40, 1)):
        pts = espiral(cx, cy, r, 2.2, 0.0, g)
        sl, m = m_linea(pts, 3)
        pintar(img, sl, (1, 1, 1), m * 0.9)
        for k in range(5):
            p = pts[10 + k * 14]
            sl, m = m_poligono(elipse_pts(p[0] + 10 * g, p[1] - 8, 8, 4, 0.6 * g))
            pintar(img, sl, (1, 1, 1), m * 0.9)
    # puntitos de spray
    for i in range(320):
        lado = rng.integers(2)
        x = rng.normal(W - 260, 220) if lado else rng.normal(240, 200)
        y = rng.normal(H - 160, 160) if lado else rng.normal(150, 130)
        r = rng.uniform(1, 4.5)
        sl = region(x - r - 1, y - r - 1, x + r + 1, y + r + 1)
        if sl is None:
            continue
        pintar(img, sl, (0.75, 0.95, 1.0) if rng.random() < 0.7 else (1, 1, 1), cubrir(np.hypot(X[sl] - x, Y[sl] - y) - r) * 0.8)
    return img


def murcielago(img, cx, cy, tam, ang=0.0):
    c, s = math.cos(ang), math.sin(ang)

    def P(px, py):
        return (cx + (px * c - py * s) * tam, cy + (px * s + py * c) * tam)

    pts = [P(0, -0.25), P(0.12, -0.42), P(0.2, -0.2), P(0.55, -0.45), P(1.0, -0.3), P(1.25, 0.0), P(1.05, 0.02),
           P(0.92, 0.18), P(0.75, 0.05), P(0.6, 0.25), P(0.42, 0.1), P(0.25, 0.32), P(0, 0.42), P(-0.25, 0.32),
           P(-0.42, 0.1), P(-0.6, 0.25), P(-0.75, 0.05), P(-0.92, 0.18), P(-1.05, 0.02), P(-1.25, 0.0), P(-1.0, -0.3),
           P(-0.55, -0.45), P(-0.2, -0.2), P(-0.12, -0.42)]
    sl, m = m_poligono(pts)
    if sl is not None:
        pintar(img, sl, (0.05, 0.02, 0.03), m)


def marco_evil():
    img = nuevo()
    borde = np.minimum.reduce([X, Y, W - X, H - Y])
    pintar(img, TODO, (0.35, 0.0, 0.02), suave(170, 0, borde) * 0.8)
    # humo negro arriba (y bajando por las esquinas)
    nubes_humo(img, 66)
    # murciélagos
    for (x, y, t, a) in ((260, 140, 70, -0.15), (430, 240, 38, 0.2), (150, 300, 30, 0.1), (560, 150, 24, -0.2),
                         (W - 640, 210, 30, 0.15), (W - 520, 290, 22, -0.1), (W - 380, 330, 26, 0.25), (700, 300, 18, 0.0)):
        murcielago(img, x, y, t, a)
    # cometa de fuego arriba a la derecha
    curva = bezier((W - 120, 40), (W - 300, 120), (W - 480, 200), (W - 620, 300))
    sl, m = m_poligono(cinta(curva[::-1], 46, 4, punta=False), desenfoque=6)
    pintar(img, sl, (1.0, 0.45, 0.05), m * 0.65)
    sl, m = m_poligono(cinta(curva[::-1], 22, 2, punta=False), desenfoque=2)
    pintar(img, sl, (1.0, 0.85, 0.45), m * 0.9)
    sl, m = m_poligono(elipse_pts(W - 620, 300, 26, 22, 0.6), desenfoque=8)
    pintar(img, sl, (1.0, 0.55, 0.1), m)
    sl, m = m_poligono(elipse_pts(W - 620, 300, 14, 12, 0.6), desenfoque=2)
    pintar(img, sl, (1.0, 0.95, 0.75), m)
    # líquido rojo abajo con salpicaduras
    liquido(img, H - 150, 16, (0.95, 0.15, 0.12), (0.45, 0.0, 0.02), 0.85, 0.96, 13, espuma=(1.0, 0.62, 0.62))
    gotas(img, 260, H - 160, 10, 150, 120, 3, color=(0.90, 0.10, 0.10), brillo=(1, 0.7, 0.7))
    gotas(img, W - 300, H - 160, 9, 130, 110, 4, color=(0.90, 0.10, 0.10), brillo=(1, 0.7, 0.7))
    salpicadura(img, 140, H - 150, 1, 330, (0.88, 0.08, 0.08), (1.0, 0.55, 0.55), 21)
    salpicadura(img, W - 140, H - 150, -1, 360, (0.88, 0.08, 0.08), (1.0, 0.55, 0.55), 22)
    # brasas
    rng = np.random.default_rng(13)
    for i in range(70):
        x = rng.uniform(0, W)
        y = rng.choice([rng.uniform(H - 320, H - 150), rng.uniform(150, 420)])
        if 380 < x < W - 380 and 260 < y < H - 260:
            continue
        r = rng.uniform(2, 6)
        sl = region(x - r * 5, y - r * 5, x + r * 5, y + r * 5)
        if sl is None:
            continue
        d = np.hypot(X[sl] - x, Y[sl] - y)
        pintar(img, sl, (1.0, 0.45, 0.05), np.exp(-d / (r * 1.4)) * 0.6)
        pintar(img, sl, (1.0, 0.9, 0.5), cubrir(d - r * 0.6))
    return img


def muestra():
    w, h = 384, 216
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    cielo = mezcla((0.18, 0.55, 0.98), (0.75, 0.93, 1.0), yy / h)
    img = np.concatenate([cielo, np.ones((h, w, 1), np.float32)], -1)

    def sobre(color, a):
        a = np.clip(a, 0, 1)[..., None]
        img[..., :3] = np.asarray(color, np.float32) * a + img[..., :3] * (1 - a)

    sobre((1.0, 0.98, 0.85), np.clip(1 - np.hypot(xx - 300, yy - 50) / 26, 0, 1) * 1.5)
    for (cx, cy, rx, ry) in ((90, 60, 60, 18), (130, 50, 40, 22), (250, 90, 50, 14), (280, 82, 30, 16)):
        sobre((1, 1, 1), np.clip(1 - np.hypot((xx - cx) / rx, (yy - cy) / ry), 0, 1) * 2)
    colina = 150 + 18 * np.sin(xx / 60) + 10 * np.sin(xx / 23)
    sobre((0.35, 0.78, 0.18), np.clip(yy - colina, 0, 1))
    sobre((0.55, 0.90, 0.25), np.clip(yy - colina, 0, 1) * np.clip(1 - (yy - colina) / 30, 0, 1) * 0.7)
    colina2 = 185 + 10 * np.sin(xx / 40 + 2)
    sobre((0.25, 0.62, 0.12), np.clip(yy - colina2, 0, 1))
    im = Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8))
    im.save(os.path.join(SALIDA, "T_Marco_Muestra.png"))
    print("   T_Marco_Muestra")
    return im


if __name__ == "__main__":
    print("Marcos del modo cámara ->", SALIDA)
    fondo = muestra()
    hechos = []
    for nombre, fn in (("T_Marco_Vidrio", marco_vidrio), ("T_Marco_Burbujas", marco_burbujas), ("T_Marco_Aurora", marco_aurora),
                       ("T_Marco_Primavera", marco_primavera), ("T_Marco_Vector", marco_vector), ("T_Marco_Evil", marco_evil)):
        if len(sys.argv) > 2 and "--solo" in sys.argv and sys.argv[sys.argv.index("--solo") + 1] not in nombre:
            continue
        hechos.append((nombre, guardar(fn(), nombre)))
    if PREVIEW:
        os.makedirs(PREVIEW, exist_ok=True)
        grande = fondo.resize((W, H), Image.BICUBIC)
        for nombre, im in hechos:
            v = grande.copy()
            v.alpha_composite(im)
            v.convert("RGB").resize((960, 540), Image.LANCZOS).save(os.path.join(PREVIEW, nombre + ".jpg"), quality=90)

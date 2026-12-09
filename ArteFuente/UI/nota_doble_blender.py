# Nota doble con barra (como el ícono de iTunes) dibujada con el MISMO estilo que T_EmoteNota:
# azul saturado con relieve (más claro al centro, más oscuro abajo y en el borde), brillos blancos en las cabezas,
# brillo claro en el lado izquierdo de las plicas y la barra, y un halo celeste muy tenue alrededor.
import bpy, sys, os, numpy as np
argv = sys.argv[sys.argv.index("--") + 1:]
OUT, REF, PREV = argv[0], argv[1], argv[2]
N = 256
ys, xs = np.mgrid[0:N, 0:N].astype(np.float32) + 0.5      # y hacia abajo

def elipse(cx, cy, rx, ry, ang):
    c, s = np.cos(ang), np.sin(ang)
    x = (xs - cx) * c + (ys - cy) * s; y = -(xs - cx) * s + (ys - cy) * c
    k = np.hypot(x / rx, y / ry)
    return (k - 1) * min(rx, ry)                              # distancia aproximada (negativa adentro)
def caja(x0, y0, x1, y1):
    cx, cy, bx, by = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
    qx, qy = np.abs(xs - cx) - bx, np.abs(ys - cy) - by
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0)
def barra(p0, p1, grosor):                                    # paralelogramo: borde superior de p0 a p1, hacia abajo
    (x0, y0), (x1, y1) = p0, p1
    t = np.clip((xs - x0) / (x1 - x0), 0, 1)
    ytop = y0 + (y1 - y0) * t
    dy = np.maximum(ytop - ys, ys - (ytop + grosor))
    dx = np.maximum(x0 - xs, xs - x1)
    return np.maximum(dx, dy)

# forma: dos cabezas inclinadas, dos plicas y la barra
ang = np.radians(-22)
cab1 = elipse(84, 196, 40, 29, ang); cab2 = elipse(186, 176, 40, 29, ang)
pl1 = caja(108, 66, 125, 196); pl2 = caja(210, 46, 227, 176)
bar = barra((108, 62), (227, 40), 32)
d = np.minimum.reduce([cab1, cab2, pl1, pl2, bar])
a = np.clip(0.5 - d, 0, 1)

# relieve: más claro hacia adentro (cojín), degradado vertical y borde oscuro
prof = np.clip(-d / 14.0, 0, 1)
base_claro, base, base_osc = np.array([0.42, 0.60, 0.90]), np.array([0.20, 0.46, 0.87]), np.array([0.12, 0.36, 0.80])
col = base_osc[None, None] * (1 - prof[..., None]) + base[None, None] * prof[..., None]
col = col * 0.55 + (base_claro * (prof ** 1.6)[..., None] + base * (1 - prof ** 1.6)[..., None]) * 0.45
vert = (ys / N)[..., None]
col = col * (1.08 - 0.18 * vert)
# brillo claro a la izquierda de las plicas y arriba de la barra
# plicas: franja blanca brillante a la izquierda (como la plica de la nota original), que se desvanece hacia abajo
for (x0, y0, y1) in [(108, 92, 182), (210, 72, 162)]:
    g = np.exp(-((xs - (x0 + 5.5)) / 3.2) ** 2) * np.clip((y1 - ys) / (y1 - y0), 0, 1) * (ys > y0 - 20)
    col = col * (1 - 0.8 * g[..., None]) + np.array([0.88, 0.93, 0.99]) * 0.8 * g[..., None]
# barra: más clara arriba-izquierda y más oscura abajo-derecha (como la bandera original)
t_b = np.clip((xs - 108) / 119.0, 0, 1)
ytop = 62 + (40 - 62) * t_b
dentro_b = np.clip((ys - ytop) / 32.0, 0, 1)
luz_b = (1 - dentro_b) * (1 - 0.6 * t_b) * (bar < 0)
col = col * (1 - 0.35 * luz_b[..., None]) + np.array([0.6, 0.75, 0.95]) * 0.35 * luz_b[..., None]
# brillos blancos en las cabezas (arriba-izquierda), como la nota original
for (cx, cy, cab) in [(70, 185, cab1), (172, 165, cab2)]:
    h = np.clip(1 - np.hypot((xs - cx) / 19, (ys - cy) / 10), 0, 1) ** 0.6
    h *= cab < -3
    col = col * (1 - h[..., None] * 0.95) + np.array([0.92, 0.95, 0.99]) * h[..., None] * 0.95
    # parte de abajo de la cabeza más oscura (volumen)
    sombra = np.clip((ys - cy - 6) / 26.0, 0, 1) * (cab < 0)
    col = col * (1 - 0.25 * sombra[..., None])
col = np.clip(col, 0, 1)

# halo celeste muy tenue alrededor
halo = np.exp(-np.maximum(d, 0) / 3.5) * 0.3 * (d > 0)        # resplandor blanco suave
out = np.zeros((N, N, 4), np.float32)
out[..., :3] = np.where(a[..., None] > 0, col, np.array([0.9, 0.97, 1.0]))
out[..., 3] = np.maximum(a, halo)

def guardar(arr, ruta):
    h, w = arr.shape[:2]
    im = bpy.data.images.new(os.path.basename(ruta), w, h, alpha=True)
    im.pixels.foreach_set(np.ascontiguousarray(arr[::-1]).ravel()); im.filepath_raw = ruta; im.file_format = 'PNG'; im.save()
guardar(out, OUT)

# vista previa: original y nueva lado a lado sobre fondo aqua
ref = bpy.data.images.load(REF); rw, rh = ref.size
r = np.empty(rw * rh * 4, np.float32); ref.pixels.foreach_get(r); r = r.reshape(rh, rw, 4)[::-1]
lienzo = np.ones((N, N * 2, 4), np.float32); lienzo[..., :3] = (0.35, 0.65, 0.85)
for k, im in enumerate([r[:N, :N], out]):
    reg = lienzo[:, k * N:(k + 1) * N]
    reg[..., :3] = reg[..., :3] * (1 - im[..., 3:4]) + im[..., :3] * im[..., 3:4]
guardar(lienzo, PREV)
print("ok")

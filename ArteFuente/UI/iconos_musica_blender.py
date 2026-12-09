# Genera los sprites del reproductor de música (estilo iTunes 2000 + Frutiger Aero) como PNG.
# Íconos: azul profundo con degradado brillante y reflejo blanco abajo (como grabados en vidrio).
import bpy, sys, os
import numpy as np

OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)

def guardar(nombre, rgba):
    h, w = rgba.shape[:2]
    img = bpy.data.images.new(nombre, w, h, alpha=True)
    img.pixels.foreach_set(np.ascontiguousarray(rgba[::-1].astype(np.float32)).ravel())   # Blender: fila 0 abajo
    img.filepath_raw = os.path.join(OUT, nombre + ".png")
    img.file_format = 'PNG'
    img.save()

def malla(n):
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    x = (xs + 0.5) / n * 2 - 1
    y = 1 - (ys + 0.5) / n * 2          # y hacia arriba
    return x, y

# ---------------- primitivas SDF (vectorizadas)
def caja(x, y, cx, cy, bx, by, r=0.0):
    qx = np.abs(x - cx) - bx + r; qy = np.abs(y - cy) - by + r
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
def circulo(x, y, cx, cy, r): return np.hypot(x - cx, y - cy) - r
def segmento(x, y, ax, ay, bx, by, r):
    pax, pay = x - ax, y - ay; bax, bay = bx - ax, by - ay
    h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay), 0, 1)
    return np.hypot(pax - bax * h, pay - bay * h) - r
def triangulo(x, y, p0, p1, p2, r=0.0):
    def lado(ax, ay, bx, by): return (bx - ax) * (y - ay) - (by - ay) * (x - ax)
    d = np.minimum(np.minimum(segmento(x, y, *p0, *p1, 0), segmento(x, y, *p1, *p2, 0)), segmento(x, y, *p2, *p0, 0))
    s0 = lado(*p0, *p1); s1 = lado(*p1, *p2); s2 = lado(*p2, *p0)
    dentro = ((s0 > 0) & (s1 > 0) & (s2 > 0)) | ((s0 < 0) & (s1 < 0) & (s2 < 0))
    return np.where(dentro, -d, d) - r
def arco(x, y, cx, cy, R, grosor, a0, a1):
    ang = np.arctan2(y - cy, x - cx)
    dentro = ((ang - a0) % (2 * np.pi)) <= ((a1 - a0) % (2 * np.pi))
    d_anillo = np.abs(np.hypot(x - cx, y - cy) - R) - grosor
    e0 = (cx + R * np.cos(a0), cy + R * np.sin(a0)); e1 = (cx + R * np.cos(a1), cy + R * np.sin(a1))
    d_puntas = np.minimum(np.hypot(x - e0[0], y - e0[1]), np.hypot(x - e1[0], y - e1[1])) - grosor
    return np.where(dentro, d_anillo, d_puntas)

def pintar_icono(d, n, color_arriba=(0.25, 0.55, 0.95), color_abajo=(0.03, 0.17, 0.45)):
    """Relleno con degradado + borde fino oscuro + reflejo blanco debajo (relieve de vidrio)."""
    px = 2.0 / n
    a = np.clip(0.5 - d / px, 0, 1)
    x, y = malla(n)
    t = (y + 1) / 2
    col = np.stack([np.interp(t, [0, 1], [color_abajo[i], color_arriba[i]]) for i in range(3)], -1)
    # brillo en la mitad de arriba del símbolo
    col = col + (np.clip(y, 0, 1) * 0.18)[..., None]
    out = np.zeros((n, n, 4), np.float32)
    # relieve: copia blanca desplazada 1.5 px hacia abajo
    sh = np.roll(a, int(round(n * 0.018)), axis=0)
    out[..., :3] = 1.0; out[..., 3] = sh * 0.75
    # símbolo encima
    out[..., :3] = out[..., :3] * (1 - a[..., None]) + np.clip(col, 0, 1) * a[..., None]
    out[..., 3] = np.maximum(out[..., 3], a)
    return out

N = 128
x, y = malla(N)
iconos = {
    "Play": triangulo(x, y, (-0.32, 0.5), (-0.32, -0.5), (0.52, 0.0), 0.04),
    "Pausa": np.minimum(caja(x, y, -0.22, 0, 0.12, 0.46, 0.04), caja(x, y, 0.22, 0, 0.12, 0.46, 0.04)),
    "Detener": caja(x, y, 0, 0, 0.4, 0.4, 0.07),
    "Siguiente": np.minimum(np.minimum(triangulo(x, y, (-0.62, 0.4), (-0.62, -0.4), (-0.02, 0), 0.03),
                                       triangulo(x, y, (-0.06, 0.4), (-0.06, -0.4), (0.54, 0), 0.03)),
                            caja(x, y, 0.62, 0, 0.07, 0.4, 0.02)),
}
iconos["Anterior"] = iconos["Siguiente"][:, ::-1]
# aleatorio: dos flechas que se cruzan
d = np.minimum(segmento(x, y, -0.68, -0.38, -0.25, -0.38, 0.075), segmento(x, y, -0.25, -0.38, 0.28, 0.38, 0.075))
d = np.minimum(d, segmento(x, y, 0.28, 0.38, 0.45, 0.38, 0.075))
d = np.minimum(d, segmento(x, y, -0.68, 0.38, -0.25, 0.38, 0.075))
d = np.minimum(d, segmento(x, y, -0.25, 0.38, 0.28, -0.38, 0.075))
d = np.minimum(d, segmento(x, y, 0.28, -0.38, 0.45, -0.38, 0.075))
d = np.minimum(d, triangulo(x, y, (0.42, 0.6), (0.42, 0.16), (0.74, 0.38)))
d = np.minimum(d, triangulo(x, y, (0.42, -0.16), (0.42, -0.6), (0.74, -0.38)))
iconos["Aleatorio"] = d
# repetir: rectángulo redondeado abierto con flecha
anillo = np.abs(caja(x, y, 0, 0, 0.62, 0.38, 0.3)) - 0.075
anillo = np.where((y > 0.2) & (x > -0.1) & (x < 0.32), 9, anillo)
rep = np.minimum(anillo, triangulo(x, y, (-0.16, 0.62), (-0.16, 0.14), (0.3, 0.38)))
iconos["Repetir"] = rep
uno = np.maximum(rep, -(circulo(x, y, 0, -0.02, 0.24)))
uno = np.minimum(uno, caja(x, y, 0.0, -0.02, 0.05, 0.17, 0.02))
uno = np.minimum(uno, segmento(x, y, -0.09, 0.08, 0.0, 0.15, 0.045))
iconos["RepetirUna"] = uno
# volumen
# bocina como un solo trapecio: intersección de 4 semiplanos (sin costuras)
def semiplano(ax, ay, bx, by):
    nx, ny = by - ay, -(bx - ax); l = (nx * nx + ny * ny) ** 0.5
    return -((x - ax) * nx + (y - ay) * ny) / l
bocina = np.maximum.reduce([semiplano(-0.45, 0.2, 0.0, 0.55), semiplano(0.0, 0.55, 0.0, -0.55),
                            semiplano(0.0, -0.55, -0.45, -0.2), semiplano(-0.45, -0.2, -0.45, 0.2)])
parl = np.minimum(caja(x, y, -0.55, 0, 0.15, 0.2, 0.03), bocina - 0.01)
iconos["VolumenBajo"] = parl
alto = parl
for R in (0.3, 0.58):
    alto = np.minimum(alto, arco(x, y, 0.02, 0, R, 0.06, -0.85, 0.85))
iconos["VolumenAlto"] = alto
# biblioteca (nota musical) y radio (antena con ondas)
nota = np.minimum(circulo(x, y, -0.22, -0.42, 0.22), caja(x, y, -0.02, 0.12, 0.06, 0.56, 0.02))
nota = np.minimum(nota, segmento(x, y, -0.02, 0.64, 0.42, 0.36, 0.08))
iconos["Biblioteca"] = nota
radio = np.minimum(circulo(x, y, 0, 0.05, 0.12), segmento(x, y, 0, 0.0, 0, -0.62, 0.06))
radio = np.minimum(radio, segmento(x, y, 0, -0.62, -0.3, -0.62, 0.05)); radio = np.minimum(radio, segmento(x, y, 0, -0.62, 0.3, -0.62, 0.05))
for R in (0.32, 0.56):
    radio = np.minimum(radio, arco(x, y, 0, 0.05, R, 0.055, -0.7, 0.7))
    radio = np.minimum(radio, arco(x, y, 0, 0.05, R, 0.055, np.pi - 0.7, np.pi + 0.7))
iconos["Radio"] = radio
for nombre, dd in iconos.items():
    guardar("T_Musica_" + nombre, pintar_icono(dd, N))

# ---------------- pantalla LCD (como la de iTunes, en vidrio menta-aqua): 9-slice, borde 24
def panel(nombre, w, h, r, arriba, abajo, borde, sombra_interior=0.0, brillo=0.0):
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    px_, py_ = xs + 0.5 - w / 2, ys + 0.5 - h / 2
    qx = np.abs(px_) - (w / 2 - r - 1); qy = np.abs(py_) - (h / 2 - r - 1)
    d = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
    a = np.clip(0.5 - d, 0, 1)
    t = 1 - (ys + 0.5) / h
    col = np.stack([np.interp(t, [0, 1], [abajo[i], arriba[i]]) for i in range(3)], -1)
    if sombra_interior > 0:      # sombra adentro, arriba (pantalla hundida)
        s = np.clip(1 - (-d) / 7.0, 0, 1) * np.clip((ys + 0.5) / h * -2 + 1.6, 0, 1)
        col = col * (1 - s[..., None] * sombra_interior)
    if brillo > 0:               # reflejo de vidrio en la mitad de arriba
        g = np.clip((t - 0.52) * 3, 0, 1) * brillo
        col = col + g[..., None] * (1 - col)
    b = np.clip(1 - np.abs(d + 1.0) / 1.5, 0, 1)
    col = col * (1 - b[..., None] * borde[3]) + np.array(borde[:3]) * b[..., None] * borde[3]
    out = np.concatenate([np.clip(col, 0, 1), a[..., None]], -1)
    guardar(nombre, out)

panel("T_Musica_LCD", 96, 96, 22, (0.93, 1.0, 0.94), (0.74, 0.95, 0.88), (0.32, 0.55, 0.5, 0.9), sombra_interior=0.25, brillo=0.35)
panel("T_Musica_Cabecera", 64, 48, 6, (0.98, 0.99, 1.0), (0.80, 0.87, 0.94), (0.55, 0.65, 0.75, 0.8), brillo=0.4)
panel("T_Musica_FilaSel", 64, 40, 4, (0.45, 0.72, 1.0), (0.12, 0.42, 0.88), (0.08, 0.3, 0.7, 0.7), brillo=0.25)
panel("T_Musica_Panel", 64, 64, 10, (1.0, 1.0, 1.0), (0.94, 0.97, 1.0), (0.36, 0.55, 0.75, 1.0), sombra_interior=0.12)
panel("T_Musica_Carril", 48, 20, 9, (0.68, 0.76, 0.82), (0.93, 0.97, 1.0), (0.42, 0.52, 0.6, 0.9), sombra_interior=0.3)
panel("T_Musica_Relleno", 48, 20, 9, (0.55, 0.85, 1.0), (0.1, 0.5, 0.92), (0.08, 0.35, 0.7, 0.6), brillo=0.35)
print("LISTO", len(iconos))

# ---------------- ventana estilo iTunes (Aqua) con colores Frutiger: plata-aqua brillante, borde fino, 9-slice 28
def ventana(nombre, n=128, r=24):
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    px_, py_ = xs + 0.5 - n / 2, ys + 0.5 - n / 2
    q = np.abs(px_) - (n / 2 - r - 2), np.abs(py_) - (n / 2 - r - 2)
    d = np.hypot(np.maximum(q[0], 0), np.maximum(q[1], 0)) + np.minimum(np.maximum(q[0], q[1]), 0) - r
    a = np.clip(0.5 - d, 0, 1)
    t = 1 - (ys + 0.5) / n                                   # 1 arriba, 0 abajo
    arriba, abajo = np.array([0.95, 0.985, 1.0]), np.array([0.80, 0.89, 0.95])
    col = abajo + (arriba - abajo) * t[..., None]
    borde = np.clip(1 - np.abs(d + 1.0) / 1.4, 0, 1)        # línea exterior azul grisácea
    luz = np.clip(1 - np.abs(d + 2.6) / 1.2, 0, 1) * 0.9     # filo interior blanco (vidrio)
    col = col * (1 - luz[..., None]) + luz[..., None]
    col = col * (1 - borde[..., None]) + np.array([0.38, 0.52, 0.66]) * borde[..., None]
    out = np.concatenate([np.clip(col, 0, 1), a[..., None]], -1)
    guardar(nombre, out)
ventana("T_Musica_Ventana")

# rayas finas tipo Aqua (para Image en mosaico): una línea clara cada 4 px
r = np.zeros((4, 4, 4), np.float32)
r[..., :3] = 1.0
r[0:2, :, 3] = 0.55
guardar("T_Musica_Rayas", r)

# barra de título: brillo de vidrio (blanco arriba, transparente abajo), 9-slice horizontal
n = 64
t = np.linspace(1, 0, n)[:, None]
b = np.zeros((n, 16, 4), np.float32); b[..., :3] = 1.0
b[..., 3] = (np.clip((t - 0.35) * 1.6, 0, 1) * 0.85)[:, :]
guardar("T_Musica_BrilloTitulo", b)
print("VENTANA OK")

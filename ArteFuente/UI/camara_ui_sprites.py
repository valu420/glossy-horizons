# Sprites de la interfaz del modo cámara (HU-45, épica E11 · Cámara fotográfica).
# Estética: cámara digital de los 2000 + Frutiger Aero (orbes de vidrio, vidrio translúcido, brillos).
# Se corre con Python 3 (numpy + Pillow):
#   python ArteFuente/UI/camara_ui_sprites.py <carpeta del proyecto>
# Genera en Assets/_Project/Player/UI/Sprites/Camara:
#   T_Cam_OrbeLima.png / T_Cam_OrbeAqua.png   botón redondo de vidrio (como los botones lima de la CamaraBot)
#   T_Cam_IcoDisparo/ZoomMas/ZoomMenos/Marcos/Salir.png   íconos blancos con sombra suave
#   T_Cam_Panel.png    panel de vidrio (9-slice, borde 64)
#   T_Cam_Pildora.png  píldora oscura translúcida para textos (9-slice, borde 30)
#   T_Cam_Esquina.png  esquina del visor (L)
#   T_Cam_Reticula.png retícula de enfoque
#   T_Cam_Bateria.png  pila con 3 rayitas lima
#   T_Cam_Punto.png    punto (se tiñe en Unity: el "REC" que parpadea)
#   T_Cam_FotoMarco.png    HU-46: marco blanco-perla de la foto recién tomada (9-slice, borde 32)
#   T_Cam_FotoMascara.png  HU-46: ventana redondeada donde va la foto (máscara, 9-slice, borde 20)
#   T_Cam_FotoSombra.png   HU-46: sombra suave detrás de la tarjeta (9-slice, borde 40)
import os
import sys
import numpy as np
from PIL import Image

raiz = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
SALIDA = os.path.join(raiz, "Assets/_Project/Player/UI/Sprites/Camara")
os.makedirs(SALIDA, exist_ok=True)
SS = 4  # supermuestreo


# ------------------------------------------------------------------ utilidades
def lienzo(w, h):
    yy, xx = np.mgrid[0:h * SS, 0:w * SS].astype(np.float32)
    return (xx + 0.5) / SS, (yy + 0.5) / SS            # coordenadas en píxeles finales


def cobertura(d, suave=0.75):
    """Distancia con signo (negativa adentro) -> alfa con borde suave de ~1 píxel."""
    return np.clip(0.5 - d / suave, 0.0, 1.0)


def circulo(x, y, cx, cy, r):
    return np.hypot(x - cx, y - cy) - r


def caja_redondeada(x, y, cx, cy, w, h, r):
    qx = np.abs(x - cx) - (w / 2 - r)
    qy = np.abs(y - cy) - (h / 2 - r)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def capsula(x, y, ax, ay, bx, by, r):
    pax, pay = x - ax, y - ay
    bax, bay = bx - ax, by - ay
    h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-9), 0, 1)
    return np.hypot(pax - bax * h, pay - bay * h) - r


def mezclar(fondo, color, alfa):
    """Composición 'over' de un color (rgb) con alfa (array) sobre fondo RGBA premultiplicado."""
    a = alfa[..., None]
    c = np.array(color, np.float32)[None, None, :]
    fondo[..., :3] = c * a + fondo[..., :3] * (1 - a)
    fondo[..., 3:] = a + fondo[..., 3:] * (1 - a)
    return fondo


def guardar(img, nombre, w, h):
    rgb = img[..., :3]
    a = img[..., 3:]
    salida = np.concatenate([np.where(a > 1e-5, rgb / np.maximum(a, 1e-5), 0), a], -1)
    im = Image.fromarray((np.clip(salida, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    im = im.resize((w, h), Image.LANCZOS)
    im.save(os.path.join(SALIDA, nombre + ".png"))
    print("  ", nombre)


def vacio(w, h):
    return np.zeros((h * SS, w * SS, 4), np.float32)


def desenfocar_alfa(a, radio):
    """Desenfoque barato (cajas repetidas) para sombras."""
    from PIL import ImageFilter
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(radio * SS))
    return np.asarray(im, np.float32) / 255.0


# ------------------------------------------------------------------ orbes de vidrio
def orbe(nombre, base, borde, brillo_inferior):
    W = 256
    x, y = lienzo(W, W)
    img = vacio(W, W)
    c, R = W / 2, 112
    d = circulo(x, y, c, c, R)
    # sombra suave abajo
    sombra = desenfocar_alfa(cobertura(circulo(x, y, c, c + 6, R)), 5) * 0.35
    mezclar(img, (0.02, 0.12, 0.25), sombra)
    # cuerpo: degradado radial (más claro arriba-centro), translúcido
    r = np.hypot(x - c, y - (c - 20)) / R
    t = np.clip(r, 0, 1)[..., None]
    col = np.array(base, np.float32) * (1.08 - 0.25 * t) + np.array(borde, np.float32) * (0.25 * t)
    a = cobertura(d) * 0.93
    img[..., :3] = col * a[..., None] + img[..., :3] * (1 - a[..., None])
    img[..., 3] = a + img[..., 3] * (1 - a)
    # resplandor interior abajo (luz que atraviesa el vidrio)
    glow = np.clip(1 - np.hypot((x - c) / (R * 0.85), (y - (c + R * 0.55)) / (R * 0.45)), 0, 1) ** 1.5
    mezclar(img, brillo_inferior, glow * cobertura(d) * 0.7)
    # aro del borde
    aro = cobertura(np.abs(d + 3) - 3.2)
    mezclar(img, borde, aro * 0.9)
    aro_luz = cobertura(np.abs(d + 7.5) - 1.2) * np.clip((c - y) / R + 0.3, 0, 1)
    mezclar(img, (1, 1, 1), aro_luz * 0.5)
    # brillo superior (elipse) con degradado vertical
    dg = (np.hypot((x - c) / (R * 0.78), (y - (c - R * 0.48)) / (R * 0.45)) - 1) * R * 0.45
    grad = np.clip(1 - (y - (c - R * 0.92)) / (R * 0.85), 0, 1) ** 1.2
    mezclar(img, (1, 1, 1), cobertura(dg, 1.5) * grad * 0.85)
    # destellito
    mezclar(img, (1, 1, 1), cobertura(circulo(x, y, c - R * 0.52, c - R * 0.1, 7), 1.5) * 0.7)
    guardar(img, nombre, W, W)


# ------------------------------------------------------------------ íconos (blancos con sombra)
def icono(nombre, forma):
    W = 256
    x, y = lienzo(W, W)
    d = forma(x, y, W / 2)
    img = vacio(W, W)
    sombra = desenfocar_alfa(cobertura(d + 2.5), 4)
    sombra = np.roll(sombra, int(4 * SS), axis=0)
    mezclar(img, (0.02, 0.15, 0.32), sombra * 0.55)
    mezclar(img, (1, 1, 1), cobertura(d))
    guardar(img, nombre, W, W)


def f_disparo(x, y, c):
    cuerpo = caja_redondeada(x, y, c, c + 10, 150, 104, 24)
    joroba = caja_redondeada(x, y, c - 20, c - 50, 56, 36, 10)
    forma = np.minimum(cuerpo, joroba)
    lente_hueco = circulo(x, y, c, c + 12, 36)
    lente = circulo(x, y, c, c + 12, 22)
    flash = circulo(x, y, c + 50, c - 18, 9)
    forma = np.maximum(forma, -lente_hueco)          # agujero
    forma = np.minimum(forma, lente)                 # lente adentro
    forma = np.maximum(forma, -flash)
    return forma


def f_lupa(x, y, c, signo):
    cx, cy = c - 16, c - 16
    aro = np.abs(circulo(x, y, cx, cy, 54)) - 12
    mango = capsula(x, y, cx + 46, cy + 46, cx + 92, cy + 92, 15)
    forma = np.minimum(aro, mango)
    menos = capsula(x, y, cx - 24, cy, cx + 24, cy, 9)
    forma = np.minimum(forma, menos)
    if signo > 0:
        forma = np.minimum(forma, capsula(x, y, cx, cy - 24, cx, cy + 24, 9))
    return forma


def f_marcos(x, y, c):
    marco = np.abs(caja_redondeada(x, y, c, c, 170, 140, 22)) - 11
    burbuja1 = np.abs(circulo(x, y, c + 22, c + 8, 28)) - 6
    burbuja2 = np.abs(circulo(x, y, c - 36, c + 26, 13)) - 5
    burbuja3 = circulo(x, y, c + 52, c - 34, 7)
    # destello de 4 puntas
    ax, ay = np.abs(x - (c - 40)), np.abs(y - (c - 26))
    estrella = np.minimum(capsula(ax, ay, 0, 0, 18, 0, 3.5), capsula(ax, ay, 0, 0, 0, 18, 3.5))
    return np.minimum.reduce([marco, burbuja1, burbuja2, burbuja3, estrella])


def f_salir(x, y, c):
    return np.minimum(capsula(x, y, c - 52, c - 52, c + 52, c + 52, 15), capsula(x, y, c - 52, c + 52, c + 52, c - 52, 15))


# ------------------------------------------------------------------ paneles 9-slice
def panel(nombre, W, H, radio, fondo_arriba, fondo_abajo, alfa_arriba, alfa_abajo, borde_alfa, brillo):
    x, y = lienzo(W, H)
    img = vacio(W, H)
    d = caja_redondeada(x, y, W / 2, H / 2, W - 4, H - 4, radio)
    v = (y / H)[..., None]
    col = np.array(fondo_arriba, np.float32) * (1 - v) + np.array(fondo_abajo, np.float32) * v
    a = cobertura(d) * (alfa_arriba * (1 - v[..., 0]) + alfa_abajo * v[..., 0])
    img[..., :3] = col * a[..., None]
    img[..., 3] = a
    if brillo:
        db = caja_redondeada(x, y, W / 2, H * 0.25, W - 14, H * 0.42, radio * 0.8)
        mezclar(img, (1, 1, 1), cobertura(db) * np.clip(1 - y / (H * 0.5), 0, 1) * brillo)
    mezclar(img, (1, 1, 1), cobertura(np.abs(d + 1.5) - 1.5) * borde_alfa)
    mezclar(img, (0.1, 0.35, 0.6), cobertura(np.abs(d - 0.5) - 0.8) * borde_alfa * 0.5)
    guardar(img, nombre, W, H)


# ------------------------------------------------------------------ visor
def esquina():
    W = 128
    x, y = lienzo(W, W)
    img = vacio(W, W)
    forma = np.minimum(capsula(x, y, 16, 16, 112, 16, 6), capsula(x, y, 16, 16, 16, 112, 6))
    mezclar(img, (0.02, 0.15, 0.3), desenfocar_alfa(cobertura(forma - 1), 3) * 0.45)
    mezclar(img, (1, 1, 1), cobertura(forma))
    guardar(img, "T_Cam_Esquina", W, W)


def reticula():
    W = 256
    x, y = lienzo(W, W)
    img = vacio(W, W)
    c, m, L = W / 2, 70, 26
    formas = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = c + sx * m, c + sy * m
            formas.append(capsula(x, y, px, py, px - sx * L, py, 3))
            formas.append(capsula(x, y, px, py, px, py - sy * L, 3))
    formas.append(np.abs(circulo(x, y, c, c, 10)) - 2.2)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        formas.append(capsula(x, y, c + dx * 20, c + dy * 20, c + dx * 32, c + dy * 32, 2.2))
    forma = np.minimum.reduce(formas)
    mezclar(img, (0.02, 0.15, 0.3), desenfocar_alfa(cobertura(forma - 1), 2.5) * 0.5)
    mezclar(img, (1, 1, 1), cobertura(forma))
    guardar(img, "T_Cam_Reticula", W, W)


def bateria():
    W, H = 128, 64
    x, y = lienzo(W, H)
    img = vacio(W, H)
    caja = np.abs(caja_redondeada(x, y, 58, 32, 96, 46, 10)) - 3.5
    nub = caja_redondeada(x, y, 112, 32, 10, 20, 4)
    mezclar(img, (0.02, 0.15, 0.3), desenfocar_alfa(cobertura(np.minimum(caja, nub) - 1), 2) * 0.45)
    mezclar(img, (1, 1, 1), cobertura(np.minimum(caja, nub)))
    for i in range(3):
        mezclar(img, (0.78, 0.95, 0.25), cobertura(caja_redondeada(x, y, 30 + i * 28, 32, 22, 30, 5)))
    guardar(img, "T_Cam_Bateria", W, H)


def punto():
    W = 64
    x, y = lienzo(W, W)
    img = vacio(W, W)
    mezclar(img, (1, 1, 1), cobertura(circulo(x, y, 32, 32, 26)))
    mezclar(img, (1, 1, 1), cobertura(circulo(x, y, 25, 24, 8), 2) * 0.0)
    guardar(img, "T_Cam_Punto", W, W)


# ------------------------------------------------------------------ HU-46: tarjeta de la foto
# El marco y la ventana usan el mismo centro: en Unity la ventana va con un margen igual a GROSOR_FOTO
# (en píxeles del sprite) y su radio coincide con el radio interior del marco, así la foto queda justa.
GROSOR_FOTO = 10
RADIO_FOTO = 22


def foto_marco():
    W = 96
    x, y = lienzo(W, W)
    img = vacio(W, W)
    d = caja_redondeada(x, y, W / 2, W / 2, W - 2, W - 2, RADIO_FOTO)
    v = (y / W)[..., None]
    col = np.array((1.0, 1.0, 1.0), np.float32) * (1 - v) + np.array((0.86, 0.95, 0.99), np.float32) * v
    a = cobertura(d) * 0.97
    img[..., :3] = col * a[..., None]
    img[..., 3] = a
    # línea de brillo por dentro del borde exterior y contorno azul muy suave
    mezclar(img, (1, 1, 1), cobertura(np.abs(d + 2.0) - 0.7) * 0.9)
    mezclar(img, (0.18, 0.45, 0.70), cobertura(np.abs(d - 0.2) - 0.6) * 0.55)
    # filo interior (alrededor de la foto)
    di = caja_redondeada(x, y, W / 2, W / 2, W - 2 - 2 * GROSOR_FOTO, W - 2 - 2 * GROSOR_FOTO, RADIO_FOTO - GROSOR_FOTO)
    mezclar(img, (0.55, 0.72, 0.85), cobertura(np.abs(di - 0.6) - 0.6) * 0.8)
    guardar(img, "T_Cam_FotoMarco", W, W)


def foto_mascara():
    W = 64
    r = RADIO_FOTO - GROSOR_FOTO
    x, y = lienzo(W, W)
    img = vacio(W, W)
    mezclar(img, (1, 1, 1), cobertura(caja_redondeada(x, y, W / 2, W / 2, W, W, r)))
    guardar(img, "T_Cam_FotoMascara", W, W)


def foto_sombra():
    W = 128
    x, y = lienzo(W, W)
    img = vacio(W, W)
    a = desenfocar_alfa(cobertura(caja_redondeada(x, y, W / 2, W / 2, W - 48, W - 48, RADIO_FOTO)), 9)
    img[..., 3] = a * 0.55
    img[..., :3] = np.array((0.02, 0.10, 0.22), np.float32) * img[..., 3:4]
    guardar(img, "T_Cam_FotoSombra", W, W)


if __name__ == "__main__":
    print("Sprites del modo cámara ->", SALIDA)
    orbe("T_Cam_OrbeLima", base=(0.80, 0.95, 0.22), borde=(0.42, 0.62, 0.05), brillo_inferior=(0.97, 1.0, 0.65))
    orbe("T_Cam_OrbeAqua", base=(0.45, 0.86, 0.97), borde=(0.10, 0.48, 0.72), brillo_inferior=(0.80, 1.0, 1.0))
    icono("T_Cam_IcoDisparo", f_disparo)
    icono("T_Cam_IcoZoomMas", lambda x, y, c: f_lupa(x, y, c, +1))
    icono("T_Cam_IcoZoomMenos", lambda x, y, c: f_lupa(x, y, c, -1))
    icono("T_Cam_IcoMarcos", f_marcos)
    icono("T_Cam_IcoSalir", f_salir)
    panel("T_Cam_Panel", 160, 160, 56, (0.97, 1.0, 1.0), (0.55, 0.88, 0.97), 0.42, 0.28, 0.85, 0.45)
    panel("T_Cam_Pildora", 96, 64, 28, (0.10, 0.28, 0.45), (0.02, 0.10, 0.22), 0.62, 0.70, 0.45, 0.18)
    esquina()
    reticula()
    bateria()
    punto()
    foto_marco()
    foto_mascara()
    foto_sombra()

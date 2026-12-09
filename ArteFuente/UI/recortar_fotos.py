# Recorta las "fotos icónicas" generadas en Figma (hojas de stickers sobre fondo plano) para los
# collages de los marcos del modo cámara (HU-48, épica E11 · Cámara fotográfica).
# Quita el fondo (croma verde/magenta, blanco o negro), separa cada objeto y lo guarda como
# ArteFuente/UI/Recortes/foto_<nombre>.png con fondo transparente.
#   python ArteFuente/UI/recortar_fotos.py [<carpeta del proyecto>]
# Fuente: ArteFuente/UI/Recortes/fotos_fuente/<hoja>.png (descargadas del archivo de Figma
# "Glossy Horizons – Marcos de cámara", página 1).
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

RAIZ = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
FUENTE = os.path.join(RAIZ, "ArteFuente/UI/Recortes/fotos_fuente")
SALIDA = os.path.join(RAIZ, "ArteFuente/UI/Recortes")

# hoja: (fondo, nombres en orden de lectura: filas de arriba a abajo, izquierda a derecha)
HOJAS = {
    "peces": ("verde", ["pez_dorado", "pez_mariposa", "pez_tetra", "pez_payaso"]),
    "notas": ("verde", ["nota_doble", "nota_cromo", "cd", "clave_sol"]),
    "aero_objetos": ("magenta", ["tierra_vidrio", "manzana", "cubo_hielo", "hoja_rocio"]),
    "agua": ("negro", ["splash_corona", "splash_ola", "splash_alto"]),
    "murcielagos": ("blanco", ["murcielago_abierto", "murcielago_arriba", "murcielago_planea", "murcielago_lejos"]),
    "esqueletos": ("verde", ["esqueleto_pirana", "esqueleto_pez"]),
    "meteoro": ("negro", ["meteoro"]),
    "liquido": ("verde", ["liquido_ola", "liquido_corona", "liquido_goteo"]),
    "humo": ("humo", ["humo_negro_1", "humo_negro_2", "humo_negro_3"]),
    "monitor_globo": ("verde", ["monitor", "globo_rojo"]),
    "fuego": ("negro", ["llama_1", "llama_2"]),
    "primavera": ("magenta", ["monarca", "morpho", "tulipanes", "mariquita_hoja"]),
    "cielo": ("magenta", ["delfin", "gaviota", "esfera_pasto", "nube"]),
}


def alfa_y_color(rgb, fondo):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    col = rgb.copy()
    if fondo in ("verde", "magenta"):
        d = (g - np.maximum(r, b)) if fondo == "verde" else (np.minimum(r, b) - g)  # cuánto color de croma tiene
        a = 1 - np.clip((d - 0.12) / 0.35, 0, 1)
        exceso = np.clip(d, 0, None) * (a < 0.97)  # quita el reflejo del croma solo en el borde
        if fondo == "verde":
            col[..., 1] = g - exceso
        else:
            col[..., 0] = r - exceso
            col[..., 2] = b - exceso
    elif fondo == "blanco":
        d = 1 - rgb.min(axis=2)
        a = np.clip((d - 0.04) / 0.18, 0, 1)
    elif fondo == "humo":  # humo oscuro sobre blanco: alfa = oscuridad, color oscuro
        lum = rgb.mean(axis=2)
        a = np.clip((1 - lum - 0.03) / 0.85, 0, 1) ** 0.9
        col = np.clip((rgb - (1 - a[..., None])) / np.maximum(a[..., None], 1e-3), 0, 1)
    else:  # negro: agua, fuego, meteoro -> alfa por brillo ("pantalla")
        m = rgb.max(axis=2)
        a = np.clip((m - 0.05) / 0.6, 0, 1)
        col = np.clip(rgb / np.maximum(a[..., None], 1e-3), 0, 1)
        col = np.where(a[..., None] > 0, col, 0)
    return a, col


def recortar(hoja, fondo, nombres):
    im = np.asarray(Image.open(os.path.join(FUENTE, hoja + ".png")).convert("RGB")).astype(np.float32) / 255
    a, col = alfa_y_color(im, fondo)
    # el borde de la imagen siempre es fondo
    a[:4, :] = a[-4:, :] = a[:, :4] = a[:, -4:] = 0
    # agrupa cada objeto con sus gotas/ chispas cercanas
    mascara = ndimage.binary_dilation(a > 0.15, iterations=28)
    etiquetas, n = ndimage.label(mascara)
    tam = ndimage.sum(np.ones_like(a), etiquetas, range(1, n + 1))
    grandes = [i + 1 for i in np.argsort(-tam)[:len(nombres)]]
    cajas = ndimage.find_objects(etiquetas)
    h = im.shape[0]
    filas = 2 if len(nombres) == 4 else 1
    # orden de lectura: fila (por centro vertical) y luego x
    def clave(i):
        sl = cajas[i - 1]
        cy = (sl[0].start + sl[0].stop) / 2
        cx = (sl[1].start + sl[1].stop) / 2
        return (int(cy / (h / filas)) if filas > 1 else 0, cx)
    grandes.sort(key=clave)
    for nombre, i in zip(nombres, grandes):
        sl = cajas[i - 1]
        sub_a = np.where(etiquetas[sl] == i, a[sl], 0)
        rgba = np.dstack([col[sl], sub_a])
        out = Image.fromarray((rgba * 255).round().astype(np.uint8), "RGBA")
        bb = out.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
        out = out.crop(bb)
        ruta = os.path.join(SALIDA, "foto_" + nombre + ".png")
        out.save(ruta, optimize=True)
        print("FOTO", ruta, out.size)


for hoja, (fondo, nombres) in HOJAS.items():
    recortar(hoja, fondo, nombres)

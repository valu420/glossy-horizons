# Collages de los marcos del modo cámara (HU-48, épica E11 · Cámara fotográfica).
# Amontona los recortes 3D de ArteFuente/UI/Recortes/ en los bordes de un lienzo 1920x1080
# transparente (capas superpuestas, sombras, halos, destellos) y deja el centro libre para la foto.
#   python ArteFuente/UI/collage_marcos.py [<carpeta del proyecto>] [--solo Vidrio,Evil] [--vista]
# Escribe Assets/_Project/Player/UI/Marcos/T_Marco_<Tema>.png y, con --vista,
# ArteFuente/UI/Recortes/_vista_previa.png (cada marco encima de T_Marco_Muestra.png).
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

args = sys.argv[1:]
RAIZ = args[0] if args and not args[0].startswith("--") else os.getcwd()
SOLO = set(args[args.index("--solo") + 1].split(",")) if "--solo" in args else None
RECORTES = os.path.join(RAIZ, "ArteFuente/UI/Recortes")
MARCOS = os.path.join(RAIZ, "Assets/_Project/Player/UI/Marcos")
W, H = 1920, 1080

_cache = {}


def recorte(nombre):
    if nombre not in _cache:
        im = Image.open(os.path.join(RECORTES, nombre + ".png")).convert("RGBA")
        _cache[nombre] = im.crop(im.getchannel("A").point(lambda a: 255 if a > 6 else 0).getbbox())
    return _cache[nombre]


class Lienzo:
    def __init__(self, solidez=1.0):
        self.im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        self.solidez = solidez  # >1 vuelve más opaco el vidrio (que sale casi transparente del render)

    def capa(self, capa):
        self.im = Image.alpha_composite(self.im, capa)

    def pieza(self, nombre, x, y, alto, rot=0, espejo=False, sombra=0.45, color_sombra=(10, 30, 60),
              halo=None, halo_r=28, opacidad=1.0, desplaza=(14, 22), solidez=None, fundido=False):
        """Pega un recorte centrado en (x, y) con `alto` px (el lado mayor, si es apaisado)."""
        im = recorte(nombre)
        esc = alto / max(im.height, im.width * 0.8)
        im = im.resize((max(1, int(im.width * esc)), max(1, int(im.height * esc))), Image.LANCZOS)
        if espejo:
            im = im.transpose(Image.FLIP_LEFT_RIGHT)
        if rot:
            im = im.rotate(rot, Image.BICUBIC, expand=True)
        k = (1.0 if nombre.startswith("foto_") else self.solidez) if solidez is None else solidez
        if k != 1 or opacidad < 1:
            im.putalpha(im.getchannel("A").point(lambda a: int(255 * (1 - (1 - a / 255) ** k) * opacidad)))
        if fundido:  # desvanece los extremos izquierdo/derecho (cintas de aurora)
            rampa = Image.linear_gradient("L").rotate(90, expand=True).resize((im.width, 1))
            rampa = rampa.point(lambda v: int(255 * math.sin(math.pi * v / 255) ** 0.8)).resize(im.size)
            im.putalpha(ImageChops.multiply(im.getchannel("A"), rampa))
        px, py = int(x - im.width / 2), int(y - im.height / 2)
        a = im.getchannel("A")
        if halo:
            self._mancha(a, px, py, halo, halo_r, 0.9, (0, 0))
        if sombra:
            self._mancha(a, px, py, color_sombra, max(8, alto // 22), sombra, desplaza)
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        c.paste(im, (px, py), im)
        self.capa(c)

    def _mancha(self, alfa, px, py, color, radio, fuerza, desp):
        pad = radio * 3
        m = Image.new("L", (alfa.width + 2 * pad, alfa.height + 2 * pad), 0)
        m.paste(alfa, (pad, pad))
        m = m.filter(ImageFilter.GaussianBlur(radio)).point(lambda v: int(min(255, v * fuerza)))
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        capa = Image.new("RGBA", m.size, (*color, 255))
        capa.putalpha(m)
        c.paste(capa, (px - pad + desp[0], py - pad + desp[1]), capa)
        self.capa(c)

    # ------------------------------------------------ decoración 2D
    def vineta(self, color, fuerza=0.55, interior=None, suavidad=None, forma=None, ancho=190):
        """Halo de color pegado a los bordes: se apaga del todo a `ancho` px del borde, así el
        centro de la escena queda limpio (sin velo sobre la foto)."""
        x = np.minimum(np.arange(W), W - 1 - np.arange(W))[None, :]
        y = np.minimum(np.arange(H), H - 1 - np.arange(H))[:, None]
        d = np.minimum(x, y).astype(np.float32)
        t = np.clip(1 - d / ancho, 0, 1)
        a = (t * t * (3 - 2 * t)) * fuerza  # suavizado
        m = Image.fromarray((a * 255).astype(np.uint8), "L")
        c = Image.new("RGBA", (W, H), (*color, 255))
        c.putalpha(m)
        self.capa(c)

    def degradado_borde(self, colores, lado="arriba", alto=380, fuerza=0.8):
        """Franja de degradado de color pegada a un borde (cielo, agua, aurora...)."""
        franja = Image.new("RGBA", (W, alto))
        n = len(colores)
        for x in range(W):
            t = x / (W - 1) * (n - 1)
            i = min(int(t), n - 2)
            f = t - i
            c = tuple(int(colores[i][k] * (1 - f) + colores[i + 1][k] * f) for k in range(3))
            ImageDraw.Draw(franja).line([(x, 0), (x, alto)], fill=(*c, 255))
        a = Image.new("L", (1, alto))
        for y in range(alto):
            a.putpixel((0, y), int(255 * fuerza * (1 - y / alto) ** 2.6))
        a = a.resize((W, alto))
        franja.putalpha(a)
        if lado == "abajo":
            franja = franja.transpose(Image.FLIP_TOP_BOTTOM)
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        c.paste(franja, (0, 0 if lado == "arriba" else H - alto))
        self.capa(c)

    def destello(self, x, y, r, color=(255, 255, 255), fuerza=1.0, rot=0):
        """Destello de 4 puntas con núcleo brillante (lens flare Aero)."""
        t = r * 4
        im = Image.new("L", (t, t), 0)
        d = ImageDraw.Draw(im)
        c = t // 2
        for ang in (0, 90):
            a = math.radians(ang + rot)
            for k in range(2):
                s = 1 if k == 0 else -1
                p = [(c + s * math.cos(a) * r * 1.9, c + s * math.sin(a) * r * 1.9),
                     (c + math.cos(a + math.pi / 2) * r * 0.09, c + math.sin(a + math.pi / 2) * r * 0.09),
                     (c - math.cos(a + math.pi / 2) * r * 0.09, c - math.sin(a + math.pi / 2) * r * 0.09)]
                d.polygon(p, fill=255)
        im = im.filter(ImageFilter.GaussianBlur(max(1, r // 18)))
        nucleo = Image.new("L", (t, t), 0)
        ImageDraw.Draw(nucleo).ellipse([c - r * 0.35, c - r * 0.35, c + r * 0.35, c + r * 0.35], fill=255)
        nucleo = nucleo.filter(ImageFilter.GaussianBlur(r * 0.25))
        im = ImageChops.lighter(im, nucleo).point(lambda v: int(min(255, v * fuerza)))
        capa = Image.new("RGBA", (t, t), (*color, 255))
        capa.putalpha(im)
        c2 = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        c2.paste(capa, (int(x - t / 2), int(y - t / 2)), capa)
        self.capa(c2)

    def bokeh(self, n, color, zonas, r=(6, 26), alfa=(40, 120), semilla=1):
        random.seed(semilla)
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(c)
        for _ in range(n):
            x0, y0, x1, y1 = random.choice(zonas)
            x, y, rr = random.uniform(x0, x1), random.uniform(y0, y1), random.uniform(*r)
            a = int(random.uniform(*alfa))
            d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(*color, a // 3), outline=(*color, a), width=max(1, int(rr / 7)))
        self.capa(c.filter(ImageFilter.GaussianBlur(1.2)))

    def arco(self, caja, ini, fin, color, ancho, alfa=230, brillo=True):
        """Trazo vectorial Y2K (swoosh) con brillo encima."""
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(c)
        d.arc(caja, ini, fin, fill=(*color, alfa), width=ancho)
        if brillo:
            x0, y0, x1, y1 = caja
            d.arc([x0 + ancho * 0.25, y0 + ancho * 0.25, x1 - ancho * 0.25, y1 - ancho * 0.25], ini + 3, fin - 3,
                  fill=(255, 255, 255, 150), width=max(2, ancho // 4))
        self.capa(c.filter(ImageFilter.GaussianBlur(0.8)))

    def anillos(self, x, y, radios, color, ancho=4, alfa=200):
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(c)
        for r in radios:
            d.ellipse([x - r, y - r, x + r, y + r], outline=(*color, alfa), width=ancho)
        self.capa(c.filter(ImageFilter.GaussianBlur(0.6)))

    def semitono(self, x0, y0, x1, y1, color, paso=22, rmax=7, alfa=170, diagonal=True):
        """Trama de puntos (halftone) que crece hacia la esquina."""
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(c)
        for yy in range(y0, y1, paso):
            for xx in range(x0, x1, paso):
                t = ((xx - x0) / max(1, x1 - x0) + (yy - y0) / max(1, y1 - y0)) / 2 if diagonal else 1
                r = rmax * t
                if r > 0.8:
                    d.ellipse([xx - r, yy - r, xx + r, yy + r], fill=(*color, alfa))
        self.capa(c)

    def estela(self, x0, y0, x1, y1, ancho, color, alfa=200):
        """Cola de cometa: cuña que se desvanece desde (x0,y0) hacia (x1,y1), con resplandor."""
        m = Image.new("L", (W, H), 0)
        d = ImageDraw.Draw(m)
        pasos = 60
        for i in range(pasos):
            t = i / pasos
            x = x0 + (x1 - x0) * t
            y = y0 + (y1 - y0) * t
            r = ancho * (1 - t) ** 0.8
            d.ellipse([x - r, y - r, x + r, y + r], fill=int(alfa * (1 - t) ** 1.5))
        m = m.filter(ImageFilter.GaussianBlur(ancho * 0.35))
        c = Image.new("RGBA", (W, H), (*color, 255))
        c.putalpha(m)
        self.capa(c)
        nucleo = m.point(lambda v: int(v * 0.8)).filter(ImageFilter.GaussianBlur(2))
        n2 = Image.new("RGBA", (W, H), (255, 220, 160, 255))
        n2.putalpha(nucleo.resize((W, H)).point(lambda v: max(0, v - 90) * 2))
        self.capa(n2)

    def guardar(self, nombre):
        ruta = os.path.join(MARCOS, nombre + ".png")
        self.im.save(ruta, optimize=True)
        print("MARCO", ruta)
        return self.im


# ================================================================ temas
def vidrio():
    L = Lienzo(2.6)
    L.vineta((190, 240, 255), 0.6)
    L.bokeh(40, (255, 255, 255), [(0, 0, 600, 300), (1350, 750, 1920, 1080), (0, 700, 500, 1080), (1400, 0, 1920, 320)], semilla=3)
    S = dict(color_sombra=(20, 70, 120))
    # arriba-izquierda: el dirigible entre orbes y burbujas
    L.pieza("orbe_aqua", 60, 70, 220, **S)
    L.pieza("orbe_lima", 70, 360, 190, **S)
    L.pieza("cubo_vidrio", 470, 50, 150, rot=14, **S)
    L.pieza("dirigible", 270, 150, 380, rot=-6, **S)
    L.pieza("burbuja_iris", 560, 200, 100, solidez=1.4, sombra=0)
    L.pieza("orbe_rosa", 40, 520, 110, **S)
    # arriba-derecha: pila de vidrio con CamaraBot
    L.pieza("orbe_violeta", 1880, 60, 200, **S)
    L.pieza("cubo_vidrio", 1600, 90, 250, rot=8, **S)
    L.pieza("anillo_vidrio", 1380, 60, 190, rot=-15, **S)
    L.pieza("orbe_azul", 1850, 360, 250, **S)
    L.pieza("capsula_vidrio", 1520, 260, 210, rot=-30, **S)
    L.pieza("camarabot", 1740, 170, 360, rot=-8, **S)
    L.pieza("burbuja_iris", 1880, 560, 120, solidez=1.4, sombra=0)
    L.pieza("mariposa_cristal", 1300, 190, 150, rot=-10, **S)
    # abajo-izquierda: montón grande
    L.pieza("orbe_violeta", 360, 1010, 250, **S)
    L.pieza("cubo_vidrio", 90, 780, 240, rot=-14, **S)
    L.pieza("orbe_aqua", 150, 960, 330, **S)
    L.pieza("capsula_vidrio", 570, 1030, 200, rot=12, **S)
    L.pieza("mariposa_cristal", 370, 800, 250, rot=12, **S)
    L.pieza("orbe_ambar", 700, 1060, 120, **S)
    L.pieza("anillo_vidrio", 50, 580, 150, rot=20, **S)
    L.pieza("burbuja", 600, 880, 90, solidez=1.4, sombra=0)
    # abajo-derecha
    L.pieza("cubo_vidrio", 1880, 760, 180, rot=24, **S)
    L.pieza("orbe_lima", 1810, 960, 290, **S)
    L.pieza("orbe_rosa", 1580, 1010, 200, **S)
    L.pieza("anillo_vidrio", 1400, 1050, 150, rot=10, **S)
    L.pieza("mariposa_cristal", 1660, 800, 190, rot=-20, espejo=True, **S)
    L.pieza("burbuja", 1260, 1040, 90, solidez=1.4, sombra=0)
    # destellos
    L.pieza("foto_esfera_pasto", 600, 90, 170, color_sombra=(20, 70, 120))
    L.pieza("foto_nube", 1130, 30, 200, sombra=0)
    L.pieza("foto_gaviota", 1180, 110, 150, espejo=True, sombra=0.3, color_sombra=(20, 70, 120))
    L.pieza("foto_tierra_vidrio", 830, 1040, 150, color_sombra=(20, 70, 120))
    for x, y, r in [(250, 40, 40), (1700, 40, 55), (90, 880, 46), (1890, 860, 40), (520, 960, 30), (1460, 170, 28), (980, 28, 24), (960, 1055, 22)]:
        L.destello(x, y, r)
    return L.guardar("T_Marco_Vidrio")


def burbujas():
    """Frutiger Aqua: peces, notas musicales y salpicaduras de agua amontonados (foto + 3D)."""
    L = Lienzo(2.2)
    L.degradado_borde([(0, 120, 230), (20, 190, 255), (0, 150, 240), (0, 110, 220)], "abajo", 230, 0.95)
    L.degradado_borde([(150, 225, 255), (210, 245, 255), (130, 210, 255)], "arriba", 230, 0.6)
    L.vineta((120, 210, 255), 0.45)
    S = dict(color_sombra=(0, 50, 120), sombra=0.35)
    F = dict(color_sombra=(0, 40, 100), sombra=0.3)
    random.seed(21)
    for _ in range(34):  # burbujas de fondo por todo el borde
        lado = random.choice(["ar", "ab", "iz", "de", "iz", "de"])
        x, y = {"ar": (random.uniform(0, W), random.uniform(0, 150)), "ab": (random.uniform(0, W), random.uniform(930, H)),
                "iz": (random.uniform(0, 240), random.uniform(0, H)), "de": (random.uniform(1680, W), random.uniform(0, H))}[lado]
        L.pieza(random.choice(["burbuja", "burbuja_iris"]), x, y, random.uniform(30, 110), sombra=0, solidez=1.4)
    # arriba: gaviotas, nube y peces nadando
    L.pieza("foto_nube", 150, 50, 260, sombra=0)
    L.pieza("foto_nube", 1760, 40, 240, espejo=True, sombra=0)
    L.pieza("foto_gaviota", 560, 70, 230, rot=6, **F)
    L.pieza("foto_gaviota", 1330, 60, 150, espejo=True, rot=-8, **F)
    L.pieza("foto_pez_dorado", 1720, 220, 330, rot=-10, espejo=True, **F)
    L.pieza("foto_pez_mariposa", 170, 250, 250, rot=6, **F)
    L.pieza("foto_tierra_vidrio", 1880, 470, 230, **F)
    L.pieza("gota_agua", 1530, 140, 110, rot=-12, **S)
    L.pieza("burbuja_iris", 380, 230, 120, sombra=0, solidez=1.4)
    L.pieza("foto_delfin", 70, 560, 260, rot=-8, **F)
    # abajo: agua, peces, notas y CD amontonados
    L.pieza("foto_splash_ola", 120, 900, 420, **F)
    L.pieza("foto_splash_corona", 960, 1020, 360, **F)
    L.pieza("foto_splash_ola", 1800, 900, 400, espejo=True, **F)
    L.pieza("foto_splash_alto", 620, 960, 300, **F)
    L.pieza("foto_cd", 330, 980, 250, rot=-10, **F)
    L.pieza("foto_nota_doble", 140, 990, 230, rot=-8, **F)
    L.pieza("foto_clave_sol", 470, 900, 220, rot=12, **F)
    L.pieza("control_juego", 730, 1040, 220, rot=8, **S)
    L.pieza("foto_pez_payaso", 1260, 1000, 210, rot=-6, **F)
    L.pieza("foto_cubo_hielo", 1480, 1010, 200, rot=8, **F)
    L.pieza("foto_manzana", 1660, 1000, 200, **F)
    L.pieza("foto_nota_cromo", 1850, 1000, 230, rot=10, **F)
    L.pieza("foto_pez_tetra", 1800, 720, 230, rot=14, espejo=True, **F)
    L.pieza("orbe_aqua", 1620, 820, 140, **S)
    L.pieza("burbuja", 1100, 930, 130, sombra=0, solidez=1.4)
    L.pieza("burbuja_iris", 300, 790, 120, sombra=0, solidez=1.4)
    for x, y, r in [(140, 40, 40), (1770, 60, 50), (980, 900, 40), (60, 700, 30), (1880, 600, 36), (1400, 930, 26), (520, 840, 28)]:
        L.destello(x, y, r)
    return L.guardar("T_Marco_Burbujas")


def aurora():
    L = Lienzo(2.2)
    L.degradado_borde([(40, 255, 160), (40, 200, 255), (150, 80, 255), (255, 90, 200), (40, 255, 180)], "arriba", 230, 0.75)
    L.degradado_borde([(255, 120, 210), (130, 90, 255), (40, 210, 255), (60, 255, 170)], "abajo", 230, 0.5)
    L.pieza("aurora_1", 420, 110, 420, sombra=0, solidez=1.6, fundido=True)
    L.pieza("aurora_2", 1500, 100, 420, sombra=0, solidez=1.6, espejo=True, fundido=True)
    L.pieza("aurora_3", 960, 40, 300, sombra=0, solidez=1.3, fundido=True)
    L.bokeh(50, (255, 255, 255), [(0, 0, W, 220), (0, 860, W, H)], r=(3, 12), alfa=(80, 200), semilla=5)
    S = dict(color_sombra=(60, 20, 110), sombra=0.35)
    # globos subiendo por los lados
    L.pieza("globo_2", 120, 330, 300, rot=4, **S)
    L.pieza("globo_4", 1800, 360, 320, rot=-4, **S)
    L.pieza("globo_1", 330, 150, 170, **S)
    L.pieza("globo_3", 1610, 140, 160, **S)
    # abajo: orbes de degradado y cristales
    L.pieza("orbe_aurora_1", 150, 950, 290, **S)
    L.pieza("cristal_prisma", 380, 950, 260, rot=-12, **S)
    L.pieza("orbe_aurora_3", 560, 1040, 170, **S)
    L.pieza("mariposa_prisma", 90, 700, 200, rot=10, **S)
    L.pieza("orbe_aurora_2", 1790, 940, 300, **S)
    L.pieza("cristal_prisma", 1570, 980, 230, rot=14, espejo=True, **S)
    L.pieza("orbe_violeta", 1400, 1045, 140, **S)
    L.pieza("mariposa_prisma", 1840, 660, 180, rot=-18, espejo=True, **S)
    L.pieza("estrella_aqua4", 760, 1030, 90, sombra=0)
    L.pieza("estrella_aqua4", 1200, 1040, 70, sombra=0)
    L.pieza("foto_nube", 230, 430, 260, sombra=0)
    L.pieza("foto_nube", 1720, 500, 240, espejo=True, sombra=0)
    L.pieza("foto_morpho", 820, 1020, 170, rot=-10, sombra=0.3, color_sombra=(60, 20, 110))
    L.pieza("foto_gaviota", 1150, 220, 130, sombra=0)
    for x, y, r in [(600, 160, 44), (1300, 140, 40), (960, 250, 26), (240, 820, 36), (1660, 820, 40), (980, 980, 30), (60, 480, 30), (1880, 520, 30)]:
        L.destello(x, y, r, (240, 230, 255))
    return L.guardar("T_Marco_Aurora")


def primavera():
    L = Lienzo(1.8)
    L.degradado_borde([(120, 220, 60), (170, 240, 80), (100, 210, 90)], "abajo", 230, 0.6)
    L.vineta((255, 250, 200), 0.35)
    L.bokeh(40, (255, 255, 220), [(0, 0, 700, 260), (1250, 0, W, 260), (0, 820, W, H)], r=(4, 18), semilla=8)
    S = dict(color_sombra=(30, 70, 20), sombra=0.4)
    # abajo-izquierda: macizo de flores
    L.pieza("monstera", 120, 900, 380, **S)
    L.pieza("hoja_verde", 360, 1010, 240, rot=-40, **S)
    L.pieza("tulipan", 260, 840, 440, rot=-6, **S)
    L.pieza("hibisco", 70, 760, 300, rot=8, **S)
    L.pieza("margarita", 450, 940, 260, rot=-14, **S)
    L.pieza("nenufar", 640, 1050, 190, **S)
    L.pieza("loto", 600, 1015, 150, **S)
    L.pieza("mariquita", 380, 760, 70, rot=-20, **S)
    L.pieza("gota_agua", 520, 830, 60, **S)
    # abajo-derecha
    L.pieza("hoja_lima", 1580, 1020, 240, rot=50, **S)
    L.pieza("monstera", 1810, 920, 360, espejo=True, **S)
    L.pieza("tulipan", 1680, 870, 400, rot=8, espejo=True, **S)
    L.pieza("loto", 1840, 1030, 220, **S)
    L.pieza("margarita", 1470, 990, 210, rot=16, **S)
    L.pieza("capullo", 1880, 700, 150, rot=-8, **S)
    L.pieza("gota_rosa", 1350, 1040, 70, **S)
    # arriba: mariposas y hojas colgando
    L.pieza("hoja_verde", 80, 70, 260, rot=150, **S)
    L.pieza("hoja_lima", 260, 30, 200, rot=200, **S)
    L.pieza("hibisco", 120, 230, 220, rot=170, **S)
    L.pieza("mariposa_dorada", 410, 150, 200, rot=-12, **S)
    L.pieza("hoja_verde", 1830, 60, 280, rot=-150, espejo=True, **S)
    L.pieza("hoja_lima", 1640, 30, 200, rot=160, **S)
    L.pieza("mariposa_mensajera", 1700, 220, 220, rot=14, **S)
    L.pieza("mariposa_rosa", 1450, 110, 170, rot=-10, **S)
    L.pieza("mariposa_cristal", 760, 60, 120, rot=8, **S)
    L.pieza("mariposa_rosa", 80, 450, 140, rot=20, espejo=True, **S)
    L.pieza("foto_tulipanes", 860, 1010, 230, sombra=0.35, color_sombra=(30, 70, 20))
    L.pieza("foto_monarca", 1180, 80, 200, rot=10, sombra=0.35, color_sombra=(30, 70, 20))
    L.pieza("foto_morpho", 620, 230, 170, rot=-14, sombra=0.35, color_sombra=(30, 70, 20))
    L.pieza("foto_mariquita_hoja", 1260, 1030, 220, rot=-8, sombra=0.35, color_sombra=(30, 70, 20))
    L.pieza("foto_hoja_rocio", 1880, 440, 220, rot=-30, sombra=0.35, color_sombra=(30, 70, 20))
    L.pieza("foto_manzana", 40, 1040, 150, sombra=0.35, color_sombra=(30, 70, 20))
    for x, y, r in [(300, 180, 30), (1560, 230, 34), (980, 1030, 28), (220, 700, 30), (1760, 720, 30)]:
        L.destello(x, y, r, (255, 255, 230))
    return L.guardar("T_Marco_Primavera")


def vector():
    L = Lienzo(1.5)
    # trazos y tramas Y2K
    L.semitono(0, 760, 520, H, (255, 60, 170), paso=20, rmax=7, alfa=150)
    L.semitono(1400, 0, W, 320, (40, 200, 255), paso=20, rmax=7, alfa=150)
    L.arco([-300, 640, 760, 1500], 270, 360, (40, 200, 255), 26)
    L.arco([-220, 720, 640, 1420], 265, 355, (255, 70, 170), 14)
    L.arco([1200, -500, 2300, 420], 90, 190, (130, 230, 40), 26)
    L.arco([1300, -420, 2200, 340], 95, 185, (255, 210, 30), 12)
    L.anillos(1780, 930, [60, 90, 120, 150], (40, 200, 255), 5)
    L.anillos(140, 150, [50, 80, 110], (255, 70, 170), 5)
    S = dict(color_sombra=(40, 20, 90), sombra=0.35)
    # abajo-izquierda
    L.pieza("diana_roja", 150, 930, 300, **S)
    L.pieza("estrella_amarilla", 360, 1000, 220, rot=-12, **S)
    L.pieza("espiral_cromo", 80, 700, 170, **S)
    L.pieza("orbe_cromo", 520, 1020, 170, **S)
    L.pieza("estrella_rosa", 330, 800, 130, rot=20, **S)
    L.pieza("destello_cromo", 640, 930, 120, sombra=0)
    # arriba-derecha
    L.pieza("diana_aqua", 1780, 150, 300, **S)
    L.pieza("estrella_cromo", 1550, 80, 220, rot=10, **S)
    L.pieza("espiral_lima", 1860, 380, 170, **S)
    L.pieza("estrella_aqua4", 1400, 200, 130, sombra=0)
    L.pieza("orbe_cromo", 1600, 270, 120, **S)
    # arriba-izquierda / abajo-derecha
    L.pieza("estrella_amarilla", 300, 90, 160, rot=15, **S)
    L.pieza("espiral_rosa", 60, 330, 140, **S)
    L.pieza("destello_cromo", 520, 60, 110, sombra=0)
    L.pieza("estrella_rosa", 1820, 960, 220, rot=-14, **S)
    L.pieza("espiral_cromo", 1580, 1010, 150, **S)
    L.pieza("diana_roja", 1400, 1040, 120, **S)
    L.pieza("destello_cromo", 1880, 700, 120, sombra=0)
    L.pieza("estrella_aqua4", 760, 1040, 80, sombra=0)
    L.pieza("estrella_amarilla", 1180, 40, 70, rot=8, sombra=0.25)
    L.pieza("foto_cd", 1100, 1030, 170, rot=-12, sombra=0.3, color_sombra=(40, 20, 90))
    L.pieza("foto_nota_doble", 1880, 220, 170, rot=10, sombra=0.3, color_sombra=(40, 20, 90))
    L.pieza("foto_nota_cromo", 750, 60, 140, rot=-14, sombra=0.3, color_sombra=(40, 20, 90))
    for x, y, r in [(240, 880, 40), (1700, 60, 46), (980, 30, 26), (1900, 560, 30)]:
        L.destello(x, y, r)
    return L.guardar("T_Marco_Vector")


def dark_aero():
    L = Lienzo()
    L.vineta((0, 0, 0), 0.7, interior=(0.28, 0.24), suavidad=200)
    L.arco([-400, 700, 900, 1600], 280, 350, (130, 255, 30), 4, brillo=False)
    L.arco([1100, -600, 2400, 380], 100, 170, (130, 255, 30), 4, brillo=False)
    S = dict(color_sombra=(0, 0, 0), sombra=0.65)
    # abajo-izquierda: pila de cubos
    L.pieza("barra_negra", 280, 1030, 420, rot=4, **S)
    L.pieza("cubos_negros_pila", 110, 860, 400, **S)
    L.pieza("cubo_negro_1", 340, 900, 230, rot=8, **S)
    L.pieza("orbe_negro", 520, 1010, 190, **S)
    L.pieza("cubo_negro_3", 60, 590, 170, rot=-12, **S)
    L.pieza("piramide_negra", 660, 1050, 130, **S)
    # arriba-derecha
    L.pieza("cubo_negro_2", 1800, 110, 300, rot=-6, **S)
    L.pieza("portal_dark", 1580, 120, 260, rot=8, **S)
    L.pieza("cubo_negro_1", 1860, 360, 220, rot=20, **S)
    L.pieza("orbe_negro_vidrio", 1400, 60, 150, **S)
    L.pieza("barra_negra", 1650, 300, 220, rot=40, **S)
    # esquinas opuestas
    L.pieza("cubo_negro_3", 100, 110, 220, rot=12, **S)
    L.pieza("orbe_negro", 290, 60, 140, **S)
    L.pieza("piramide_negra", 50, 300, 120, rot=-8, **S)
    L.pieza("cubos_negros_pila", 1820, 940, 300, espejo=True, **S)
    L.pieza("orbe_negro_vidrio", 1600, 1020, 170, **S)
    L.pieza("cubo_negro_2", 1440, 1050, 120, rot=-20, **S)
    L.pieza("foto_monitor", 1640, 900, 300, rot=-4, sombra=0.6, color_sombra=(0, 0, 0))
    L.pieza("foto_clave_sol", 480, 860, 170, rot=10, sombra=0.5, color_sombra=(0, 0, 0))
    for x, y, r in [(400, 830, 36), (1700, 230, 40), (220, 30, 30), (1780, 800, 34), (600, 960, 22)]:
        L.destello(x, y, r, (220, 255, 200))
    return L.guardar("T_Marco_DarkAero")


def evil():
    """Frutiger Evil: humo negro, murciélagos, meteoro, líquido rojo, esqueletos de pez, monitor en llamas."""
    L = Lienzo(1.5)
    L.degradado_borde([(70, 45, 20), (110, 80, 30), (60, 35, 20)], "arriba", 230, 0.85)
    L.degradado_borde([(170, 0, 10), (230, 20, 20), (150, 0, 15)], "abajo", 230, 0.95)
    L.vineta((40, 5, 5), 0.6, interior=(0.28, 0.24), suavidad=220)
    F = dict(color_sombra=(0, 0, 0), sombra=0.45)
    # humo negro en las esquinas de arriba (detrás)
    L.pieza("foto_humo_negro_2", 160, 110, 520, rot=70, sombra=0)
    L.pieza("foto_humo_negro_1", 560, 40, 460, rot=95, sombra=0)
    L.pieza("foto_humo_negro_3", 1760, 120, 540, rot=-70, sombra=0)
    L.pieza("foto_humo_negro_2", 1300, 30, 420, rot=-95, sombra=0)
    L.pieza("humo_2", 40, 520, 320, rot=90, sombra=0)
    # meteoro cruzando arriba-derecha
    L.pieza("foto_meteoro", 1500, 230, 600, espejo=True, sombra=0)
    # murciélagos (foto) arriba-izquierda y a la derecha
    L.pieza("foto_murcielago_abierto", 330, 200, 380, rot=-6, **F)
    L.pieza("foto_murcielago_arriba", 110, 330, 230, **F)
    L.pieza("foto_murcielago_planea", 700, 120, 220, rot=8, **F)
    L.pieza("foto_murcielago_lejos", 1080, 60, 120, **F)
    L.pieza("foto_murcielago_lejos", 1880, 520, 120, espejo=True, **F)
    L.pieza("foto_murcielago_planea", 1820, 360, 200, espejo=True, rot=-10, **F)
    # abajo: mar de líquido rojo con esqueletos de pez
    L.pieza("foto_liquido_ola", 80, 820, 460, **F)
    L.pieza("foto_esqueleto_pirana", 420, 880, 330, rot=-4, **F)
    L.pieza("foto_esqueleto_pez", 330, 1020, 290, rot=4, espejo=True, **F)
    L.pieza("foto_liquido_corona", 760, 1030, 230, **F)
    L.pieza("charco_rojo", 1060, 1060, 160, sombra=0.4, color_sombra=(0, 0, 0))
    # abajo-derecha: globo rojo y monitor en llamas
    L.pieza("foto_globo_rojo", 1780, 760, 330, halo=(255, 30, 30), halo_r=36, **F)
    L.pieza("foto_llama_1", 1560, 820, 330, rot=-8, sombra=0)
    L.pieza("foto_monitor", 1640, 900, 400, rot=4, **F)
    L.pieza("foto_llama_2", 1680, 860, 340, rot=6, sombra=0, opacidad=0.85)
    L.pieza("foto_liquido_ola", 1880, 950, 360, espejo=True, **F)
    L.pieza("foto_liquido_goteo", 1350, 980, 220, rot=180, **F)
    L.pieza("foto_esqueleto_pez", 1420, 1050, 150, rot=-6, **F)
    L.pieza("cubo_negro_rojo", 560, 1060, 130, sombra=0.5, color_sombra=(0, 0, 0))
    L.pieza("orbe_rojo", 1250, 1040, 100, halo=(200, 0, 30))
    for x, y, r in [(1700, 760, 34)]:
        L.destello(x, y, r, (255, 170, 110))
    return L.guardar("T_Marco_Evil")


TEMAS = [("Vidrio", vidrio), ("Burbujas", burbujas), ("Aurora", aurora), ("Primavera", primavera),
         ("Vector", vector), ("DarkAero", dark_aero), ("Evil", evil)]


def vista_previa(marcos):
    muestra = Image.open(os.path.join(MARCOS, "T_Marco_Muestra.png")).convert("RGBA").resize((W, H), Image.BICUBIC)
    tw, th = 640, 360
    hoja = Image.new("RGB", (tw * 2 + 30, (th + 40) * ((len(marcos) + 1) // 2) + 10), (24, 28, 36))
    d = ImageDraw.Draw(hoja)
    for i, (nombre, im) in enumerate(marcos):
        comp = Image.alpha_composite(muestra, im).resize((tw, th), Image.LANCZOS)
        x, y = 10 + (i % 2) * (tw + 10), 10 + (i // 2) * (th + 40)
        hoja.paste(comp.convert("RGB"), (x, y))
        d.text((x + 4, y + th + 6), nombre, fill=(230, 240, 255))
    ruta = os.path.join(RECORTES, "_vista_previa.png")
    hoja.save(ruta)
    print("VISTA", ruta)


if __name__ == "__main__":
    hechos = []
    for nombre, f in TEMAS:
        if SOLO and nombre not in SOLO:
            continue
        hechos.append((nombre, f()))
    if "--vista" in args:
        vista_previa(hechos)

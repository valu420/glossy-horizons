# Texturas de la piscina tropical del Hub (Assets/_Project/Shared/Textures/Piscina):
#   T_Piscina_Arena(+_Normal)   arena blanca de playa
#   T_Piscina_Mosaico(+_Normal) mosaico de teselas turquesa y blancas (fondo y paredes)
#   T_Piscina_Causticas         luz del sol en el fondo (redes brillantes), se mueve en el juego
#   T_Piscina_Ondas_Normal      ondulitas del agua (normal map que se desplaza: brillos que bailan)
#   T_Palmera_Tronco, T_Palmera_Hoja   corteza anillada y degradado de la penca
# Todas se repiten sin costuras. Uso: python ArteFuente/Piscina/generar_piscina.py
import os
import numpy as np
from PIL import Image

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TEX = os.path.join(RAIZ, "Assets/_Project/Shared/Textures/Piscina")


def ruido(n, celdas, semilla):
    r = np.random.default_rng(semilla).random((celdas, celdas))
    t = np.linspace(0, celdas, n, endpoint=False)
    i0 = np.floor(t).astype(int); f = t - i0; f = f * f * (3 - 2 * f); i1 = (i0 + 1) % celdas
    a = r[i0][:, i0]; b = r[i0][:, i1]; c = r[i1][:, i0]; d = r[i1][:, i1]
    fx = f[None, :]; fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fractal(n, celdas, semilla, oct=4):
    s = 0; amp = 1; tot = 0
    for o in range(oct):
        s = s + ruido(n, celdas * 2 ** o, semilla + o) * amp; tot += amp; amp *= 0.5
    return s / tot


def normal(alto, fuerza):
    dy = (np.roll(alto, -1, 0) - np.roll(alto, 1, 0)) * 0.5
    dx = (np.roll(alto, -1, 1) - np.roll(alto, 1, 1)) * 0.5
    nx, ny, nz = -dx * fuerza, dy * fuerza, np.ones_like(alto)
    l = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
    return np.stack([nx / l, ny / l, nz / l], -1) * 0.5 + 0.5


def guardar(nombre, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEX, nombre + ".png"))


def arena(n=512):
    g = np.random.default_rng(5).random((n, n))
    s = fractal(n, 6, 10)
    y = np.arange(n)[:, None]
    ondas = np.sin((y + fractal(n, 3, 20) * 50) * (2 * np.pi / 26)) * 0.5 + 0.5
    base = np.array([0.99, 0.96, 0.9])
    col = base * (0.9 + 0.08 * s[..., None] + 0.06 * g[..., None] - 0.04 * ondas[..., None])
    return col, 0.5 * ondas + 0.3 * s + 0.2 * g


def mosaico(n=512, teselas=16):
    """Teselas de vidrio: turquesas de varios tonos con algunas blancas, juntas claras."""
    rng = np.random.default_rng(9)
    t = n // teselas
    col = np.zeros((n, n, 3)); alto = np.zeros((n, n))
    tonos = [np.array(c) for c in [(0.25, 0.78, 0.86), (0.33, 0.85, 0.9), (0.18, 0.66, 0.8), (0.45, 0.9, 0.92), (0.9, 0.97, 0.98)]]
    yy, xx = np.mgrid[0:t, 0:t]
    borde = np.minimum(np.minimum(xx, t - 1 - xx), np.minimum(yy, t - 1 - yy)).astype(float)
    bisel = np.clip(borde / 3.0, 0, 1)
    for i in range(teselas):
        for j in range(teselas):
            c = tonos[rng.choice(5, p=[0.3, 0.25, 0.2, 0.15, 0.1])] * rng.uniform(0.94, 1.05)
            brillo = 1 + 0.08 * (1 - yy / t)
            col[i * t:(i + 1) * t, j * t:(j + 1) * t] = c * brillo[..., None] * (0.75 + 0.25 * bisel[..., None]) + (1 - bisel[..., None]) * 0.2
            alto[i * t:(i + 1) * t, j * t:(j + 1) * t] = bisel
    return col, alto


def causticas(n=512):
    """Red de luz (como el sol en el fondo de una piscina): bordes de celdas de Voronoi deformadas, repetible."""
    rng = np.random.default_rng(3)
    pts = rng.random((26, 2)) * n
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    w = fractal(n, 4, 33) * 30
    xx = xx + w; yy = yy + np.roll(w, n // 3, 0)
    d1 = np.full((n, n), 1e9); d2 = np.full((n, n), 1e9)
    for p in pts:
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                d = np.sqrt((xx - p[0] - ox) ** 2 + (yy - p[1] - oy) ** 2)
                nd2 = np.where(d < d1, d1, np.minimum(d2, d))
                d1 = np.minimum(d1, d); d2 = nd2
    borde = d2 - d1
    luz = np.exp(-borde / 5.0) ** 1.3
    return np.clip(luz * 1.1, 0, 1)


def ondas_normal(n=512):
    yy, xx = np.mgrid[0:n, 0:n] / n * 2 * np.pi
    h = np.zeros((n, n))
    rng = np.random.default_rng(12)
    for _ in range(14):
        kx, ky = rng.integers(-6, 7), rng.integers(-6, 7)
        if kx == 0 and ky == 0: continue
        h += np.sin(kx * xx + ky * yy + rng.uniform(0, 6.3)) / np.hypot(kx, ky)
    h += fractal(n, 8, 40) * 0.8
    return normal(h, 4.0)


def tronco(n=256):
    y = np.arange(n)[:, None] / n; x = np.arange(n)[None, :] / n
    anillo = (np.sin(y * 2 * np.pi * 1) * 0.5 + 0.5) ** 6
    fibra = fractal(n, 16, 50, 3)
    base = np.array([0.6, 0.5, 0.38])
    col = base * (0.75 + 0.3 * fibra[..., None]) * (1 - 0.35 * anillo[..., None]) * (1 + 0.04 * np.sin(x * 2 * np.pi * 7)[..., None])
    return col


def hoja(n=256):
    v = np.arange(n)[:, None] / n
    u = np.arange(n)[None, :] / n
    oscuro = np.array([0.08, 0.36, 0.08]); claro = np.array([0.42, 0.78, 0.16])
    mezcla = np.clip(v * 1.2, 0, 1)[..., None]
    col = oscuro * (1 - mezcla) + claro * mezcla
    nervio = np.exp(-((u - 0.5) / 0.06) ** 2)[..., None]
    col = col * (1 - 0.25 * nervio) + np.array([0.75, 0.85, 0.35]) * 0.25 * nervio
    col = col * (0.92 + 0.08 * fractal(n, 8, 60, 3)[..., None])
    return np.broadcast_to(col, (n, n, 3))


def main():
    os.makedirs(TEX, exist_ok=True)
    c, a = arena(); guardar("T_Piscina_Arena", c); guardar("T_Piscina_Arena_Normal", normal(a, 1.5))
    c, a = mosaico(); guardar("T_Piscina_Mosaico", c); guardar("T_Piscina_Mosaico_Normal", normal(a, 2.5))
    l = causticas(); guardar("T_Piscina_Causticas", np.stack([l * 0.85, l, l], -1))
    guardar("T_Piscina_Ondas_Normal", ondas_normal())
    guardar("T_Palmera_Tronco", tronco())
    guardar("T_Palmera_Hoja", hoja())
    print("[Piscina] texturas listas")


if __name__ == "__main__":
    main()

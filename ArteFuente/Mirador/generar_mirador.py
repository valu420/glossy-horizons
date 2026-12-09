# Genera los recursos del mirador del Hub:
#   - Assets/_Project/Shared/Textures/Mirador/T_Mirador_Tablones.png (+ _Normal): tablones de madera
#     encerada, con veta, nudos, juntas escalonadas y ranuras entre tablas.
#   - Assets/_Project/Shared/Audio/Delfines/*.wav: silbidos, risa, clics y chapuzón de los delfines
#     (sintetizados: no hay grabaciones con derechos de por medio).
# Uso:  python ArteFuente/Mirador/generar_mirador.py
import os, wave
import numpy as np
from PIL import Image

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TEX = os.path.join(RAIZ, "Assets/_Project/Shared/Textures/Mirador")
AUD = os.path.join(RAIZ, "Assets/_Project/Shared/Audio/Delfines")
rng = np.random.default_rng(20261209)


# ------------------------------------------------------------------ ruido
def ruido_suave(h, w, celdas_y, celdas_x, semilla):
    """Ruido de valor interpolado (se repite en los bordes: la textura es continua)."""
    r = np.random.default_rng(semilla).random((celdas_y, celdas_x))
    y = np.linspace(0, celdas_y, h, endpoint=False)
    x = np.linspace(0, celdas_x, w, endpoint=False)
    y0 = np.floor(y).astype(int); x0 = np.floor(x).astype(int)
    fy = y - y0; fx = x - x0
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    y1 = (y0 + 1) % celdas_y; x1 = (x0 + 1) % celdas_x
    a = r[y0][:, x0]; b = r[y0][:, x1]; c = r[y1][:, x0]; d = r[y1][:, x1]
    fx = fx[None, :]; fy = fy[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fractal(h, w, cy, cx, semilla, octavas=4):
    s = np.zeros((h, w)); amp = 1.0; tot = 0.0
    for o in range(octavas):
        s += ruido_suave(h, w, cy * 2 ** o, cx * 2 ** o, semilla + o) * amp
        tot += amp; amp *= 0.5
    return s / tot


# ------------------------------------------------------------------ tablones
def tablones(n=1024, tablas=8):
    ancho = n // tablas
    alto_v = np.zeros((n, n))            # relieve (para el normal map)
    color = np.zeros((n, n, 3))
    y = np.arange(n)[:, None]; x = np.arange(n)[None, :]

    # veta: líneas a lo largo de la tabla (eje y), deformadas por ruido
    deforma = fractal(n, n, 8, 64, 3) * 18.0
    for t in range(tablas):
        x0 = t * ancho
        cols = slice(x0, x0 + ancho)
        # cada tabla: su propio tono (miel / teca), y dos o tres trozos con juntas escalonadas
        tono = np.array([0.74, 0.50, 0.29]) * rng.uniform(0.86, 1.1) + rng.uniform(-0.03, 0.03, 3)
        cortes = sorted(set([0, n] + list((rng.uniform(0.2, 0.8, 2) * n + t * 157) % n)))
        xs = np.arange(x0, x0 + ancho)[None, :] - x0
        veta = np.sin((xs + deforma[:, cols]) * (2 * np.pi / rng.uniform(9, 15)) + fractal(n, ancho, 4, 3, 11 + t) * 6) * 0.5 + 0.5
        veta = veta ** 3
        fibra = fractal(n, ancho, 64, 6, 40 + t, 3)
        base = tono[None, None, :] * (0.82 + 0.22 * fibra[..., None]) * (1 - 0.18 * veta[..., None])
        # cada trozo de tabla un poco distinto
        for i in range(len(cortes) - 1):
            a, b = int(cortes[i]), int(cortes[i + 1])
            base[a:b] *= rng.uniform(0.9, 1.08)
            alto_v[max(a - 2, 0):a + 2, cols] = -1.0               # junta entre trozos
        # nudos
        for _ in range(rng.integers(0, 3)):
            ky, kx = rng.uniform(0, n), rng.uniform(0.25, 0.75) * ancho
            yy = (y - ky); xx = (xs - kx)
            d = np.sqrt((yy / 2.4) ** 2 + xx ** 2)
            nudo = np.exp(-(d / rng.uniform(5, 9)) ** 2)
            anillos = (np.sin(d * 1.3) * 0.5 + 0.5) * np.exp(-(d / 22) ** 2)
            base *= (1 - 0.45 * nudo[..., None] - 0.12 * anillos[..., None])
        color[:, cols] = base
        # bisel y ranura entre tablas
        borde = np.minimum(xs, ancho - 1 - xs).astype(float)
        bisel = np.clip(borde / 5.0, 0, 1)
        alto_v[:, cols] = np.minimum(alto_v[:, cols], np.where(bisel < 1, bisel - 1.0, 0.0))
        color[:, cols] *= (0.35 + 0.65 * bisel)[..., None]
    alto_v = np.clip(alto_v, -1, 0) + 1                   # 0 = ranura, 1 = superficie
    color *= (0.5 + 0.5 * np.clip(alto_v * 1.4, 0, 1))[..., None]   # ranuras y juntas oscuras
    color = np.clip(color, 0, 1)
    # barniz: un poco más claro donde da la luz de la veta
    return color, alto_v


def arena_tex(n=512):
    """Arena clara de playa: granos, ondulitas del viento y alguna conchita."""
    grano = np.random.default_rng(77).random((n, n))
    suave = fractal(n, n, 6, 6, 90)
    y = np.arange(n)[:, None]; x = np.arange(n)[None, :]
    ondas = np.sin((y + fractal(n, n, 3, 3, 95) * 40) * (2 * np.pi / 22)) * 0.5 + 0.5
    alto = 0.55 * ondas + 0.3 * suave + 0.15 * grano
    base = np.array([0.97, 0.89, 0.72])
    color = base[None, None, :] * (0.86 + 0.12 * suave[..., None] + 0.08 * grano[..., None] - 0.05 * ondas[..., None])
    r2 = np.random.default_rng(78)
    for _ in range(14):                      # conchitas y piedritas
        cy, cx, rr = r2.uniform(0, n), r2.uniform(0, n), r2.uniform(2, 4.5)
        dy = np.minimum(np.abs(y - cy), n - np.abs(y - cy)); dx = np.minimum(np.abs(x - cx), n - np.abs(x - cx))
        m = np.exp(-((dx ** 2 + dy ** 2) / (rr ** 2)) ** 2)
        tono = np.array([1.0, 0.9, 0.86]) if r2.random() < 0.6 else np.array([0.72, 0.68, 0.64])
        color = color * (1 - m[..., None]) + tono[None, None, :] * m[..., None]
        alto = alto + m * 0.6
    return np.clip(color, 0, 1), alto


def normal_desde_alto(alto, fuerza=3.0):
    dy, dx = np.gradient(alto)
    nx, ny = -dx * fuerza, dy * fuerza
    nz = np.ones_like(alto)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / l * 0.5 + 0.5, ny / l * 0.5 + 0.5, nz / l * 0.5 + 0.5], -1)


# ------------------------------------------------------------------ sonidos
F = 44100


def guardar_wav(nombre, s):
    s = s / max(1e-6, np.max(np.abs(s))) * 0.85
    datos = (s * 32767).astype(np.int16)
    with wave.open(os.path.join(AUD, nombre), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(F); w.writeframes(datos.tobytes())


def envolvente(n, ataque=0.01, caida=0.08):
    t = np.arange(n) / F
    e = np.minimum(1, t / ataque) * np.minimum(1, (n / F - t) / caida)
    return np.clip(e, 0, 1)


def silbido(contorno, dur, vibrato=18.0, prof=120.0):
    """Silbido tonal: la frecuencia sigue un contorno (lista de puntos) con vibrato y armónicos suaves."""
    n = int(dur * F); t = np.arange(n) / F
    pts = np.array(contorno, dtype=float)
    f = np.interp(t / dur, np.linspace(0, 1, len(pts)), pts)
    f = f + prof * np.sin(2 * np.pi * vibrato * t) * np.minimum(1, t / 0.1)
    fase = 2 * np.pi * np.cumsum(f) / F
    s = np.sin(fase) + 0.28 * np.sin(2 * fase) + 0.1 * np.sin(3 * fase)
    s *= 0.85 + 0.15 * np.sin(2 * np.pi * 5 * t)
    return s * envolvente(n, 0.03, 0.12)


def clics(dur, desde=18, hasta=90):
    """Tren de clics de ecolocalización que se acelera."""
    n = int(dur * F); s = np.zeros(n); t = 0.0
    while t < dur - 0.01:
        u = t / dur
        i = int(t * F)
        largo = int(0.0016 * F)
        k = np.arange(largo)
        s[i:i + largo] += np.sin(2 * np.pi * 4200 * k / F) * np.exp(-k / (0.0004 * F)) * (0.6 + 0.4 * rng.random())
        t += 1.0 / (desde + (hasta - desde) * u)
    return s


def risa(dur=1.1):
    """"Risa" de delfín: pulsos rápidos con tono (eee-eee-eee), subiendo y bajando."""
    n = int(dur * F); s = np.zeros(n)
    pulsos = 9
    for p in range(pulsos):
        a = int(p / pulsos * n); largo = int(0.085 * F)
        largo = min(largo, n - a)
        k = np.arange(largo); u = p / (pulsos - 1)
        f0 = 1900 + 700 * np.sin(u * np.pi) + rng.uniform(-120, 120)
        fase = 2 * np.pi * np.cumsum(f0 + 600 * k / largo) / F
        tono = np.sin(fase) + 0.35 * np.sign(np.sin(fase * 0.5)) * 0.3
        zumbido = (np.sin(2 * np.pi * 140 * k / F) > 0) * 0.5 + 0.5     # pulsado (rasposo)
        e = np.sin(np.pi * k / largo) ** 0.7
        s[a:a + largo] += tono * zumbido * e
    return s


def chapuzon(dur=0.9):
    """Chapuzón: golpe de agua (ruido filtrado) y burbujitas que suben de tono."""
    n = int(dur * F); t = np.arange(n) / F
    ruido = rng.standard_normal(n)
    lp = np.zeros(n); a = 0.0
    for i in range(n):          # filtro de un polo, más oscuro al final
        c = 0.35 * np.exp(-t[i] * 3) + 0.04
        a += (ruido[i] - a) * c; lp[i] = a
    golpe = lp * np.exp(-t * 6) * np.minimum(1, t / 0.004)
    burb = np.zeros(n)
    for _ in range(14):
        i = int(rng.uniform(0.05, 0.7) * F); largo = int(0.05 * F)
        if i + largo > n: continue
        k = np.arange(largo); f0 = rng.uniform(500, 1400)
        burb[i:i + largo] += np.sin(2 * np.pi * np.cumsum(f0 * (1 + k / largo * 1.6)) / F) * np.exp(-k / (0.012 * F)) * 0.25
    return golpe * 3 + burb


def main():
    os.makedirs(TEX, exist_ok=True); os.makedirs(AUD, exist_ok=True)
    color, alto = tablones()
    Image.fromarray((color * 255).astype(np.uint8)).save(os.path.join(TEX, "T_Mirador_Tablones.png"))
    Image.fromarray((normal_desde_alto(alto) * 255).astype(np.uint8)).save(os.path.join(TEX, "T_Mirador_Tablones_Normal.png"))
    arena, alto_a = arena_tex()
    Image.fromarray((arena * 255).astype(np.uint8)).save(os.path.join(TEX, "T_Mirador_Arena.png"))
    Image.fromarray((normal_desde_alto(alto_a, 1.2) * 255).astype(np.uint8)).save(os.path.join(TEX, "T_Mirador_Arena_Normal.png"))

    guardar_wav("Delfin_Silbido1.wav", silbido([3400, 5200, 6400, 5400], 0.75))
    guardar_wav("Delfin_Silbido2.wav", silbido([5800, 4100, 4500, 6700], 0.9, vibrato=11, prof=160))
    guardar_wav("Delfin_Silbido3.wav", np.concatenate([silbido([3900, 5900], 0.32), np.zeros(int(0.06 * F)), silbido([4300, 6400, 4700], 0.42)]))
    guardar_wav("Delfin_Risa.wav", risa())
    guardar_wav("Delfin_Clics.wav", clics(0.9))
    guardar_wav("Delfin_Chapuzon.wav", chapuzon())
    # más variedad: silbidos con contornos al azar (subidas, bajadas, ondulados) y otra risa
    for i in range(4, 10):
        pts = list(rng.uniform(3200, 7200, rng.integers(3, 6)))
        guardar_wav(f"Delfin_Silbido{i}.wav", silbido(pts, rng.uniform(0.45, 1.0), vibrato=rng.uniform(8, 22), prof=rng.uniform(60, 220)))
    guardar_wav("Delfin_Risa2.wav", risa(0.8))
    guardar_wav("Delfin_Clics2.wav", clics(0.6, 30, 140))

    # charla de fondo en bucle (24 s): varios delfines silbando, riendo y haciendo clics, encimados,
    # sobre el rumor suave del agua. Lo que se pasa del final vuelve al principio: el bucle no se nota.
    largo = int(24 * F)
    fondo = np.zeros(largo)
    t = 0.0
    while t < 24.0:
        tipo = rng.random()
        if tipo < 0.55:
            pts = list(rng.uniform(3000, 7400, rng.integers(2, 6)))
            s_ = silbido(pts, rng.uniform(0.3, 1.1), vibrato=rng.uniform(6, 22), prof=rng.uniform(40, 240)) * rng.uniform(0.35, 0.8)
        elif tipo < 0.75:
            s_ = risa(rng.uniform(0.6, 1.1)) * rng.uniform(0.3, 0.6)
        else:
            s_ = clics(rng.uniform(0.4, 1.0), rng.uniform(12, 30), rng.uniform(60, 150)) * rng.uniform(0.3, 0.6)
        s_ = s_ / max(1e-6, np.max(np.abs(s_))) * rng.uniform(0.3, 0.75)
        i0 = int(t * F)
        idx = (np.arange(len(s_)) + i0) % largo
        fondo[idx] += s_
        t += rng.uniform(0.25, 1.1)
    agua = rng.standard_normal(largo)
    lp = np.zeros(largo); a_ = 0.0
    for k in range(largo):
        a_ += (agua[k] - a_) * 0.02; lp[k] = a_
    lp = lp / max(1e-6, np.max(np.abs(lp))) * 0.12 * (0.7 + 0.3 * np.sin(2 * np.pi * np.arange(largo) / largo * 3))
    guardar_wav("Delfin_Ambiente.wav", fondo / max(1e-6, np.max(np.abs(fondo))) * 0.8 + lp)

    print("[Mirador] texturas y sonidos listos")


if __name__ == "__main__":
    main()

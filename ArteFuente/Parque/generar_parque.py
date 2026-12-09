# Recursos del parque Frutiger Aero (Zona_Juegos):
#   Shared/Textures/Parque/T_Planeta_Vidrio.png   degradado del globo (cian arriba, azul profundo abajo, brillo)
#   Shared/Textures/Parque/T_Parque_Piso.png      piso circular de la plaza (UV 0..1 = todo el disco):
#       perla blanca con juntas radiales, anillo de vidrio aqua alrededor de la fuente, banda de burbujas
#       y un camino aqua cerca del borde.
#   Shared/Audio/Parque/Fuente_Agua.wav          agua cayendo en la pileta (bucle sin cortes)
# Uso: python ArteFuente/Parque/generar_parque.py
import os, wave
import numpy as np
from PIL import Image

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TEX = os.path.join(RAIZ, "Assets/_Project/Shared/Textures/Parque")
AUD = os.path.join(RAIZ, "Assets/_Project/Shared/Audio/Parque")
rng = np.random.default_rng(14)


def guardar(nombre, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEX, nombre + ".png"))


def planeta(n=512):
    v = np.linspace(1, 0, n)[:, None]           # v = 1 arriba (polo norte)
    u = np.linspace(0, 1, n)[None, :]
    arriba = np.array([0.35, 0.85, 1.0]); medio = np.array([0.08, 0.48, 0.95]); abajo = np.array([0.02, 0.2, 0.62])
    t = v[..., None]
    col = np.where(t > 0.5, medio + (arriba - medio) * (np.clip(t - 0.5, 0, 1) * 2) ** 1.3, abajo + (medio - abajo) * (np.clip(t, 0, 0.5) * 2) ** 0.8)
    col = col * (0.96 + 0.04 * np.sin(u * np.pi * 8)[..., None])
    return np.broadcast_to(col, (n, n, 3))


def piso(n=2048, R=24.0):
    yy, xx = np.mgrid[0:n, 0:n]
    x = (xx + 0.5) / n * 2 - 1; y = (yy + 0.5) / n * 2 - 1
    r = np.sqrt(x * x + y * y) * R                  # metros desde el centro
    a = np.arctan2(y, x)
    perla = np.array([0.96, 0.98, 1.0]); aqua = np.array([0.45, 0.88, 0.96]); aquaO = np.array([0.2, 0.7, 0.88])
    lima = np.array([0.7, 0.95, 0.4])
    col = (np.zeros((n, n, 3), np.float32) + perla).astype(np.float32)
    # brillo perlado suave
    col *= (0.97 + 0.03 * np.cos(r * 0.6))[..., None]
    # juntas: anillos cada 1.5 m y radiales (más juntas mientras más afuera)
    anillo = np.abs(((r + 0.75) % 1.5) - 0.75)
    nrad = np.where(r < 8, 24, np.where(r < 16, 48, 72))
    radial = np.abs(((a / (2 * np.pi) * nrad) % 1) - 0.5) * (2 * np.pi * r / nrad)
    junta = np.exp(-(np.minimum(anillo, radial) / 0.025) ** 2)
    col = col * (1 - 0.18 * junta[..., None])
    # anillo de vidrio aqua alrededor de la fuente (5.3 - 7 m), con reflejo
    m = ((r > 5.3) & (r < 7.0)).astype(float)
    grad = np.clip((r - 5.3) / 1.7, 0, 1)
    vidrio = aquaO + (aqua - aquaO) * (0.5 + 0.5 * np.cos(grad * np.pi * 2))[..., None]
    col = col * (1 - m[..., None]) + vidrio * m[..., None]
    filo = np.exp(-((r - 5.3) / 0.06) ** 2) + np.exp(-((r - 7.0) / 0.06) ** 2)
    col = col + filo[..., None] * 0.35
    # banda de burbujas (8 - 9.6 m): círculos de vidrio de varios tamaños
    for _ in range(170):
        ang = rng.uniform(0, 2 * np.pi); rad = rng.uniform(8.2, 9.4); s = rng.uniform(0.12, 0.38)
        cx, cy = np.cos(ang) * rad / R, np.sin(ang) * rad / R
        # solo el recuadro de la burbuja (ahorra memoria)
        px, py = int((cx + 1) / 2 * n), int((cy + 1) / 2 * n); w = int(s / R * n / 2 * 1.3) + 3
        y0, y1, x0, x1 = max(py - w, 0), min(py + w, n), max(px - w, 0), min(px + w, n)
        sx, sy = x[y0:y1, x0:x1], y[y0:y1, x0:x1]
        d = np.sqrt((sx - cx) ** 2 + (sy - cy) ** 2) * R
        anillo_b = np.exp(-((d - s) / 0.03) ** 2) * 0.6 + np.clip(1 - d / s, 0, 1) * 0.25
        brillo = np.exp(-(((sx - cx + s / R * 0.35) ** 2 + (sy - cy - s / R * 0.35) ** 2) * R * R) / (s * 0.15) ** 2)
        c = col[y0:y1, x0:x1]
        col[y0:y1, x0:x1] = c * (1 - anillo_b[..., None] * 0.25) + np.stack([anillo_b * 0.1, anillo_b * 0.25, anillo_b * 0.3], -1) + brillo[..., None] * 0.5
    # camino aqua junto al borde (19.5 - 21.5 m) con onda lima a un lado
    m = ((r > 19.5) & (r < 21.5)).astype(float)
    col = col * (1 - m[..., None]) + (aqua * (0.92 + 0.08 * np.cos(a * 36))[..., None]) * m[..., None]
    onda = np.exp(-((r - (18.9 + 0.35 * np.sin(a * 9))) / 0.16) ** 2)
    col = col * (1 - onda[..., None] * 0.6) + lima * onda[..., None] * 0.6
    col = np.clip(col, 0, 1)
    return col


def chorro(w=256, h=512):
    """Agua del chorro (tileable): vetas finas a lo largo (v) con espuma blanca; alfa variable.
    La textura se desplaza en v, así se ve correr el agua."""
    from scipy.ndimage import gaussian_filter
    r = rng.standard_normal((h, w))
    # vetas: ruido muy estirado a lo largo (sigma grande en v, pequeño en u), con envoltura periódica
    vetas = gaussian_filter(r, sigma=(28, 2.2), mode='wrap')
    vetas = (vetas - vetas.min()) / (vetas.max() - vetas.min())
    grumos = gaussian_filter(rng.standard_normal((h, w)), sigma=(6, 4), mode='wrap')
    grumos = (grumos - grumos.min()) / (grumos.max() - grumos.min())
    espuma = np.clip((vetas - 0.58) * 4.0, 0, 1) * (0.6 + 0.4 * grumos)
    base = np.array([0.42, 0.82, 1.0]); blanco = np.array([0.95, 0.99, 1.0])
    col = base + (blanco - base) * espuma[..., None]
    alfa = 0.55 + 0.45 * espuma + 0.1 * (vetas - 0.5)
    img = np.concatenate([col, np.clip(alfa, 0, 1)[..., None]], -1)
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(TEX, "T_Agua_Chorro.png"))


def fuente_wav(seg=16.0, F=44100):
    """Fuente relajante: rumor suave de agua cayendo en la pileta (ruido rosa filtrado, sin siseo) y
    muchas burbujitas (modelo de Minnaert: tono que sube y se apaga) que dan el gorgoteo tranquilo."""
    from scipy.signal import butter, sosfilt, sosfiltfilt
    n = int(seg * F); t = np.arange(n) / F
    # ruido rosa (1/f) suave
    blanco = rng.standard_normal(n)
    espectro = np.fft.rfft(blanco); f = np.fft.rfftfreq(n, 1 / F); f[0] = 1
    rosa = np.fft.irfft(espectro / np.sqrt(f), n)
    rumor = sosfiltfilt(butter(2, [180, 1600], 'bandpass', fs=F, output='sos'), rosa)
    rumor /= np.std(rumor)
    # leve vaivén lento, como el agua que cae (periodos que entran exactos en el bucle)
    vaiven = 0.85 + 0.1 * np.sin(2 * np.pi * t * 3 / seg) + 0.05 * np.sin(2 * np.pi * t * 7 / seg + 1)
    s = rumor * vaiven * 0.32
    # burbujas: sin(2pi f(t) t) e^(-t/tau), f sube un poco; más graves = más fuertes
    burb = np.zeros(n + F)
    for _ in range(int(seg * 55)):
        i0 = int(rng.uniform(0, n)); f0 = np.exp(rng.uniform(np.log(380), np.log(1500)))
        tau = rng.uniform(0.008, 0.022) * (700 / f0) ** 0.5
        L = int(tau * 6 * F); k = np.arange(L) / F
        fase = 2 * np.pi * np.cumsum(f0 * (1 + 0.6 * k / (tau * 6))) / F
        amp = rng.uniform(0.15, 0.5) * (700 / f0) ** 0.8
        burb[i0:i0 + L] += np.sin(fase) * np.exp(-k / tau) * amp
    burb[:F] += burb[n:n + F]                         # lo que pasa del final vuelve al principio: bucle sin corte
    burb = burb[:n]
    s = s + burb * 0.55
    # quitar agudos ásperos y graves molestos
    s = sosfilt(butter(2, 4200, 'lowpass', fs=F, output='sos'), s)
    s = sosfilt(butter(1, 90, 'highpass', fs=F, output='sos'), s)
    # cruce suave para el bucle (el filtro dejó cola al principio)
    cruce = int(0.4 * F); w = np.linspace(0, 1, cruce)
    s[:cruce] = s[:cruce] * w + s[-cruce:] * (1 - w); s = s[:-cruce]
    s = s / np.max(np.abs(s)) * 0.7
    with wave.open(os.path.join(AUD, "Fuente_Agua.wav"), "wb") as wv:
        wv.setnchannels(1); wv.setsampwidth(2); wv.setframerate(F); wv.writeframes((s * 32767).astype(np.int16).tobytes())


def main():
    import sys
    os.makedirs(TEX, exist_ok=True); os.makedirs(AUD, exist_ok=True)
    partes = sys.argv[1:] or ["planeta", "piso", "chorro"]     # "sonido" ya no: la fuente usa una grabación real (preparar_sonido_fuente.py)
    if "planeta" in partes: guardar("T_Planeta_Vidrio", planeta())
    if "piso" in partes: guardar("T_Parque_Piso", piso())
    if "chorro" in partes: chorro()
    if "sonido" in partes: fuente_wav()
    print("[Parque] listo:", ", ".join(partes))


if __name__ == "__main__":
    main()

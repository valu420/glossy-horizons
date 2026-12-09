# Recursos del océano del Hub:
#   Shared/Textures/Oceano/T_Fondo_Arena(+_Normal).png   arena del fondo con ondulaciones (repetible)
#   Shared/Audio/Oceano/Orca_Llamado_1..6.wav            llamados de orca (pulsados, con armónicos, eco de agua)
#   Shared/Audio/Oceano/Orca_Resoplido_1..2.wav          resoplido al salir a respirar
# Uso: python ArteFuente/Oceano/generar_oceano.py
import os, wave
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.signal import butter, sosfilt, fftconvolve

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
TEX = os.path.join(RAIZ, "Assets/_Project/Shared/Textures/Oceano")
AUD = os.path.join(RAIZ, "Assets/_Project/Shared/Audio/Oceano")
F = 44100
rng = np.random.default_rng(9)


# ------------------------------------------------------------------ arena del fondo
def arena(n=1024):
    def ruido(sigma):
        r = gaussian_filter(rng.standard_normal((n, n)), sigma, mode='wrap')
        return (r - r.min()) / (r.max() - r.min())
    y, x = np.mgrid[0:n, 0:n] / n
    # ondulaciones de arena (ripples) que se curvan un poco, repetibles
    fase = 2 * np.pi * (6 * y + 0.6 * np.sin(2 * np.pi * x) + 0.35 * ruido(40) * 2)
    rizos = 0.5 + 0.5 * np.sin(fase)
    alto = rizos * 0.6 + ruido(3) * 0.25 + ruido(12) * 0.15
    base = np.array([0.93, 0.89, 0.78]); claro = np.array([1.0, 0.98, 0.92]); sombra = np.array([0.8, 0.76, 0.66])
    col = sombra + (claro - sombra) * alto[..., None]
    col = col * 0.5 + base * 0.5 * (0.9 + 0.2 * ruido(1.2)[..., None])
    Image.fromarray((np.clip(col, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEX, "T_Fondo_Arena.png"))
    gy, gx = np.gradient(alto * 6)
    nrm = np.stack([-gx, -gy, np.ones_like(gx)], -1); nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8)).save(os.path.join(TEX, "T_Fondo_Arena_Normal.png"))


# ------------------------------------------------------------------ sonidos de orca
def guardar(nombre, s, pico=0.85):
    s = s - np.mean(s)
    c = int(0.03 * F); s[:c] *= np.linspace(0, 1, c); s[-c:] *= np.linspace(1, 0, c)
    s = s / max(1e-6, np.max(np.abs(s))) * pico
    with wave.open(os.path.join(AUD, nombre + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(F); w.writeframes((s * 32767).astype(np.int16).tobytes())


def eco_agua(s, cola=0.9, mezcla=0.35):
    """Reverberación suave, como bajo el agua / sobre el mar abierto."""
    L = int(cola * F); t = np.arange(L) / F
    ir = rng.standard_normal(L) * np.exp(-t / (cola * 0.28))
    ir = sosfilt(butter(2, 2500, 'lowpass', fs=F, output='sos'), ir)
    ir /= np.sqrt(np.sum(ir ** 2))
    mojado = np.pad(fftconvolve(s, ir), (0, 1))[:len(s) + L]
    seco = np.concatenate([s, np.zeros(L)])
    return seco * (1 - mezcla) + mojado * mezcla


def llamado(contorno, dur, armonicos=10, inclinacion=0.9, pulso=0.0, silbido=None):
    """Llamado pulsado: tono fundamental que sigue un contorno, con muchos armónicos (sonido nasal de orca)."""
    n = int(dur * F); t = np.arange(n) / F
    f0 = np.interp(t / dur, np.linspace(0, 1, len(contorno)), contorno)
    f0 = f0 * (1 + 0.006 * np.sin(2 * np.pi * 5.5 * t))
    fase = 2 * np.pi * np.cumsum(f0) / F
    s = np.zeros(n)
    for k in range(1, armonicos + 1):
        s += np.sin(k * fase) / k ** inclinacion * (1 + 0.3 * np.sin(2 * np.pi * (0.7 + 0.13 * k) * t))
    if pulso > 0:     # zumbido: el tono se arma de pulsos rápidos
        s *= 0.6 + 0.4 * np.sign(np.sin(2 * np.pi * pulso * t)) * 0.5 + 0.2
    env = np.clip(t / 0.05, 0, 1) * np.clip((dur - t) / 0.12, 0, 1)
    env *= 0.8 + 0.2 * np.sin(np.pi * t / dur)
    s *= env
    if silbido is not None:     # bifonación: un silbido agudo encima
        fs = np.interp(t / dur, np.linspace(0, 1, len(silbido)), silbido)
        s += 0.25 * np.sin(2 * np.pi * np.cumsum(fs) / F) * env
    s = sosfilt(butter(2, [250, 7000], 'bandpass', fs=F, output='sos'), s)
    return eco_agua(s)


def resoplido(dur=1.4):
    n = int(dur * F); t = np.arange(n) / F
    r = rng.standard_normal(n)
    sopla = sosfilt(butter(2, [250, 3500], 'bandpass', fs=F, output='sos'), r) * np.clip(t / 0.03, 0, 1) * np.exp(-t / 0.28)
    sopla += sosfilt(butter(2, [80, 600], 'bandpass', fs=F, output='sos'), r) * 0.8 * np.exp(-t / 0.18)
    aspira = sosfilt(butter(2, [500, 2500], 'bandpass', fs=F, output='sos'), rng.standard_normal(n))
    ti = np.clip(t - 0.75, 0, None)
    aspira *= np.where(t > 0.75, np.sin(np.pi * np.clip(ti / 0.5, 0, 1)), 0) * 0.35
    # gotitas que caen del soplo
    for _ in range(18):
        i0 = int(rng.uniform(0.2, 1.2) * F); L = int(0.02 * F); k = np.arange(min(L, n - i0)) / F
        sopla[i0:i0 + len(k)] += np.sin(2 * np.pi * rng.uniform(900, 2200) * k * (1 + 8 * k)) * np.exp(-k / 0.005) * 0.25
    return sopla + aspira


def main():
    os.makedirs(TEX, exist_ok=True); os.makedirs(AUD, exist_ok=True)
    arena()
    guardar("Orca_Llamado_1", llamado([800, 1300, 1250, 900], 1.3))
    guardar("Orca_Llamado_2", llamado([1100, 1150, 700, 1600, 1500], 1.6, silbido=[5200, 6400, 6000]))
    guardar("Orca_Llamado_3", llamado([600, 620, 1400], 0.9, armonicos=12, inclinacion=0.7))
    guardar("Orca_Llamado_4", llamado([380, 400, 420], 1.1, armonicos=16, inclinacion=0.6, pulso=55))     # zumbido grave
    guardar("Orca_Llamado_5", llamado([1500, 900, 950, 1700], 1.4, silbido=[7000, 5500]))
    guardar("Orca_Llamado_6", llamado([1000, 1800, 1700, 1000, 1100], 1.8, inclinacion=1.0))
    guardar("Orca_Resoplido_1", resoplido(1.4))
    guardar("Orca_Resoplido_2", resoplido(1.2), 0.8)
    print("[Oceano] arena y sonidos de orca listos")


if __name__ == "__main__":
    main()

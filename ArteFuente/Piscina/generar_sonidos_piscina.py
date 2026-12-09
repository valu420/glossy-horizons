# Sonidos de la piscina (Shared/Audio/Piscina):
#   Piscina_Entrar_1..3  chapuzón al entrar (golpe de agua, burbujas graves y gotas que vuelven a caer)
#   Piscina_Salir_1..2   al salir: el agua escurre del cuerpo (chorrito y gotas), más suave
#   Piscina_Paso_1..4    chapoteo suave al caminar dentro del agua
# Uso: python ArteFuente/Piscina/generar_sonidos_piscina.py
import os, wave
import numpy as np
from scipy.signal import butter, sosfilt

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
AUD = os.path.join(RAIZ, "Assets/_Project/Shared/Audio/Piscina")
F = 44100
rng = np.random.default_rng(21)


def guardar(nombre, s, pico=0.85):
    s = s - np.mean(s)
    cola = int(0.02 * F); s[-cola:] *= np.linspace(1, 0, cola)
    s = s / max(1e-6, np.max(np.abs(s))) * pico
    with wave.open(os.path.join(AUD, nombre + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(F); w.writeframes((s * 32767).astype(np.int16).tobytes())


def banda(s, lo, hi, orden=2):
    return sosfilt(butter(orden, [lo, hi], 'bandpass', fs=F, output='sos'), s)


def burbuja(s, i0, f0, tau, amp):
    L = int(tau * 7 * F)
    if i0 + L > len(s): L = len(s) - i0
    if L <= 0: return
    k = np.arange(L) / F
    fase = 2 * np.pi * np.cumsum(f0 * (1 + 0.5 * k / (tau * 7))) / F
    s[i0:i0 + L] += np.sin(fase) * np.exp(-k / tau) * amp


def gotas(s, desde, hasta, cuantas, fmin=900, fmax=2600, amp=0.25):
    for _ in range(cuantas):
        i0 = int(rng.uniform(desde, hasta) * F)
        burbuja(s, i0, np.exp(rng.uniform(np.log(fmin), np.log(fmax))), rng.uniform(0.004, 0.01), amp * rng.uniform(0.4, 1))


def entrar(dur=1.6):
    n = int(dur * F); t = np.arange(n) / F
    s = np.zeros(n)
    # golpe: ruido que pasa de brillante a grave
    r = rng.standard_normal(n)
    golpe = banda(r, 250, 5500) * np.exp(-t / 0.09) * np.clip(t / 0.004, 0, 1)
    cuerpo = banda(r, 120, 1400) * np.exp(-t / 0.28) * np.clip(t / 0.02, 0, 1)
    s += golpe * 1.0 + cuerpo * 0.7
    # burbujas graves (aire que entra con el cuerpo)
    for _ in range(26):
        burbuja(s, int(rng.uniform(0.02, 0.45) * F), rng.uniform(180, 650), rng.uniform(0.015, 0.04), rng.uniform(0.2, 0.55))
    # el agua que salta vuelve a caer
    gotas(s, 0.25, 1.3, 40)
    return sosfilt(butter(2, 7000, 'lowpass', fs=F, output='sos'), s)


def salir(dur=1.5):
    n = int(dur * F); t = np.arange(n) / F
    r = rng.standard_normal(n)
    # el agua escurre: rumor que crece y se apaga
    env = np.clip(t / 0.08, 0, 1) * np.exp(-np.maximum(t - 0.1, 0) / 0.35)
    s = banda(r, 300, 3000) * env * 0.5
    for _ in range(18):
        burbuja(s, int(rng.uniform(0.0, 0.5) * F), rng.uniform(400, 1100), rng.uniform(0.008, 0.02), rng.uniform(0.15, 0.4))
    gotas(s, 0.2, 1.35, 30, amp=0.3)
    return s


def paso(dur=0.5):
    n = int(dur * F); t = np.arange(n) / F
    r = rng.standard_normal(n)
    env = np.clip(t / 0.05, 0, 1) * np.exp(-t / 0.14)
    s = banda(r, 150, 1800) * env * 0.6
    for _ in range(7):
        burbuja(s, int(rng.uniform(0.02, 0.2) * F), rng.uniform(300, 900), rng.uniform(0.008, 0.02), rng.uniform(0.15, 0.35))
    return s


def main():
    os.makedirs(AUD, exist_ok=True)
    for i in range(3): guardar(f"Piscina_Entrar_{i + 1}", entrar(1.4 + 0.2 * i))
    for i in range(2): guardar(f"Piscina_Salir_{i + 1}", salir(), 0.7)
    for i in range(4): guardar(f"Piscina_Paso_{i + 1}", paso(), 0.5)
    print("[Piscina] sonidos listos")


if __name__ == "__main__":
    main()

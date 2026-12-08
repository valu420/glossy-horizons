# Sonido de obturador de cámara digital (HU-46, épica E11 · Cámara fotográfica).
# Se corre con Python 3 (numpy + scipy):
#   python ArteFuente/Audio/obturador.py <carpeta del proyecto>
# Genera Assets/_Project/Player/Audio/Camara/Obturador.wav (mono, 44.1 kHz, 16 bits).
#
# Cómo suena: el "ka-chik" de las cámaras compactas de los 2000.
#   1. "ka":  se abre la cortinilla: golpecito seco y metálico (ruido agudo + resonancias de lámina)
#   2. resorte: un zumbido mecánico cortito entre los dos golpes
#   3. "chik": se cierra la cortinilla, más brillante y un poco más fuerte
#   4. cuerpo: un golpe grave muy suave (la carcasa) y una cola corta de sala para que no suene "seco de computador"
# Si prefieres un sonido grabado, reemplaza el .wav (mismo nombre) y listo: el HUD lo usa tal cual.
import os
import sys
import wave
import numpy as np
from scipy.signal import butter, sosfilt

FS = 44100
raiz = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
SALIDA = os.path.join(raiz, "Assets/_Project/Player/Audio/Camara")
os.makedirs(SALIDA, exist_ok=True)
azar = np.random.default_rng(46)

DURACION = 0.32
n = int(FS * DURACION)
t = np.arange(n) / FS


def banda(senal, bajo, alto, orden=2):
    return sosfilt(butter(orden, [bajo, alto], btype="bandpass", fs=FS, output="sos"), senal)


def agudos(senal, corte, orden=2):
    return sosfilt(butter(orden, corte, btype="highpass", fs=FS, output="sos"), senal)


def envolvente(inicio, caida, ataque=0.0006):
    d = t - inicio
    e = np.where(d < 0, 0.0, np.minimum(d / ataque, 1.0) * np.exp(-np.maximum(d, 0) / caida))
    return e


def golpe(inicio, fuerza, brillo, modos, caida_ruido, caida_modos):
    ruido = azar.standard_normal(n)
    s = agudos(ruido, 2500 * brillo) * envolvente(inicio, caida_ruido) * 0.9              # chasquido
    s += banda(ruido, 900, 3800 * brillo) * envolvente(inicio, caida_ruido * 2.2) * 0.55   # cuerpo del golpe
    for i, (f, g) in enumerate(modos):                                                      # láminas metálicas
        fase = azar.uniform(0, 2 * np.pi)
        s += np.sin(2 * np.pi * f * (t - inicio) + fase) * envolvente(inicio, caida_modos * (1 - 0.15 * i)) * g
    s += np.sin(2 * np.pi * 150 * (t - inicio)) * envolvente(inicio, 0.018, 0.002) * 0.35   # la carcasa
    return s * fuerza


s = np.zeros(n)
s += golpe(0.004, 0.85, 1.0, [(3150, 0.22), (4720, 0.16), (6900, 0.10)], 0.0045, 0.016)   # "ka"
resorte = banda(azar.standard_normal(n), 1400, 2600) * envolvente(0.012, 0.010, 0.004)
resorte *= 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 420 * t))                                # zumbido "rrr"
s += resorte * 0.18
s += golpe(0.062, 1.0, 1.25, [(3600, 0.25), (5350, 0.18), (8100, 0.11)], 0.0055, 0.022)   # "chik"

# cola corta de sala (reverberación barata: ruido que decae, convolucionado)
cola_n = int(FS * 0.09)
cola = azar.standard_normal(cola_n) * np.exp(-np.arange(cola_n) / (FS * 0.022))
cola = banda(cola, 600, 7000)
s = s + np.convolve(s, cola)[:n] * 0.018

s = sosfilt(butter(2, 60, btype="highpass", fs=FS, output="sos"), s)   # sin retumbe
s *= np.minimum(1.0, (DURACION - t) / 0.03)                             # se apaga sin chasquido al final
s = s / np.max(np.abs(s)) * 0.89

ruta = os.path.join(SALIDA, "Obturador.wav")
with wave.open(ruta, "wb") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(FS)
    w.writeframes((s * 32767).astype("<i2").tobytes())
print("Obturador ->", ruta)

# Zumbido del motor del zoom (HU-47, épica E11 · Cámara fotográfica).
# Se corre con Python 3 (numpy):
#   python ArteFuente/Audio/motor_zoom.py <carpeta del proyecto>
# Genera Assets/_Project/Player/Audio/Camara/MotorZoom.wav (mono, 44.1 kHz, 16 bits), un bucle de 0.5 s
# sin cortes: todas las frecuencias dan vueltas completas en 0.5 s y el ruido se arma en frecuencia
# (es periódico), así al repetirse no se oye el salto. ZoomCamara lo pone en bucle mientras el zoom se mueve
# y le sube un poco el tono cuanto más acercado está.
import os
import sys
import wave
import numpy as np

FS = 44100
DURACION = 0.5
n = int(FS * DURACION)
t = np.arange(n) / FS
raiz = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
SALIDA = os.path.join(raiz, "Assets/_Project/Player/Audio/Camara")
os.makedirs(SALIDA, exist_ok=True)
azar = np.random.default_rng(47)


def tono(f, fase=0.0):
    f = round(f * DURACION) / DURACION          # vueltas completas en el bucle
    return np.sin(2 * np.pi * f * t + fase)


def ruido_banda(bajo, alto):
    espectro = np.zeros(n // 2 + 1, complex)
    frec = np.fft.rfftfreq(n, 1 / FS)
    banda = (frec >= bajo) & (frec <= alto)
    espectro[banda] = np.exp(1j * azar.uniform(0, 2 * np.pi, banda.sum()))
    r = np.fft.irfft(espectro, n)
    return r / np.max(np.abs(r))


# motorcito: zumbido grave con armónicos (sierra suave) + chillido de engranajes + roce
s = np.zeros(n)
for k in range(1, 9):
    s += tono(118 * k, azar.uniform(0, 6.28)) / k * (0.9 if k % 2 else 0.6)
s *= 0.30
s *= 1 + 0.25 * tono(24)                         # vibración de los engranajes
s += tono(1880) * 0.05 * (1 + 0.5 * tono(12))   # chillido fino
s += tono(3760) * 0.02
s += ruido_banda(1500, 5200) * 0.10 * (1 + 0.4 * tono(36))
s = s / np.max(np.abs(s)) * 0.8

ruta = os.path.join(SALIDA, "MotorZoom.wav")
with wave.open(ruta, "wb") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(FS)
    w.writeframes((s * 32767).astype("<i2").tobytes())
print("Motor del zoom ->", ruta)

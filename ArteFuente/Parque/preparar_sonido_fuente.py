# Prepara la grabación real de la fuente (BigSoundBank #0913 "Fountain of a Japanese Temple",
# autor Olivier du Japon, licencia CC0) como bucle para la fuente-planeta del parque:
# mono (sonido 3D), 44.1 kHz, sin graves de viento, sin cortes al repetirse y a volumen suave.
# Uso: python -P ArteFuente/Parque/preparar_sonido_fuente.py "<ruta del .wav descargado>"
import os, sys, wave
import numpy as np
from scipy.signal import butter, sosfiltfilt, resample_poly

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SALIDA = os.path.join(RAIZ, "Assets/_Project/Shared/Audio/Parque/Fuente_Agua.wav")

with wave.open(sys.argv[1], "rb") as w:
    canales, ancho, fs, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
    datos = w.readframes(n)
assert ancho == 2, "se esperaba PCM de 16 bits"
x = np.frombuffer(datos, np.int16).astype(np.float64).reshape(-1, canales).mean(axis=1) / 32768.0
if fs != 44100:
    x = resample_poly(x, 441, fs // 100); fs = 44100
x = sosfiltfilt(butter(2, 70, 'highpass', fs=fs, output='sos'), x)     # quita retumbos / viento
x = sosfiltfilt(butter(2, 9000, 'lowpass', fs=fs, output='sos'), x)    # suaviza el siseo agudo

# quitar 1 s al principio y al final (arranques de grabación) y cerrar el bucle con un cruce largo
x = x[fs:-fs]
cruce = int(2.5 * fs)
w8 = np.sqrt(np.linspace(0, 1, cruce))          # cruce de igual potencia
x[:cruce] = x[:cruce] * w8 + x[-cruce:] * w8[::-1]
x = x[:-cruce]

# volumen parejo y suave (rms ~ -20 dBFS, pico <= -3 dB)
x *= 0.1 / np.sqrt(np.mean(x ** 2))
pico = np.max(np.abs(x))
if pico > 0.7: x *= 0.7 / pico
with wave.open(SALIDA, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(fs)
    w.writeframes((x * 32767).astype(np.int16).tobytes())
print(f"[Fuente] {len(x) / fs:.1f} s, mono {fs} Hz -> {SALIDA}")

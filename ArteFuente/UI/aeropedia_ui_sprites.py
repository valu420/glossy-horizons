# Íconos de la ventana de la Aeropedia (épica E12). Mismo estilo que los de la cámara (camara_ui_sprites.py):
# glifos blancos con sombra azul suave, pensados para ir sobre la barra de herramientas oscura o sobre un orbe de color.
# Se corre con Python 3 (numpy + Pillow):
#   python ArteFuente/UI/aeropedia_ui_sprites.py <carpeta del proyecto>
# Genera en Assets/_Project/Player/UI/Sprites/Aeropedia:
#   T_Aero_IcoBorrar      papelera                     (Borrar)
#   T_Aero_IcoGuardar     disquete con flecha          (Guardar en el dispositivo)
#   T_Aero_IcoNota        nota con renglones y lápiz   (Agregar nota)
#   T_Aero_IcoSeleccionar casilla con palomita          (Seleccionar)
#   T_Aero_IcoTodo        cuadrícula con palomita       (Seleccionar todo)
#   T_Aero_IcoFotos       foto con montaña y sol        (Mis fotos)
#   T_Aero_IcoRegistros   libro con "i"                 (Registros)
#   T_Aero_IcoCandado     candado                       (zona sin descubrir)
#   T_Aero_IcoCheck       palomita sola                 (marca de seleccionado)
#   T_Aero_IcoPresentacion triángulo de reproducir      (Presentación)
#   T_Aero_IcoIzq / IcoDer flechas del visor
#   T_Aero_Momento        cámara con "!"                (momento para fotografiar, HU-52)
import os
import sys
import numpy as np
from PIL import Image, ImageFilter

raiz = sys.argv[1] if len(sys.argv) > 1 else os.getcwd()
SALIDA = os.path.join(raiz, "Assets/_Project/Player/UI/Sprites/Aeropedia")
os.makedirs(SALIDA, exist_ok=True)
SS = 4
W = 256


def lienzo(w, h):
    yy, xx = np.mgrid[0:h * SS, 0:w * SS].astype(np.float32)
    return (xx + 0.5) / SS, (yy + 0.5) / SS


def cobertura(d, suave=0.75):
    return np.clip(0.5 - d / suave, 0.0, 1.0)


def circulo(x, y, cx, cy, r):
    return np.hypot(x - cx, y - cy) - r


def caja(x, y, cx, cy, w, h, r):
    qx = np.abs(x - cx) - (w / 2 - r)
    qy = np.abs(y - cy) - (h / 2 - r)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def capsula(x, y, ax, ay, bx, by, r):
    pax, pay = x - ax, y - ay
    bax, bay = bx - ax, by - ay
    h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-9), 0, 1)
    return np.hypot(pax - bax * h, pay - bay * h) - r


def triangulo(x, y, p0, p1, p2):
    # distancia con signo a un triángulo (Inigo Quilez)
    def seg(px, py, ax, ay, bx, by):
        pax, pay = px - ax, py - ay
        bax, bay = bx - ax, by - ay
        h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay), 0, 1)
        return np.hypot(pax - bax * h, pay - bay * h)
    d = np.minimum.reduce([seg(x, y, *p0, *p1), seg(x, y, *p1, *p2), seg(x, y, *p2, *p0)])
    def lado(a, b):
        return (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])
    s1, s2, s3 = lado(p0, p1), lado(p1, p2), lado(p2, p0)
    dentro = ((s1 >= 0) & (s2 >= 0) & (s3 >= 0)) | ((s1 <= 0) & (s2 <= 0) & (s3 <= 0))
    return np.where(dentro, -d, d)


def hueco(forma, agujero):
    return np.maximum(forma, -agujero)


def mezclar(fondo, color, alfa):
    a = alfa[..., None]
    c = np.array(color, np.float32)[None, None, :]
    fondo[..., :3] = c * a + fondo[..., :3] * (1 - a)
    fondo[..., 3:] = a + fondo[..., 3:] * (1 - a)


def guardar(img, nombre):
    rgb, a = img[..., :3], img[..., 3:]
    salida = np.concatenate([np.where(a > 1e-5, rgb / np.maximum(a, 1e-5), 0), a], -1)
    im = Image.fromarray((np.clip(salida, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").resize((W, W), Image.LANCZOS)
    im.save(os.path.join(SALIDA, nombre + ".png"))
    print("  ", nombre)


def desenfocar(a, radio):
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(radio * SS))
    return np.asarray(im, np.float32) / 255.0


def icono(nombre, forma, color=(1, 1, 1), extra=None):
    x, y = lienzo(W, W)
    d = forma(x, y, W / 2)
    img = np.zeros((W * SS, W * SS, 4), np.float32)
    sombra = np.roll(desenfocar(cobertura(d + 2.5), 4), int(4 * SS), axis=0)
    mezclar(img, (0.02, 0.15, 0.32), sombra * 0.55)
    mezclar(img, color, cobertura(d))
    if extra is not None:
        extra(img, x, y, W / 2)
    guardar(img, nombre)


# ------------------------------------------------------------------ formas
def f_borrar(x, y, c):
    cuerpo = caja(x, y, c, c + 22, 120, 140, 16)
    tapa = caja(x, y, c, c - 62, 156, 22, 10)
    asa = hueco(caja(x, y, c, c - 82, 56, 30, 10), caja(x, y, c, c - 76, 30, 22, 4))
    forma = np.minimum.reduce([cuerpo, tapa, asa])
    for dx in (-30, 0, 30):
        forma = hueco(forma, capsula(x, y, c + dx, c - 18, c + dx, c + 62, 7))
    return forma


def f_guardar(x, y, c):
    disco = caja(x, y, c, c + 6, 170, 170, 22)
    ventana = caja(x, y, c + 4, c - 52, 96, 46, 6)
    etiqueta = caja(x, y, c, c + 50, 120, 70, 8)
    forma = hueco(hueco(disco, ventana), etiqueta)
    # flecha hacia abajo dentro de la etiqueta
    flecha = np.minimum(capsula(x, y, c, c + 26, c, c + 54, 8),
                        triangulo(x, y, (c - 26, c + 50), (c + 26, c + 50), (c, c + 76)))
    return np.minimum(forma, flecha)


def f_nota(x, y, c):
    hoja = caja(x, y, c - 14, c + 6, 140, 170, 16)
    forma = hoja
    for k in range(3):
        forma = hueco(forma, capsula(x, y, c - 58, c - 40 + k * 38, c + 22, c - 40 + k * 38, 7))
    # lápiz en diagonal
    lapiz = capsula(x, y, c + 30, c + 70, c + 84, c + 16, 15)
    punta = triangulo(x, y, (c + 14, c + 64), (c + 36, c + 86), (c + 6, c + 94))
    borde = capsula(x, y, c + 30, c + 70, c + 84, c + 16, 24)
    forma = hueco(forma, borde)
    return np.minimum.reduce([forma, lapiz, punta])


def palomita(x, y, cx, cy, s, grosor):
    return np.minimum(capsula(x, y, cx - 0.42 * s, cy, cx - 0.12 * s, cy + 0.3 * s, grosor),
                      capsula(x, y, cx - 0.12 * s, cy + 0.3 * s, cx + 0.45 * s, cy - 0.33 * s, grosor))


def f_seleccionar(x, y, c):
    casilla = np.abs(caja(x, y, c, c, 160, 160, 28)) - 11
    return np.minimum(casilla, palomita(x, y, c, c, 110, 13))


def f_todo(x, y, c):
    forma = None
    for i in range(2):
        for j in range(2):
            cx, cy = c - 46 + i * 92, c - 46 + j * 92
            celda = np.abs(caja(x, y, cx, cy, 74, 74, 14)) - 7
            celda = np.minimum(celda, palomita(x, y, cx, cy, 52, 7.5))
            forma = celda if forma is None else np.minimum(forma, celda)
    return forma


def f_fotos(x, y, c):
    marco = caja(x, y, c, c, 190, 150, 18)
    adentro = caja(x, y, c, c, 156, 116, 8)
    forma = hueco(marco, adentro)
    montana = np.maximum(triangulo(x, y, (c - 70, c + 58), (c - 18, c - 8), (c + 34, c + 58)), adentro)
    montana2 = np.maximum(triangulo(x, y, (c + 4, c + 58), (c + 40, c + 14), (c + 78, c + 58)), adentro)
    sol = circulo(x, y, c + 42, c - 26, 16)
    return np.minimum.reduce([forma, montana, montana2, sol])


def f_registros(x, y, c):
    tapa = caja(x, y, c, c, 150, 184, 18)
    lomo = capsula(x, y, c - 58, c - 80, c - 58, c + 80, 6)
    forma = hueco(tapa, lomo)
    i_punto = circulo(x, y, c + 10, c - 46, 13)
    i_palo = capsula(x, y, c + 10, c - 14, c + 10, c + 50, 12)
    return hueco(forma, np.minimum(i_punto, i_palo))


def f_candado(x, y, c):
    cuerpo = caja(x, y, c, c + 36, 150, 116, 20)
    arco = hueco(np.abs(circulo(x, y, c, c - 22, 46)) - 13, y - (c - 10) + 0 * x)
    arco = np.maximum(np.abs(circulo(x, y, c, c - 22, 46)) - 13, (y - (c + 10)))
    hoyo = np.minimum(circulo(x, y, c, c + 26, 14), capsula(x, y, c, c + 26, c, c + 60, 7))
    return hueco(np.minimum(cuerpo, arco), hoyo)


def f_check(x, y, c):
    return palomita(x, y, c, c, 170, 20)


def f_presentacion(x, y, c):
    return triangulo(x, y, (c - 50, c - 72), (c - 50, c + 72), (c + 74, c)) - 8


def f_izq(x, y, c):
    return np.minimum(capsula(x, y, c + 30, c - 70, c - 36, c, 18), capsula(x, y, c - 36, c, c + 30, c + 70, 18))


def f_der(x, y, c):
    return f_izq(W - x, y, c)


def f_momento(x, y, c):
    cuerpo = caja(x, y, c - 18, c + 22, 150, 104, 22)
    joroba = caja(x, y, c - 40, c - 38, 52, 32, 10)
    forma = np.minimum(cuerpo, joroba)
    forma = hueco(forma, circulo(x, y, c - 18, c + 24, 34))
    forma = np.minimum(forma, circulo(x, y, c - 18, c + 24, 20))
    globo = circulo(x, y, c + 66, c - 50, 46)
    return np.minimum(hueco(forma, circulo(x, y, c + 66, c - 50, 56)), globo)


def extra_momento(img, x, y, c):
    # el "!" amarillo dentro del globo
    signo = np.minimum(capsula(x, y, c + 66, c - 76, c + 66, c - 44, 9), circulo(x, y, c + 66, c - 24, 9))
    mezclar(img, (1.0, 0.72, 0.1), cobertura(signo))


# ------------------------------------------------------------------ marcadores en el mundo (HU-52) y siluetas (HU-55)
def orbe(img, x, y, c, r, arriba, abajo):
    """Esfera de vidrio Aero: degradado vertical, borde claro, brillo arriba y reflejo abajo."""
    d = circulo(x, y, c, c, r)
    sombra = np.roll(desenfocar(cobertura(d + 3), 6), int(6 * SS), axis=0)
    mezclar(img, (0.02, 0.15, 0.32), sombra * 0.5)
    t = np.clip((y - (c - r)) / (2 * r), 0, 1)[..., None]
    col = np.array(arriba, np.float32) * (1 - t) + np.array(abajo, np.float32) * t
    a = cobertura(d)
    img[..., :3] = col * a[..., None] + img[..., :3] * (1 - a[..., None])
    img[..., 3] = a + img[..., 3] * (1 - a)
    borde = cobertura(np.abs(d + 3) - 2.5)
    mezclar(img, (0.92, 1.0, 1.0), borde * 0.8)
    brillo = caja(x, y, c, c - r * 0.55, r * 1.25, r * 0.62, r * 0.31)
    mezclar(img, (1, 1, 1), cobertura(brillo, 2.0) * 0.55 * np.clip((c - r * 0.2 - y) / (r * 0.7), 0, 1))
    reflejo = circulo(x, y, c, c + r * 0.55, r * 0.55)
    mezclar(img, (0.85, 1.0, 1.0), desenfocar(cobertura(reflejo), 8) * 0.35)


def marcador(nombre, arriba, abajo, dibujar):
    x, y = lienzo(W, W)
    c = W / 2
    img = np.zeros((W * SS, W * SS, 4), np.float32)
    orbe(img, x, y, c, 112, arriba, abajo)
    dibujar(img, x, y, c)
    guardar(img, nombre)


def dibujo_camara(img, x, y, c):
    cuerpo = caja(x, y, c - 6, c + 10, 116, 80, 18)
    joroba = caja(x, y, c - 26, c - 34, 40, 26, 8)
    forma = hueco(np.minimum(cuerpo, joroba), circulo(x, y, c - 6, c + 12, 27))
    forma = np.minimum(forma, circulo(x, y, c - 6, c + 12, 15))
    sombra = np.roll(desenfocar(cobertura(forma + 2), 3), int(3 * SS), axis=0)
    mezclar(img, (0.0, 0.2, 0.4), sombra * 0.45)
    mezclar(img, (1, 1, 1), cobertura(forma))
    # globito amarillo con "!"
    globo = circulo(x, y, c + 52, c - 46, 30)
    mezclar(img, (0.0, 0.2, 0.4), np.roll(desenfocar(cobertura(globo + 2), 3), int(3 * SS), axis=0) * 0.45)
    mezclar(img, (1.0, 0.78, 0.12), cobertura(globo))
    mezclar(img, (1.0, 0.95, 0.6), cobertura(np.abs(globo + 2) - 1.5) * 0.9)
    signo = np.minimum(capsula(x, y, c + 52, c - 62, c + 52, c - 42, 6.5), circulo(x, y, c + 52, c - 28, 6.5))
    mezclar(img, (1, 1, 1), cobertura(signo))


def dibujo_listo(img, x, y, c):
    forma = palomita(x, y, c, c + 6, 130, 15)
    sombra = np.roll(desenfocar(cobertura(forma + 2), 3), int(3 * SS), axis=0)
    mezclar(img, (0.05, 0.3, 0.05), sombra * 0.45)
    mezclar(img, (1, 1, 1), cobertura(forma))


def f_mariposa(x, y, c):
    ala_si = circulo((x - (c - 46)) * 1.0, (y - (c - 30)) * 1.25, 0, 0, 56)
    ala_sd = circulo((x - (c + 46)) * 1.0, (y - (c - 30)) * 1.25, 0, 0, 56)
    ala_ii = circulo(x, y, c - 36, c + 44, 38)
    ala_id = circulo(x, y, c + 36, c + 44, 38)
    cuerpo = capsula(x, y, c, c - 52, c, c + 70, 10)
    ant_i = capsula(x, y, c - 4, c - 56, c - 30, c - 96, 4)
    ant_d = capsula(x, y, c + 4, c - 56, c + 30, c - 96, 4)
    return np.minimum.reduce([ala_si, ala_sd, ala_ii, ala_id, cuerpo, ant_i, ant_d])


def f_imagen(x, y, c):
    marco = hueco(caja(x, y, c, c, 190, 150, 18), caja(x, y, c, c, 160, 120, 8))
    monte = triangulo(x, y, (c - 70, c + 52), (c - 15, c - 20), (c + 40, c + 52))
    monte2 = triangulo(x, y, (c, c + 52), (c + 40, c + 2), (c + 78, c + 52))
    sol = circulo(x, y, c + 42, c - 30, 15)
    return np.minimum.reduce([marco, monte, monte2, sol])


def f_camara_silueta(x, y, c):
    cuerpo = caja(x, y, c, c + 12, 190, 130, 26)
    joroba = caja(x, y, c - 34, c - 58, 64, 36, 10)
    return hueco(np.minimum(cuerpo, joroba), circulo(x, y, c, c + 14, 38))


def f_trofeo(x, y, c):
    copa = caja(x, y, c, c - 40, 120, 96, 40)
    copa = np.maximum(copa, y - (c + 2) - 0 * x)          # recorta abajo: copa semicircular
    copa = np.minimum(copa, caja(x, y, c, c - 78, 128, 20, 8))
    asa_i = hueco(circulo(x, y, c - 66, c - 40, 26), circulo(x, y, c - 66, c - 40, 14))
    asa_d = hueco(circulo(x, y, c + 66, c - 40, 26), circulo(x, y, c + 66, c - 40, 14))
    tallo = caja(x, y, c, c + 24, 22, 50, 6)
    base = caja(x, y, c, c + 64, 110, 30, 10)
    return np.minimum.reduce([copa, asa_i, asa_d, tallo, base])


def f_ampliar(x, y, c):
    lupa = hueco(circulo(x, y, c - 14, c - 14, 62), circulo(x, y, c - 14, c - 14, 44))
    mango = capsula(x, y, c + 30, c + 30, c + 78, c + 78, 16)
    mas = np.minimum(capsula(x, y, c - 40, c - 14, c + 12, c - 14, 8), capsula(x, y, c - 14, c - 40, c - 14, c + 12, 8))
    return np.minimum.reduce([lupa, mango, mas])


def f_carpeta(x, y, c):
    atras = caja(x, y, c, c + 8, 190, 130, 14)
    pestana = caja(x, y, c - 52, c - 60, 80, 30, 10)
    return np.minimum(atras, pestana)


def f_portada(x, y, c):
    return np.minimum(f_imagen(x, y, c), hueco(circulo(x, y, c + 70, c + 60, 34), palomita(x, y, c + 70, c + 62, 42, 7)))


def silueta(nombre, forma):
    # silueta oscura y suave (entrada que todavía no se descubre)
    x, y = lienzo(W, W)
    d = forma(x, y, W / 2)
    img = np.zeros((W * SS, W * SS, 4), np.float32)
    mezclar(img, (0.35, 0.5, 0.65), desenfocar(cobertura(d - 4), 3) * 0.35)
    mezclar(img, (0.16, 0.27, 0.4), cobertura(d))
    guardar(img, nombre)


def extras():
    marcador("T_Aero_MarcadorMomento", (0.55, 0.95, 1.0), (0.02, 0.55, 0.85), dibujo_camara)
    marcador("T_Aero_MarcadorListo", (0.85, 1.0, 0.55), (0.25, 0.7, 0.08), dibujo_listo)
    silueta("T_Aero_SiluetaMariposa", f_mariposa)
    silueta("T_Aero_SiluetaImagen", f_imagen)
    silueta("T_Aero_SiluetaMomento", f_camara_silueta)
    silueta("T_Aero_SiluetaTrofeo", f_trofeo)
    icono("T_Aero_Trofeo", f_trofeo, color=(1.0, 0.82, 0.25))
    icono("T_Aero_IcoAmpliar", f_ampliar)
    icono("T_Aero_IcoCarpeta", f_carpeta)
    icono("T_Aero_IcoPortada", f_portada)


if __name__ == "__main__":
    print("Íconos de la Aeropedia ->", SALIDA)
    icono("T_Aero_IcoBorrar", f_borrar)
    icono("T_Aero_IcoGuardar", f_guardar)
    icono("T_Aero_IcoNota", f_nota)
    icono("T_Aero_IcoSeleccionar", f_seleccionar)
    icono("T_Aero_IcoTodo", f_todo)
    icono("T_Aero_IcoFotos", f_fotos)
    icono("T_Aero_IcoRegistros", f_registros)
    icono("T_Aero_IcoCandado", f_candado)
    icono("T_Aero_IcoCheck", f_check)
    icono("T_Aero_IcoPresentacion", f_presentacion)
    icono("T_Aero_IcoIzq", f_izq)
    icono("T_Aero_IcoDer", f_der)
    icono("T_Aero_Momento", f_momento, extra=extra_momento)
    extras()

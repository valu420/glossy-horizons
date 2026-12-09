# Marco "Dark Aero" del modo cámara (HU-48, épica E11 · Cámara fotográfica): cubos negros brillantes.
# Se renderiza en Blender (Cycles) con fondo transparente; el centro queda libre para la foto.
#   blender -b --python ArteFuente/UI/marco_dark_aero_blender.py -- <carpeta del proyecto> [--muestras N]
# Genera Assets/_Project/Player/UI/Marcos/T_Marco_DarkAero.png (1920x1080).
#   - cubos redondeados de laca negra amontonados en los bordes (más en las esquinas de abajo-izquierda
#     y arriba-derecha), girados al azar
#   - luces de estudio grandes: dan los reflejos blancos nítidos en las aristas
#   - un "atrapa-sombras" detrás: la sombra suave de los cubos cae sobre la foto
import math
import os
import random
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
raiz = argv[0] if argv else os.getcwd()
muestras = int(argv[argv.index("--muestras") + 1]) if "--muestras" in argv else 96
salida = os.path.join(raiz, "Assets/_Project/Player/UI/Marcos/T_Marco_DarkAero.png")

bpy.ops.wm.read_factory_settings(use_empty=True)
escena = bpy.context.scene
random.seed(1248)

# ---------------------------------------------------------------- cámara ortográfica 16 x 9
cam_data = bpy.data.cameras.new("Camara")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 16.0
cam = bpy.data.objects.new("Camara", cam_data)
escena.collection.objects.link(cam)
cam.location = (0, 0, 20)
escena.camera = cam
ANCHO, ALTO = 16.0, 9.0

# ---------------------------------------------------------------- material de laca negra
mat = bpy.data.materials.new("LacaNegra")
mat.use_nodes = True
bsdf = mat.node_tree.nodes["Principled BSDF"]
bsdf.inputs["Base Color"].default_value = (0.004, 0.004, 0.005, 1)
bsdf.inputs["Roughness"].default_value = 0.12
bsdf.inputs["Specular IOR Level"].default_value = 0.6
bsdf.inputs["Coat Weight"].default_value = 1.0
bsdf.inputs["Coat Roughness"].default_value = 0.02


def cubo(nombre, pos, tam, rot):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=pos, rotation=rot)
    c = bpy.context.active_object
    c.name = nombre
    c.scale = (tam, tam, tam)
    bisel = c.modifiers.new("Bisel", "BEVEL")
    bisel.width = 0.12
    bisel.segments = 6
    bisel.limit_method = "NONE"
    bpy.ops.object.shade_smooth()
    c.data.materials.append(mat)
    return c


def lejos_del_centro(x, y):
    """Distancia (en unidades) al rectángulo central libre."""
    libre_x, libre_y = ANCHO / 2 - 1.55, ALTO / 2 - 1.25
    return max(abs(x) - libre_x, abs(y) - libre_y)


colocados = []


def intentar(x, y, tam):
    for (ox, oy, ot) in colocados:
        if math.hypot(x - ox, y - oy) < (tam + ot) * 0.62:
            return False
    colocados.append((x, y, tam))
    rot = (random.uniform(0, math.tau), random.uniform(0, math.tau), random.uniform(0, math.tau))
    cubo("Cubo%02d" % len(colocados), (x, y, random.uniform(-0.6, 0.6)), tam, rot)
    return True


# montones en las esquinas (como la referencia) y cubos sueltos por los bordes
for (cx, cy, n, r) in ((-ANCHO / 2 + 0.5, -ALTO / 2 + 0.4, 10, 3.4), (ANCHO / 2 - 0.5, ALTO / 2 - 0.4, 9, 3.2),
                       (ANCHO / 2 - 0.3, -ALTO / 2 + 0.2, 5, 2.0), (-ANCHO / 2 + 0.2, ALTO / 2 - 0.2, 5, 1.9)):
    hechos, intentos = 0, 0
    while hechos < n and intentos < 400:
        intentos += 1
        a, d = random.uniform(0, math.tau), random.uniform(0, r) ** 1.0
        x, y = cx + math.cos(a) * d, cy + math.sin(a) * d * 0.8
        tam = random.uniform(1.2, 2.1) * (1.0 - 0.35 * d / r)
        if lejos_del_centro(x, y) > -0.2 and intentar(x, y, tam):
            hechos += 1
intentos = 0
while intentos < 1500 and len(colocados) < 52:
    intentos += 1
    lado = random.randrange(4)
    if lado < 2:
        x = random.uniform(-ANCHO / 2, ANCHO / 2)
        y = (ALTO / 2 - random.uniform(-0.1, 0.5)) * (1 if lado == 0 else -1)
    else:
        y = random.uniform(-ALTO / 2, ALTO / 2)
        x = (ANCHO / 2 - random.uniform(-0.1, 0.55)) * (1 if lado == 2 else -1)
    tam = random.uniform(0.75, 1.25)
    if lejos_del_centro(x, y) > 0.25:
        intentar(x, y, tam)

# ---------------------------------------------------------------- sombra sobre la foto
bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -3.5))
piso = bpy.context.active_object
piso.is_shadow_catcher = True

# ---------------------------------------------------------------- luces de estudio (dan las aristas blancas)
def luz(nombre, pos, mira, tam, fuerza, forma="RECTANGLE", tam_y=None):
    d = bpy.data.lights.new(nombre, "AREA")
    d.shape = forma
    d.size = tam
    d.size_y = tam_y or tam
    d.energy = fuerza
    o = bpy.data.objects.new(nombre, d)
    escena.collection.objects.link(o)
    o.location = pos
    direccion = Vector(mira) - Vector(pos)
    o.rotation_euler = direccion.to_track_quat("-Z", "Y").to_euler()


luz("Caja1", (-6, 8, 14), (0, 0, 0), 9, 9000, tam_y=3)
luz("Caja2", (9, -2, 12), (0, 0, 0), 5, 4500, tam_y=10)
luz("Caja3", (-10, -6, 8), (0, 0, 0), 4, 2200)

mundo = bpy.data.worlds.new("Mundo")
escena.world = mundo
mundo.use_nodes = True
mundo.node_tree.nodes["Background"].inputs["Color"].default_value = (0.20, 0.22, 0.26, 1)
mundo.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.12

# ---------------------------------------------------------------- render
escena.render.engine = "CYCLES"
escena.cycles.device = "CPU"
escena.cycles.samples = muestras
escena.cycles.use_denoising = True
escena.render.film_transparent = True
escena.render.resolution_x, escena.render.resolution_y = 1920, 1080
escena.render.image_settings.file_format = "PNG"
escena.render.image_settings.color_mode = "RGBA"
escena.view_settings.view_transform = "Standard"
escena.view_settings.look = "None"
escena.render.filepath = salida
bpy.ops.render.render(write_still=True)
print("Marco Dark Aero ->", salida, "cubos:", len(colocados))

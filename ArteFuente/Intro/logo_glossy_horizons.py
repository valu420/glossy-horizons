# Logo animado de la portada de Glossy Horizons (HU del lobby: introducción).
# Letras de gel brillante (estilo Frutiger Aero): "Glossy" aqua y "Horizons" lima, cada una con un borde de perla
# detrás para que se lean sobre el cielo. Las letras caen una por una con un rebote elástico, suben burbujas y al
# final pasa un brillo de lado a lado.
#
# Sale una secuencia PNG con fondo transparente (Unity la pone encima del juego):
#   cuadros 1..54   entrada (letras + burbujas)
#   cuadros 55..82  brillo (empieza y termina igual: Unity lo repite cada tanto mientras espera el botón Iniciar)
#
#   blender -b --factory-startup --python ArteFuente/Intro/logo_glossy_horizons.py -- <carpeta del proyecto> [--prueba]
#   (--prueba: solo cuadros sueltos a la carpeta ArteFuente/Intro/prueba)
import bpy, math, os, sys, random
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
raiz = args[0] if args else os.getcwd()
prueba = "--prueba" in args
SALIDA = os.path.join(raiz, "ArteFuente/Intro/prueba") if prueba else os.path.join(raiz, "Assets/_Project/Core/Resources/Intro/Logo")
os.makedirs(SALIDA, exist_ok=True)
FUENTE = "C:/Windows/Fonts/ARLRDBD.TTF"     # Arial Rounded MT Bold
if not os.path.exists(FUENTE): FUENTE = "C:/Windows/Fonts/seguibl.ttf"

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.fps = 24
sc.frame_start, sc.frame_end = 1, 82
col = sc.collection
fuente = bpy.data.fonts.load(FUENTE)
random.seed(4)

# ---------------------------------------------------------------- materiales
def gel(nombre, arriba, abajo, transm=0.25):
    m = bpy.data.materials.new(nombre); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    # caramelo opaco con barniz (con transmisión el fondo transparente lo dejaba gris)
    b.inputs["Roughness"].default_value = 0.14
    b.inputs["Coat Weight"].default_value = 1.0
    b.inputs["Coat Roughness"].default_value = 0.02
    # degradado vertical: arriba claro, abajo intenso (como un caramelo iluminado desde arriba)
    tc = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    rampa = nt.nodes.new("ShaderNodeValToRGB")
    rampa.color_ramp.elements[0].position = 0.15; rampa.color_ramp.elements[0].color = (*abajo, 1)
    rampa.color_ramp.elements[1].position = 0.95; rampa.color_ramp.elements[1].color = (*arriba, 1)
    nt.links.new(tc.outputs["Generated"], sep.inputs[0]); nt.links.new(sep.outputs["Y"], rampa.inputs["Fac"])
    nt.links.new(rampa.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(rampa.outputs["Color"], b.inputs["Subsurface Radius"]) if False else None
    return m

def liso(nombre, color, rug=0.25, emision=0.0):
    m = bpy.data.materials.new(nombre); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rug
    b.inputs["Coat Weight"].default_value = 0.5
    if emision:
        b.inputs["Emission Color"].default_value = (*color, 1); b.inputs["Emission Strength"].default_value = emision
    return m

def burbuja_mat():
    m = bpy.data.materials.new("Burbuja"); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.8, 0.96, 1, 1)
    b.inputs["Roughness"].default_value = 0.0
    b.inputs["Alpha"].default_value = 0.4
    b.inputs["Coat Weight"].default_value = 1.0
    b.inputs["Emission Color"].default_value = (0.75, 0.95, 1, 1); b.inputs["Emission Strength"].default_value = 0.35
    m.surface_render_method = 'BLENDED'
    return m

M_GLOSSY = gel("Glossy", (0.40, 0.88, 1.0), (0.0, 0.30, 0.95))
M_HORIZ = gel("Horizons", (0.80, 1.0, 0.28), (0.12, 0.58, 0.0))
M_BORDE = liso("Perla", (0.97, 0.99, 1.0), 0.18, emision=0.25)
M_SOMBRA = liso("Sombra", (0.02, 0.18, 0.40), 0.6)
M_BURBUJA = burbuja_mat()

# ---------------------------------------------------------------- letras
def texto(cuerpo, tam):
    cu = bpy.data.curves.new("t", 'FONT'); cu.body = cuerpo; cu.font = fuente; cu.size = tam
    ob = bpy.data.objects.new("t", cu); col.objects.link(ob)
    bpy.context.view_layer.update()
    return ob

def ancho(cuerpo, tam):
    if not cuerpo.strip(): return 0.0
    ob = texto(cuerpo, tam); bpy.context.view_layer.update()
    # dimensions no cuenta el espacio inicial; se mide con un carácter de referencia
    w = ob.dimensions.x
    bpy.data.objects.remove(ob)
    return w

def letra(ch, x, y, tam, mat):
    """Una letra: gel al frente, borde de perla detrás y una sombra suave; todo colgado de un vacío que se anima."""
    piv = bpy.data.objects.new("L_" + ch, None); col.objects.link(piv)
    piv.location = (x, y, 0)
    capas = []
    for nombre, offset, ext, bis, z, m in (("gel", 0.0, 0.10, 0.045, 0.0, mat),
                                           ("borde", 0.05, 0.06, 0.025, -0.09, M_BORDE),
                                           ("sombra", 0.06, 0.02, 0.0, -0.17, M_SOMBRA)):
        cu = bpy.data.curves.new(nombre, 'FONT'); cu.body = ch; cu.font = fuente; cu.size = tam
        cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
        cu.extrude = ext; cu.bevel_depth = bis; cu.bevel_resolution = 6; cu.offset = offset
        ob = bpy.data.objects.new(nombre + "_" + ch, cu); col.objects.link(ob)
        ob.data.materials.append(m)
        ob.parent = piv
        ob.location = (0, -0.06 if nombre == "sombra" else 0, z)
        capas.append(ob)
    return piv

def palabra(cuerpo, tam, y, mat, inicio):
    sep = 0.07 * tam                               # aire entre letras (el borde las juntaba)
    total = ancho(cuerpo, tam) + sep * (len(cuerpo) - 1)
    letras = []
    for i, ch in enumerate(cuerpo):
        if ch == " ": continue
        w_pre = ancho(cuerpo[:i + 1], tam); w_ch = ancho(ch, tam)
        x = -total / 2 + w_pre - w_ch / 2 + sep * i
        letras.append((letra(ch, x, y, tam, mat), inicio + i * 3))
    return letras

def animar_caida(piv, f0, d=1):
    """Cae desde arriba (d = 1) o salta desde abajo (d = -1) girando un poco, aplasta al llegar y rebota (gelatina)."""
    base = piv.location.copy()
    def k(f, dy, sx, sy, rz):
        piv.location = base + Vector((0, dy, 0)); piv.scale = (sx, sy, 1); piv.rotation_euler = (0, 0, math.radians(rz))
        for p in ("location", "scale", "rotation_euler"): piv.keyframe_insert(p, frame=f)
    k(1, 3.2 * d, 0.0, 0.0, 0)
    k(max(1, f0 - 1), 3.2 * d, 0.0, 0.0, 0)
    k(f0, 2.4 * d, 0.7, 1.3, -12 * d)
    k(f0 + 5, 0.0, 1.25, 0.72, 4 * d)   # llega y se aplasta
    k(f0 + 9, 0.18 * d, 0.9, 1.12, -2 * d)   # rebota
    k(f0 + 13, 0.0, 1.06, 0.95, 1)
    k(f0 + 17, 0.0, 1.0, 1.0, 0)
    k(82, 0.0, 1.0, 1.0, 0)

for piv, f in palabra("Glossy", 1.55, 0.78, M_GLOSSY, 3): animar_caida(piv, f, 1)
for piv, f in palabra("Horizons", 1.15, -0.62, M_HORIZ, 14): animar_caida(piv, f, -1)   # sube: no cruza "Glossy"
for o in bpy.data.objects:
    if o.animation_data and o.animation_data.action:
        for fc in o.animation_data.action.fcurves:
            for kp in fc.keyframe_points: kp.interpolation = 'BEZIER'; kp.easing = 'AUTO'

# ---------------------------------------------------------------- burbujas (suben y se desvanecen antes del cuadro 44)
for i in range(16):
    r = random.uniform(0.05, 0.16)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=24, ring_count=12, location=(0, 0, 0))
    b = bpy.context.active_object; b.data.materials.append(M_BURBUJA)
    for p in b.data.polygons: p.use_smooth = True
    x = random.uniform(-3.6, 3.6); f0 = random.randint(10, 26); vida = random.randint(14, 20)
    y0 = random.uniform(-1.6, -0.6); y1 = y0 + random.uniform(1.6, 2.8)
    b.location = (x, y0, 0.4); b.scale = (0, 0, 0)
    b.keyframe_insert("location", frame=f0); b.keyframe_insert("scale", frame=f0)
    b.scale = (1, 1, 1); b.location = (x + random.uniform(-0.2, 0.2), y0 + 0.4, 0.4)
    b.keyframe_insert("scale", frame=f0 + 3); b.keyframe_insert("location", frame=f0 + 3)
    b.location = (x + random.uniform(-0.3, 0.3), y1, 0.4)
    b.keyframe_insert("location", frame=f0 + vida); b.keyframe_insert("scale", frame=f0 + vida - 2)
    b.scale = (1.4, 1.4, 1.4); b.keyframe_insert("scale", frame=f0 + vida)
    b.scale = (0, 0, 0); b.keyframe_insert("scale", frame=f0 + vida + 1)

# ---------------------------------------------------------------- luz, cámara y el brillo que barre
def area(nombre, pos, energia, tam, color=(1, 1, 1)):
    l = bpy.data.objects.new(nombre, bpy.data.lights.new(nombre, 'AREA')); col.objects.link(l)
    l.data.energy = energia; l.data.size = tam; l.data.color = color; l.location = pos
    l.rotation_euler = (Vector((0, 0, 0)) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    return l
area("Arriba", (0, 4, 5), 380, 5)             # el reflejo blanco de arriba de cada letra
area("Frente", (0, -1, 7), 110, 8, (0.9, 0.97, 1))
area("Contra", (0, 3, -4), 200, 6, (0.6, 0.9, 1))
barrido = area("Brillo", (-7, 0.5, 2.5), 0, 0.6)
barrido.data.shape = 'RECTANGLE'; barrido.data.size = 0.35; barrido.data.size_y = 6
barrido.rotation_euler = (0, 0, 0)
for f, x, e in ((55, -7, 0), (57, -6, 160), (78, 6, 160), (80, 7, 0), (82, 7, 0)):
    barrido.location.x = x; barrido.data.energy = e
    barrido.keyframe_insert("location", frame=f); barrido.data.keyframe_insert("energy", frame=f)

w = bpy.data.worlds.new("cielo"); sc.world = w; w.use_nodes = True
fondo = w.node_tree.nodes["Background"]; fondo.inputs["Color"].default_value = (0.55, 0.8, 1.0, 1); fondo.inputs["Strength"].default_value = 0.45

cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); col.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 8.0
cam.location = (0, 0.05, 12); cam.rotation_euler = (0, 0, 0)

# ---------------------------------------------------------------- render
# Cycles por CPU: Eevee necesita la GPU y con Unity abierto se queda sin memoria
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 40
sc.cycles.use_denoising = True
sc.cycles.max_bounces = 8; sc.cycles.transmission_bounces = 8; sc.cycles.transparent_max_bounces = 8
sc.render.film_transparent = True
sc.render.resolution_x, sc.render.resolution_y = 1280, 600
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGBA'
sc.render.image_settings.compression = 90
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = os.path.join(SALIDA, "logo_")
if prueba:
    for f in (20, 30, 44, 58):
        sc.frame_set(f); sc.render.filepath = os.path.join(SALIDA, f"logo_{f:04d}.png")
        bpy.ops.render.render(write_still=True)
else:
    bpy.ops.render.render(animation=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(raiz, "ArteFuente/Intro/Logo.blend"), compress=True)
print("[Logo] listo", SALIDA)

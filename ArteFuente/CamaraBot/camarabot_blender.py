# CamaraBot (Glossy Horizons): la camarita-personaje con la cara del HelperBot en su pantalla trasera.
# Se corre con Blender 4.5 sin ventana:
#   blender -b --factory-startup --python ArteFuente/CamaraBot/camarabot_blender.py -- <carpeta del proyecto> <modelo fuente .fbx o .blend> [--preview <carpeta>]
# El modelo fuente es "digital camera 3d model" (FBX de Tripo, ~5 M de triángulos, con texturas 4K en <nombre>.fbm).
# Importar ese FBX pide varios GB de memoria; también sirve un .blend que ya tenga la malla reducida y las texturas empacadas.
#
# Qué hace:
#   1. Importa el FBX, une vértices repetidos y lo reduce a ~60 mil triángulos (se ve igual, pesa 50 veces menos).
#   2. Lo gira 180°: la parte de atrás (la pantalla) queda mirando a -Y, igual que la cara del HelperBot,
#      así en Unity el "frente" del personaje (+Z) es la pantalla.
#   3. La parte de atrás del modelo fuente venía con relieve deformado: se tapa con una tapa trasera nueva (perla),
#      y encima: bisel negro brillante, la PANTALLA (material Camara_Pantalla, UV 0..1 = toda la cara),
#      4 botones lima a la derecha (piezas sueltas Boton_1..4 para que Unity los "presione") y 4 tornillos.
#   4. Exporta Assets/_Project/Core/Models/CamaraBot/CamaraBot.fbx, las texturas (color, normal, máscara
#      metálico R / suavidad A) a 2K, y guarda ArteFuente/CamaraBot/CamaraBot.blend para editar a mano.
#
# Jerarquía:  CamaraBot (vacío, en el piso)
#               ├ Cuerpo       (malla original reducida, material Camara_Cuerpo; origen en el centro del cuerpo)
#               ├ Tapa         (tapa trasera + bisel + tornillos: Camara_Tapa, Camara_Bisel, Camara_Tornillo)
#               ├ Pantalla     (material Camara_Pantalla; la cara la dibuja Unity)
#               └ Boton_1..4   (material Camara_Boton; origen en la base, se hunden hacia +Y local de Blender)
# En Unity, CamaraBotBuilder agrupa todo bajo un pivote "Camara" (centro del cuerpo) que levita e inclina.
import bpy, bmesh, math, os, sys, glob
import numpy as np
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
raiz = args[0] if len(args) > 0 else os.getcwd()
fuente = args[1] if len(args) > 1 else ""
preview = args[args.index("--preview") + 1] if "--preview" in args else ""

DIR_MOD = os.path.join(raiz, "Assets/_Project/Core/Models/CamaraBot")
DIR_ART = os.path.join(raiz, "ArteFuente/CamaraBot")
os.makedirs(DIR_MOD, exist_ok=True)
os.makedirs(DIR_ART, exist_ok=True)

TRIANGULOS = 60000
TEX = 2048

# ---- medidas de la parte trasera (ya girada: mira a -Y). El dorso del modelo es plano en y = -0.172
DORSO = -0.172
CENTRO_Z = 0.377                  # mitad de la altura del cuerpo (0 .. 0.755)
TAPA = dict(x=0.0, z=0.325, w=0.74, h=0.47, r=0.07, y0=-0.160, y1=-0.183)
BISEL = dict(x=-0.065, z=0.325, w=0.48, h=0.375, r=0.045, y0=-0.178, y1=-0.191)
PANTALLA = dict(x=-0.065, z=0.325, w=0.42, h=0.315, r=0.022, y=-0.1918)
BOTONES_X = 0.268
BOTONES_Z = [0.457, 0.369, 0.281, 0.193]
BOTON_R = 0.034
TORNILLOS = [(-0.335, 0.13), (0.335, 0.13), (-0.335, 0.52), (0.335, 0.52)]
ASPECTO_PANTALLA = PANTALLA["w"] / PANTALLA["h"]


# ================================================================== utilidades
def material(nombre, color, metal=0.0, rugosidad=0.3, emision=None):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.use_nodes = True
    m.diffuse_color = (*color, 1.0)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rugosidad
    if emision is not None:
        bsdf.inputs["Emission Color"].default_value = (*emision, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 1.0
    return m


def contorno_redondeado(w, h, r, seg=10):
    """Puntos (x, z) de un rectángulo de esquinas redondeadas, centrado en 0, sentido antihorario."""
    pts = []
    esquinas = [(w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)]
    for cx, cz, a0 in esquinas:
        for i in range(seg + 1):
            a = math.radians(a0 + 90 * i / seg)
            pts.append((cx + math.cos(a) * r, cz + math.sin(a) * r))
    return pts


def prisma_redondeado(bm, cx, cz, w, h, r, y0, y1, mat_idx=0):
    """Rectángulo redondeado extruido entre y0 (atrás) y y1 (adelante, mirando a -Y)."""
    pts = contorno_redondeado(w, h, r)
    atras = [bm.verts.new((cx + x, y0, cz + z)) for x, z in pts]
    frente = [bm.verts.new((cx + x, y1, cz + z)) for x, z in pts]
    n = len(pts)
    caras = [bm.faces.new(frente), bm.faces.new(list(reversed(atras)))]
    for i in range(n):
        j = (i + 1) % n
        caras.append(bm.faces.new((atras[i], atras[j], frente[j], frente[i])))
    for f in caras:
        f.material_index = mat_idx
    return caras


def cilindro_y(bm, cx, cz, radio, y0, y1, mat_idx=0, seg=32):
    atras, frente = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        x, z = cx + math.cos(a) * radio, cz + math.sin(a) * radio
        atras.append(bm.verts.new((x, y0, z)))
        frente.append(bm.verts.new((x, y1, z)))
    caras = [bm.faces.new(frente), bm.faces.new(list(reversed(atras)))]
    for i in range(seg):
        j = (i + 1) % seg
        caras.append(bm.faces.new((atras[i], atras[j], frente[j], frente[i])))
    for f in caras:
        f.material_index = mat_idx
    return caras


def objeto(nombre, bm, materiales):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(ob)
    for m in materiales:
        me.materials.append(m)
    return ob


def biselar(ob, ancho, segmentos=3, angulo=50):
    m = ob.modifiers.new("b", "BEVEL")
    m.width = ancho; m.segments = segmentos; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(angulo)
    m.harden_normals = True
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier=m.name)
    for p in ob.data.polygons:
        p.use_smooth = True


def emparentar(hijo, padre):
    mw = hijo.matrix_world.copy()
    hijo.parent = padre
    hijo.matrix_world = mw


def origen_en(ob, punto):
    """Mueve el origen del objeto a 'punto' (mundo) sin mover la malla."""
    d = Vector(punto) - ob.location
    ob.data.transform(Matrix.Translation(-d))
    ob.location = Vector(punto)


# ================================================================== 1. modelo fuente
if fuente.lower().endswith(".blend"):
    # fuente ya reducida (un .blend con la malla y sus texturas empacadas): usa mucha menos memoria
    bpy.ops.wm.open_mainfile(filepath=fuente)
    for img in bpy.data.images:
        if img.packed_file is None and img.source == 'FILE':
            img.reload()
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fuente)
cuerpo = [o for o in bpy.data.objects if o.type == 'MESH'][0]
for o in [o for o in bpy.data.objects if o != cuerpo]:
    bpy.data.objects.remove(o)
cuerpo.name = cuerpo.data.name = "Cuerpo"
bpy.context.view_layer.objects.active = cuerpo
cuerpo.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=0.0002)
bpy.ops.object.mode_set(mode='OBJECT')
dec = cuerpo.modifiers.new("dec", 'DECIMATE')
dec.ratio = min(1.0, TRIANGULOS / max(1, len(cuerpo.data.polygons)))
dec.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier="dec")
for p in cuerpo.data.polygons:
    p.use_smooth = True
print(f"[CamaraBot] cuerpo reducido a {len(cuerpo.data.polygons)} triángulos")

# 2. girar 180° para que la pantalla quede mirando a -Y
cuerpo.data.transform(Matrix.Rotation(math.pi, 4, 'Z'))

# texturas del modelo fuente -> 2K para Unity
imgs = {}
for img in bpy.data.images:
    n = img.name.lower()
    for clave in ("basecolor", "normal", "roughness", "metallic"):
        if clave in n:
            imgs[clave] = img


def a_numpy(img):
    img.scale(TEX, TEX)
    a = np.empty(TEX * TEX * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(TEX, TEX, 4)


def guardar(nombre, datos, colorspace):
    out = bpy.data.images.new(nombre, TEX, TEX, alpha=True)
    out.colorspace_settings.name = colorspace
    out.pixels.foreach_set(datos.astype(np.float32).ravel())
    out.filepath_raw = os.path.join(DIR_MOD, nombre + ".png")
    out.file_format = 'PNG'
    out.save()
    out.filepath = out.filepath_raw      # al guardar el .blend la ruta queda relativa (relative_remap)
    out.source = 'FILE'
    return out


img_color = guardar("CamaraBot_Color", a_numpy(imgs["basecolor"]), 'sRGB')
img_normal = guardar("CamaraBot_Normal", a_numpy(imgs["normal"]), 'Non-Color')
rug = a_numpy(imgs["roughness"])[..., 0]
met = a_numpy(imgs["metallic"])[..., 0]
mascara = np.zeros((TEX, TEX, 4), np.float32)
mascara[..., 0] = met
mascara[..., 1] = 1.0
mascara[..., 3] = 1.0 - rug          # URP: suavidad en el alfa
img_mascara = guardar("CamaraBot_Mascara", mascara, 'Non-Color')

# material del cuerpo con las texturas nuevas (solo para verlo en Blender; en Unity lo arma CamaraBotBuilder)
m_cuerpo = bpy.data.materials.new("Camara_Cuerpo")
m_cuerpo.use_nodes = True
nt = m_cuerpo.node_tree
bsdf = nt.nodes["Principled BSDF"]
tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = img_color
nt.links.new(tc.outputs["Color"], bsdf.inputs["Base Color"])
tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img_normal
nm = nt.nodes.new("ShaderNodeNormalMap")
nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
bsdf.inputs["Roughness"].default_value = 0.3
cuerpo.data.materials.clear()
cuerpo.data.materials.append(m_cuerpo)
for img in list(imgs.values()):
    bpy.data.images.remove(img)
for m in [m for m in bpy.data.materials if m.users == 0]:
    bpy.data.materials.remove(m)

# ================================================================== 3. parte de atrás nueva
m_tapa = material("Camara_Tapa", (0.90, 0.92, 0.93), 0.0, 0.18)
m_bisel = material("Camara_Bisel", (0.025, 0.03, 0.04), 0.0, 0.08)
m_tornillo = material("Camara_Tornillo", (0.45, 0.48, 0.52), 1.0, 0.3)
m_boton = material("Camara_Boton", (0.86, 0.93, 0.25), 0.0, 0.12)
m_pantalla = material("Camara_Pantalla", (0.45, 0.97, 1.0), 0.0, 0.05, emision=(0.45, 0.97, 1.0))

# tapa trasera (perla), con bisel suave en los bordes
bm = bmesh.new()
prisma_redondeado(bm, TAPA["x"], TAPA["z"], TAPA["w"], TAPA["h"], TAPA["r"], TAPA["y0"], TAPA["y1"], 0)
tapa = objeto("Tapa", bm, [m_tapa, m_bisel, m_tornillo])
biselar(tapa, 0.008, 4)

# bisel negro de la pantalla y tornillos: se agregan a la tapa (un solo objeto, varios materiales)
bm = bmesh.new()
prisma_redondeado(bm, BISEL["x"], BISEL["z"], BISEL["w"], BISEL["h"], BISEL["r"], BISEL["y0"], BISEL["y1"], 1)
bisel = objeto("Bisel", bm, [m_tapa, m_bisel, m_tornillo])
biselar(bisel, 0.005, 3)
bm = bmesh.new()
for x, z in TORNILLOS:
    cilindro_y(bm, x, z, 0.014, TAPA["y1"] + 0.002, TAPA["y1"] - 0.004, 2, 20)
    # ranura en cruz
    for ang in (45, 135):
        a = math.radians(ang)
        dx, dz = math.cos(a) * 0.011, math.sin(a) * 0.011
        px, pz = -math.sin(a) * 0.0018, math.cos(a) * 0.0018
        v = [bm.verts.new((x - dx + px, TAPA["y1"] - 0.0042, z - dz + pz)), bm.verts.new((x + dx + px, TAPA["y1"] - 0.0042, z + dz + pz)),
             bm.verts.new((x + dx - px, TAPA["y1"] - 0.0042, z + dz - pz)), bm.verts.new((x - dx - px, TAPA["y1"] - 0.0042, z - dz - pz))]
        f = bm.faces.new(v); f.material_index = 1
tornillos = objeto("Tornillos", bm, [m_tapa, m_bisel, m_tornillo])
biselar(tornillos, 0.0015, 2)
bpy.ops.object.select_all(action='DESELECT')
for o in (tapa, bisel, tornillos):
    o.select_set(True)
bpy.context.view_layer.objects.active = tapa
bpy.ops.object.join()
tapa = bpy.context.view_layer.objects.active
tapa.name = tapa.data.name = "Tapa"

# pantalla: cara plana con UV 0..1 en todo el rectángulo (la textura de la cara llena la pantalla)
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
pts = contorno_redondeado(PANTALLA["w"], PANTALLA["h"], PANTALLA["r"], 8)
vs = [bm.verts.new((PANTALLA["x"] + x, PANTALLA["y"], PANTALLA["z"] + z)) for x, z in pts]
f = bm.faces.new(list(reversed(vs)))            # normal hacia -Y
for loop in f.loops:
    co = loop.vert.co
    # vista desde -Y: la derecha del que mira es +X
    loop[uv].uv = ((co.x - PANTALLA["x"]) / PANTALLA["w"] + 0.5, (co.z - PANTALLA["z"]) / PANTALLA["h"] + 0.5)
bmesh.ops.triangulate(bm, faces=[f])
pantalla = objeto("Pantalla", bm, [m_pantalla])

# botones lima (cada uno suelto, origen en la base para "presionarlos" en Unity)
botones = []
for i, z in enumerate(BOTONES_Z):
    bm = bmesh.new()
    cilindro_y(bm, BOTONES_X, z, BOTON_R, TAPA["y1"] + 0.004, TAPA["y1"] - 0.018, 0, 40)
    b = objeto(f"Boton_{i + 1}", bm, [m_boton])
    biselar(b, 0.009, 5, 40)
    origen_en(b, (BOTONES_X, TAPA["y1"], z))
    botones.append(b)
# aro oscuro alrededor de cada botón (como el engaste de la referencia)
bm = bmesh.new()
for z in BOTONES_Z:
    cilindro_y(bm, BOTONES_X, z, BOTON_R + 0.006, TAPA["y1"] + 0.002, TAPA["y1"] - 0.003, 0, 40)
aros = objeto("Aros", bm, [m_tornillo])
biselar(aros, 0.0015, 2)
bpy.ops.object.select_all(action='DESELECT')
aros.select_set(True); tapa.select_set(True)
bpy.context.view_layer.objects.active = tapa
bpy.ops.object.join()
tapa = bpy.context.view_layer.objects.active
tapa.name = tapa.data.name = "Tapa"
# limpiar ranuras de material duplicadas tras unir
bpy.ops.object.mode_set(mode='OBJECT')

# ================================================================== jerarquía
# Todo cuelga directo de la raíz (vacío en el origen, sin giro): con "Bake Space Transform" el exportador
# guarda mal los hijos de un vacío que NO está en el origen (quedaban girados 90°). El pivote "Camara"
# lo crea CamaraBotBuilder en Unity, en el centro del cuerpo (origen de Cuerpo/Tapa/Pantalla).
raiz_ob = bpy.data.objects.new("CamaraBot", None)
bpy.context.collection.objects.link(raiz_ob)
for o in (cuerpo, tapa, pantalla):
    origen_en(o, (0, 0, CENTRO_Z))
bpy.context.view_layer.update()
for o in (cuerpo, tapa, pantalla, *botones):
    emparentar(o, raiz_ob)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.material_slot_remove_unused()

# ================================================================== 4. exportar
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(DIR_MOD, "CamaraBot.fbx"), use_selection=True,
                         object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                         use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
print(f"[CamaraBot] aspecto de la pantalla = {ASPECTO_PANTALLA:.3f}")

# ================================================================== vista previa (opcional)
if preview:
    os.makedirs(preview, exist_ok=True)
    # cara de prueba (cian con ojos blancos en pastilla, como el HelperBot) solo para la imagen
    W, H = 256, int(256 / ASPECTO_PANTALLA)
    yy, xx = np.mgrid[0:H, 0:W]
    u, v = (xx + 0.5) / W, (yy + 0.5) / H
    px_ = (u - 0.5) * ASPECTO_PANTALLA; py_ = v - 0.5
    fondo = np.stack([0.30 + 0.32 * v, 0.90 + 0.10 * v, 0.98 + 0.02 * v], -1)
    def capsula(px, py, ax, ay, bx, by, r):
        pa = np.stack([px - ax, py - ay], -1); ba = np.array([bx - ax, by - ay])
        h = np.clip((pa @ ba) / max(1e-6, ba @ ba), 0, 1)
        return np.linalg.norm(pa - h[..., None] * ba, axis=-1) - r
    d = np.minimum(capsula(px_, py_, -0.2, 0.005, -0.2, 0.155, 0.034), capsula(px_, py_, 0.2, 0.005, 0.2, 0.155, 0.034))
    sonrisa = np.where(py_ + 0.15 <= 0, np.abs(np.hypot(px_, py_ + 0.15) - 0.09) - 0.02, 1)
    d = np.minimum(d, sonrisa)
    a = np.clip(0.5 - d * H, 0, 1)[..., None]
    col = fondo * (1 - a) + a
    rgba = np.concatenate([col, np.ones((H, W, 1))], -1)
    cara = bpy.data.images.new("cara_prueba", W, H)
    cara.pixels.foreach_set(rgba.astype(np.float32).ravel())
    nt = m_pantalla.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = cara
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); nt.links.new(t.outputs["Color"], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = 0.8

    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 900, 700
    sc.render.film_transparent = False
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.92, 0.95, 0.97, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    sol = bpy.data.objects.new("sol", bpy.data.lights.new("sol", 'SUN')); sol.data.energy = 3.5
    sol.rotation_euler = (math.radians(50), 0, math.radians(-30)); sc.collection.objects.link(sol)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 60
    centro = Vector((0, 0, CENTRO_Z))
    for nombre, pos in {"atras": (0, -2.4, CENTRO_Z + 0.25), "tres_cuartos": (1.5, -1.9, CENTRO_Z + 0.55), "frente": (-0.6, 2.3, CENTRO_Z + 0.35)}.items():
        cam.location = Vector(pos)
        cam.rotation_euler = (centro - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(preview, nombre + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.images.remove(cara)
    for o in (sol, cam):
        bpy.data.objects.remove(o)
    nt.nodes.remove(t)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(DIR_ART, "CamaraBot.blend"), relative_remap=True)
bpy.ops.file.make_paths_relative()       # texturas -> //../../Assets/... (el .blend no las empaca)
bpy.ops.wm.save_mainfile()
print("[CamaraBot] listo")

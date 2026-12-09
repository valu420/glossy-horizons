# Aeropedia (Glossy Horizons, épica E12): el aparato de mano que abre la Aeropedia.
# Se abre como una tablet horizontal: las dos agarraderas se deslizan hacia los lados y entre ellas
# sale una pantalla de vidrio donde Unity dibuja la cara del robot al encenderse y luego la Aeropedia.
#
# Se corre con Blender 4.5 sin ventana:
#   blender -b --factory-startup --python ArteFuente/Aeropedia/aeropedia_blender.py -- <carpeta del proyecto> <fuente .fbx o .blend> [--preview <carpeta>]
# La fuente es "handheld game console 3d model" (FBX de Tripo, ~5 M de triángulos, texturas 4K en <nombre>.fbm).
# Importar ese FBX pide mucha memoria; sirve también un .blend con la malla ya reducida y las texturas empacadas.
#
# Qué hace:
#   1. Reduce la malla a ~110 mil triángulos.
#   2. Cambia la textura borrosa por materiales limpios: cada cara se clasifica por el color de la textura
#      (carcasa aqua, perla, lima, aqua claro) y se suaviza la clasificación para que no queden manchas
#      (así desaparecen también las letras de los botones).
#   3. Corta el vidrio del modelo y separa las dos agarraderas (TapaIzquierda, TapaDerecha) con el origen
#      en su borde interior. El hueco del corte se tapa.
#   4. Crea un vidrio nuevo, delgado y limpio (Vidrio) y, delante, la Pantalla (UV 0..1 = toda la cara,
#      material Aeropedia_Pantalla): la cara del robot y la interfaz las dibuja Unity.
#   5. Exporta Assets/_Project/Core/Models/Aeropedia/Aeropedia.fbx y guarda ArteFuente/Aeropedia/Aeropedia.blend.
#
# Jerarquía (Blender: X ancho, Z alto, la pantalla mira a -Y; en Unity el frente queda en +Z):
#   Aeropedia (vacío en el origen)
#     ├ TapaIzquierda  origen en x = -BORDE  (abierta: x = -BORDE; cerrada: x = 0)
#     ├ TapaDerecha    origen en x = +BORDE  (abierta: x = +BORDE; cerrada: x = 0)
#     ├ Vidrio         origen en el centro   (abierta: escala X = 1; cerrada: escala X = 0)
#     └ Pantalla       origen en el centro   (igual que Vidrio)
# Para abrirla en Unity basta animar un valor 0..1: tapas en ±BORDE·t y escala X del vidrio = t.
import bpy, bmesh, math, os, sys, colorsys
import numpy as np
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
raiz = args[0] if len(args) > 0 else os.getcwd()
fuente = args[1] if len(args) > 1 else ""
preview = args[args.index("--preview") + 1] if "--preview" in args else ""
# por defecto se conserva la textura original del modelo (botones con letras, detalles del plástico); con --limpio
# se cambia por materiales lisos clasificados por color (versión anterior)
TEXTURA = "--limpio" not in args

DIR_MOD = os.path.join(raiz, "Assets/_Project/Core/Models/Aeropedia")
DIR_ART = os.path.join(raiz, "ArteFuente/Aeropedia")
os.makedirs(DIR_MOD, exist_ok=True)
os.makedirs(DIR_ART, exist_ok=True)

TRIANGULOS = 110000
BORDE = 0.2545            # donde termina el vidrio del modelo y empieza el riel blanco de cada agarradera
CENTRO_Z = 0.241          # mitad de la altura del vidrio
VIDRIO = dict(x=0.262, y0=-0.019, y1=0.013, z0=0.040, z1=0.442, r=0.010)   # entra un poco en los rieles
PANTALLA = dict(x=0.236, z0=0.058, z1=0.424, y=-0.0196)                    # cara frontal del vidrio
ASPECTO_PANTALLA = (2 * PANTALLA["x"]) / (PANTALLA["z1"] - PANTALLA["z0"])

# ---------------------------------------------------------------- materiales
def material(nombre, color, metal=0.0, rugosidad=0.25, alfa=1.0, emision=None, transmision=0.0):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.use_nodes = True
    m.diffuse_color = (*color, alfa)
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rugosidad
    b.inputs["Coat Weight"].default_value = 0.6
    b.inputs["Coat Roughness"].default_value = 0.05
    if transmision:
        b.inputs["Transmission Weight"].default_value = transmision
        b.inputs["IOR"].default_value = 1.45
    if alfa < 1.0:
        b.inputs["Alpha"].default_value = alfa
        m.surface_render_method = 'BLENDED'
    if emision is not None:
        b.inputs["Emission Color"].default_value = (*emision, 1.0)
        b.inputs["Emission Strength"].default_value = 1.0
    return m

ORDEN = ["carcasa", "perla", "lima", "aqua"]

# ---------------------------------------------------------------- 1. fuente
if fuente.lower().endswith(".blend"):
    bpy.ops.wm.open_mainfile(filepath=fuente)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fuente, use_custom_normals=False)
# los materiales se crean después de abrir el archivo (abrirlo borra los anteriores)
M = {
    "carcasa": material("Aeropedia_Carcasa", (0.02, 0.48, 0.74), rugosidad=0.10, transmision=0.30),
    "perla":   material("Aeropedia_Perla", (0.93, 0.95, 0.97), rugosidad=0.22),
    "lima":    material("Aeropedia_Lima", (0.48, 0.86, 0.18), rugosidad=0.15),
    "aqua":    material("Aeropedia_AquaClaro", (0.55, 0.86, 0.92), rugosidad=0.18),
}
M_VIDRIO = material("Aeropedia_Vidrio", (0.75, 0.95, 1.0), rugosidad=0.03, alfa=0.35, transmision=0.9)
M_PANTALLA = material("Aeropedia_Pantalla", (0.45, 0.97, 1.0), rugosidad=0.05, emision=(0.45, 0.97, 1.0))

# textura original de Tripo en 4K para Unity (a 2048 se veía borrosa de cerca): color y relieve. El color se aclara
# y se aviva un poco (Tripo "hornea" sombras en la textura y el plástico se veía apagado)
if TEXTURA:
    for tipo, espacio in (("basecolor", "sRGB"), ("normal", "Non-Color")):
        im = next(i for i in bpy.data.images if tipo in i.name.lower())
        im.colorspace_settings.name = espacio
        c = im.copy(); c.colorspace_settings.name = espacio
        if tuple(c.size) != (4096, 4096): c.scale(4096, 4096)
        nueva = bpy.data.images.new(f"Aeropedia_{tipo}", 4096, 4096)
        nueva.colorspace_settings.name = espacio
        pix = np.empty(4096 * 4096 * 4, dtype=np.float32); c.pixels.foreach_get(pix)
        if tipo == "basecolor":
            rgb = pix.reshape(-1, 4)[:, :3]
            rgb[:] = np.clip(rgb, 0, 1) ** 0.82                                   # más claro (sombras horneadas)
            lum = rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
            rgb[:] = np.clip(lum[:, None] + (rgb - lum[:, None]) * 1.15, 0, 1)    # un poco más vivo
        nueva.pixels.foreach_set(pix)
        nueva.filepath_raw = os.path.join(DIR_MOD, f"Aeropedia_{tipo}.jpg"); nueva.file_format = 'JPEG'
        nueva.save()
        bpy.data.images.remove(c)
        print(f"[Aeropedia] textura {tipo} guardada")

mallas = [o for o in bpy.data.objects if o.type == 'MESH' and o.name != "Cube"]
cuerpo = max(mallas, key=lambda o: len(o.data.polygons))
for o in [o for o in bpy.data.objects if o != cuerpo]:
    bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = cuerpo
cuerpo.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
n = len(cuerpo.data.polygons)
if n > TRIANGULOS * 1.1:
    d = cuerpo.modifiers.new("dec", 'DECIMATE'); d.ratio = TRIANGULOS / n
    bpy.ops.object.modifier_apply(modifier="dec")
print(f"[Aeropedia] triángulos {n} -> {len(cuerpo.data.polygons)}")

# enderezar: Tripo generó el aparato inclinado hacia atrás (desde una imagen en tres cuartos). La inclinación
# se mide con el vidrio del modelo (|x| < 0.2): su centro en y avanza con la altura. Se gira en X hasta que
# quede vertical, se apoya en z = 0 y se centra el vidrio en y = 0.
def vertices(ob):
    k = len(ob.data.vertices); c = np.empty(k * 3); ob.data.vertices.foreach_get("co", c)
    return c.reshape(-1, 3)
co = vertices(cuerpo)
vid = co[np.abs(co[:, 0]) < 0.2]
pend = np.polyfit(vid[:, 2], vid[:, 1], 1)[0]
angulo = math.atan(pend)
cuerpo.data.transform(Matrix.Rotation(angulo, 4, 'X'))
co = vertices(cuerpo)
vid = co[np.abs(co[:, 0]) < 0.2]
cuerpo.data.transform(Matrix.Translation((0, -np.median(vid[:, 1]), -co[:, 2].min())))
co = vertices(cuerpo)
vid = co[np.abs(co[:, 0]) < 0.2]
z0v, z1v = np.percentile(vid[:, 2], 0.5), np.percentile(vid[:, 2], 99.5)
CENTRO_Z = float((z0v + z1v) / 2)
VIDRIO.update(z0=float(z0v), z1=float(z1v))
PANTALLA.update(z0=float(z0v + 0.018), z1=float(z1v - 0.018))
ASPECTO_PANTALLA = (2 * PANTALLA["x"]) / (PANTALLA["z1"] - PANTALLA["z0"])
print(f"[Aeropedia] enderezado {math.degrees(angulo):.1f}°, vidrio z {z0v:.3f}..{z1v:.3f}, alto total {co[:, 2].max():.3f}")

# ---------------------------------------------------------------- 2. clasificar caras por color
me = cuerpo.data
img = next(i for i in bpy.data.images if "basecolor" in i.name.lower())
if img.packed_file is None and img.source == 'FILE':
    img.reload()
img.scale(1024, 1024)
W = H = 1024
px = np.empty(W * H * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)[:, :, :3]

nl = len(me.loops)
uv = np.empty(nl * 2, dtype=np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
ix = np.clip((uv[:, 0] % 1.0) * W, 0, W - 1).astype(int)
iy = np.clip((uv[:, 1] % 1.0) * H, 0, H - 1).astype(int)
col_loop = px[iy, ix]
inicio = np.empty(len(me.polygons), dtype=np.int32); me.polygons.foreach_get("loop_start", inicio)
col = np.add.reduceat(col_loop, inicio, axis=0) / np.diff(np.append(inicio, nl))[:, None]

r, g, b = col[:, 0], col[:, 1], col[:, 2]
mx_, mn_ = col.max(1), col.min(1)
v = mx_; s = np.where(mx_ > 1e-6, (mx_ - mn_) / np.maximum(mx_, 1e-6), 0)
h = np.zeros_like(v)
d_ = np.maximum(mx_ - mn_, 1e-6)
h = np.where(mx_ == r, ((g - b) / d_) % 6, np.where(mx_ == g, (b - r) / d_ + 2, (r - g) / d_ + 4)) * 60
etiqueta = np.zeros(len(col), dtype=np.int32)                         # 0 carcasa
etiqueta[(s < 0.16) & (v > 0.55)] = 1                                  # perla
etiqueta[(h > 55) & (h < 115) & (s > 0.28) & (v > 0.35)] = 2           # lima
etiqueta[(h > 150) & (h < 215) & (s >= 0.16) & (s < 0.40) & (v > 0.62)] = 3   # aqua claro (palancas, botones)
print("[Aeropedia] clases antes de suavizar", np.bincount(etiqueta, minlength=4))

# suavizar: cada cara toma la clase mayoritaria entre ella y sus vecinas (quita letras y manchas)
ne = len(me.edges)
le = np.empty(nl, dtype=np.int32); me.loops.foreach_get("edge_index", le)
lf = np.repeat(np.arange(len(me.polygons)), np.diff(np.append(inicio, nl)))
orden = np.argsort(le, kind="stable"); le_o, lf_o = le[orden], lf[orden]
mismo = le_o[1:] == le_o[:-1]
pares = np.stack([lf_o[:-1][mismo], lf_o[1:][mismo]], 1)
for _ in range(4):
    votos = np.zeros((len(col), 4)); votos[np.arange(len(col)), etiqueta] += 1.5
    np.add.at(votos, (pares[:, 0], etiqueta[pares[:, 1]]), 1)
    np.add.at(votos, (pares[:, 1], etiqueta[pares[:, 0]]), 1)
    etiqueta = votos.argmax(1)
print("[Aeropedia] clases después", np.bincount(etiqueta, minlength=4))

# la textura de Tripo trae reflejos "pintados" (manchas blancas sobre la carcasa). Las piezas blancas de
# verdad son los rieles junto al vidrio, las esquinas de arriba y los botones, que sobresalen del frente;
# una mancha blanca sobre la cara plana de adelante o de atrás vuelve a ser carcasa.
nf = len(me.polygons)
nor = np.empty(nf * 3); me.polygons.foreach_get("normal", nor); nor = nor.reshape(-1, 3)
cen = np.empty(nf * 3); me.polygons.foreach_get("center", cen); cen = cen.reshape(-1, 3)
ax = np.abs(cen[:, 0])
riel = (ax >= BORDE - 0.002) & (ax <= BORDE + 0.05)
esquina = (ax > 0.40) & (cen[:, 2] > 0.38)
# superficie de la carcasa al frente, por celdas de 1 cm (x, z): mediana de y de las caras aqua que miran al frente
CEL = 0.01
cx = np.floor((cen[:, 0] + 0.5) / CEL).astype(int); cz = np.floor(cen[:, 2] / CEL).astype(int)
NX, NZ = cx.max() + 3, cz.max() + 3
sup = np.full((NX, NZ), np.nan)
frente = nor[:, 1] < -0.3
base = frente & (etiqueta == 0)
from collections import defaultdict
celdas = defaultdict(list)
for i in np.nonzero(base)[0]:
    celdas[(cx[i], cz[i])].append(cen[i, 1])
for (i, j), ys in celdas.items():
    sup[i, j] = np.median(ys)
def superficie(i, j):
    v = sup[max(i - 2, 0):i + 3, max(j - 2, 0):j + 3]
    v = v[~np.isnan(v)]
    return np.median(v) if len(v) else np.nan
sobresale = np.zeros(nf, dtype=bool)
claro = (etiqueta == 1) | (etiqueta == 3)          # perla y aqua claro: solo en rieles, esquinas y lo que sobresale
for i in np.nonzero(claro & frente)[0]:
    s_ = superficie(cx[i], cz[i])
    sobresale[i] = np.isnan(s_) or cen[i, 1] < s_ - 0.004
mancha = claro & ~(frente & sobresale) & ~((etiqueta == 1) & riel)   # las esquinas de arriba salían manchadas: carcasa
etiqueta[mancha] = 0
print("[Aeropedia] manchas blancas quitadas", int(mancha.sum()), "clases", np.bincount(etiqueta, minlength=4))

# islas sueltas: un grupo de caras claras (perla, lima, aqua claro) conectadas entre sí que suma poca área es una
# mancha de la textura, no una pieza (los botones, las palancas y los rieles son islas grandes). Vuelve a carcasa.
area = np.empty(nf); me.polygons.foreach_get("area", area)
AREA_MIN = {1: 0.0012, 2: 0.00025, 3: 0.0006}       # m² (el aparato mide 1 m de ancho)
padre = np.arange(nf)
def raiz(i):
    while padre[i] != i:
        padre[i] = padre[padre[i]]; i = padre[i]
    return i
mismos = pares[etiqueta[pares[:, 0]] == etiqueta[pares[:, 1]]]
for a_, b_ in mismos:
    ra, rb = raiz(a_), raiz(b_)
    if ra != rb: padre[ra] = rb
raices = np.array([raiz(i) for i in range(nf)])
area_isla = np.bincount(raices, weights=area, minlength=nf)
sueltas = np.zeros(nf, dtype=bool)
for k, minimo in AREA_MIN.items():
    sueltas |= (etiqueta == k) & (area_isla[raices] < minimo)
etiqueta[sueltas] = 0
print("[Aeropedia] islas sueltas quitadas", int(sueltas.sum()), "clases", np.bincount(etiqueta, minlength=4))

# borde de arriba: los reflejos blancos sobre la cara superior (fuera de los rieles y de las esquinas de los extremos)
arriba_ = ((nor[:, 2] > 0.15) | (cen[:, 2] > 0.40)) & ~riel & ((etiqueta == 1) | (etiqueta == 3))
etiqueta[arriba_] = 0
print("[Aeropedia] reflejos de arriba quitados", int(arriba_.sum()))

# huequitos de carcasa dentro de una pieza clara (puntitos azules en la cruceta o en las palancas): toman la clase
# de sus vecinas
for _ in range(2):
    padre = np.arange(nf)
    mismos = pares[etiqueta[pares[:, 0]] == etiqueta[pares[:, 1]]]
    for a_, b_ in mismos:
        ra, rb = raiz(a_), raiz(b_)
        if ra != rb: padre[ra] = rb
    raices = np.array([raiz(i) for i in range(nf)])
    area_isla = np.bincount(raices, weights=area, minlength=nf)
    hueco = (etiqueta == 0) & (area_isla[raices] < 0.0015)
    if not hueco.any(): break
    votos = np.zeros((nf, 4))
    np.add.at(votos, (pares[:, 0], etiqueta[pares[:, 1]]), 1)
    np.add.at(votos, (pares[:, 1], etiqueta[pares[:, 0]]), 1)
    votos[:, 0] = 0
    vecina = votos.argmax(1)
    cambia = hueco & (votos.max(1) > 0)
    etiqueta[cambia] = vecina[cambia]
    print("[Aeropedia] huequitos rellenados", int(cambia.sum()))

me.materials.clear()
for k in ORDEN:
    me.materials.append(M[k])
me.polygons.foreach_set("material_index", etiqueta.astype(np.int32))
for p in me.polygons:
    p.use_smooth = True
me.update()

if not TEXTURA:
    # la superficie de Tripo trae bultos (los reflejos pintados también se modelaron): con plástico brillante se ven
    # vetas. Se alisa la carcasa (solo los vértices rodeados de carcasa, así los botones y los rieles no se deforman).
    fv_ini = np.empty(len(me.polygons), dtype=np.int32); me.polygons.foreach_get("loop_start", fv_ini)
    lv = np.empty(len(me.loops), dtype=np.int32); me.loops.foreach_get("vertex_index", lv)
    lf2 = np.repeat(np.arange(len(me.polygons)), np.diff(np.append(fv_ini, len(me.loops))))
    no_carcasa = np.zeros(len(me.vertices), dtype=bool)
    no_carcasa[lv[etiqueta[lf2] != 0]] = True
    grupo = cuerpo.vertex_groups.new(name="alisar")
    grupo.add([int(i) for i in np.nonzero(~no_carcasa)[0]], 1.0, 'REPLACE')
    lis = cuerpo.modifiers.new("alisar", 'LAPLACIANSMOOTH')
    lis.vertex_group = "alisar"; lis.iterations = 12; lis.lambda_factor = 0.6
    lis.use_volume_preserve = True; lis.use_normalized = True
    bpy.ops.object.modifier_apply(modifier="alisar")
    if "alisar" in cuerpo.vertex_groups: cuerpo.vertex_groups.remove(cuerpo.vertex_groups["alisar"])
    print("[Aeropedia] carcasa alisada")
else:
    # todo el cuerpo con la textura original (la clasificación solo se usa en el modo --limpio)
    me.polygons.foreach_set("material_index", np.zeros(len(me.polygons), dtype=np.int32)); me.update()
    tex_ = bpy.data.images.get("Aeropedia_basecolor")
    nt_ = M["carcasa"].node_tree; bsdf_ = nt_.nodes["Principled BSDF"]
    bsdf_.inputs["Transmission Weight"].default_value = 0.0
    nodo_ = nt_.nodes.new("ShaderNodeTexImage"); nodo_.image = tex_
    nt_.links.new(nodo_.outputs["Color"], bsdf_.inputs["Base Color"])
    print("[Aeropedia] cuerpo con la textura original")

# ---------------------------------------------------------------- 3. cortar el vidrio y separar las tapas
def origen_en(ob, punto):
    d = Vector(punto) - ob.location
    ob.data.transform(Matrix.Translation(-d))
    ob.location = Vector(punto)

def tapa(nombre, lado):
    ob = cuerpo.copy(); ob.data = cuerpo.data.copy(); ob.name = ob.data.name = nombre
    bpy.context.collection.objects.link(ob)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    corte = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:],
                                   plane_co=(lado * BORDE, 0, 0), plane_no=(lado, 0, 0))
    fuera = [f for f in bm.faces if f.calc_center_median().x * lado < BORDE - 1e-5]
    bmesh.ops.delete(bm, geom=fuera, context='FACES')
    borde = [e for e in bm.edges if e.is_boundary]
    lleno = bmesh.ops.holes_fill(bm, edges=borde, sides=0)
    for f in lleno["faces"]:
        f.material_index = ORDEN.index("perla"); f.smooth = False
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data); bm.free()
    origen_en(ob, (lado * BORDE, 0, CENTRO_Z))
    return ob

izq = tapa("TapaIzquierda", -1)
der = tapa("TapaDerecha", 1)
bpy.data.objects.remove(cuerpo)

# ---------------------------------------------------------------- 4. vidrio y pantalla nuevos
def caja_redondeada(nombre, x, y0, y1, z0, z1, r, mat):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for vv in bm.verts:
        vv.co = Vector((vv.co.x * 2 * x, y0 + (vv.co.y + 0.5) * (y1 - y0), z0 + (vv.co.z + 0.5) * (z1 - z0)))
    me_ = bpy.data.meshes.new(nombre); bm.to_mesh(me_); bm.free()
    ob = bpy.data.objects.new(nombre, me_); bpy.context.collection.objects.link(ob)
    me_.materials.append(mat)
    bv = ob.modifiers.new("b", 'BEVEL'); bv.width = r; bv.segments = 4
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier="b")
    for p in me_.polygons: p.use_smooth = True
    return ob

vidrio = caja_redondeada("Vidrio", VIDRIO["x"], VIDRIO["y0"], VIDRIO["y1"], VIDRIO["z0"], VIDRIO["z1"], VIDRIO["r"], M_VIDRIO)
origen_en(vidrio, (0, 0, CENTRO_Z))

bm = bmesh.new()
uvl = bm.loops.layers.uv.new("UVMap")
X, Z0, Z1, Y = PANTALLA["x"], PANTALLA["z0"], PANTALLA["z1"], PANTALLA["y"]
vs = [bm.verts.new((-X, Y, Z0)), bm.verts.new((X, Y, Z0)), bm.verts.new((X, Y, Z1)), bm.verts.new((-X, Y, Z1))]
f = bm.faces.new(vs)
for loop in f.loops:
    co = loop.vert.co
    loop[uvl].uv = ((co.x + X) / (2 * X), (co.z - Z0) / (Z1 - Z0))
f.normal_update()
if f.normal.y > 0:
    f.normal_flip()
me_p = bpy.data.meshes.new("Pantalla"); bm.to_mesh(me_p); bm.free()
pantalla = bpy.data.objects.new("Pantalla", me_p); bpy.context.collection.objects.link(pantalla)
me_p.materials.append(M_PANTALLA)
origen_en(pantalla, (0, 0, CENTRO_Z))

# ---------------------------------------------------------------- jerarquía y exportación
raiz_ob = bpy.data.objects.new("Aeropedia", None)
bpy.context.collection.objects.link(raiz_ob)
bpy.context.view_layer.update()      # sin esto matrix_world de las piezas nuevas sigue en el origen
for o in (izq, der, vidrio, pantalla):
    mw = o.matrix_world.copy(); o.parent = raiz_ob; o.matrix_world = mw
for img_ in list(bpy.data.images):
    if img_.users == 0 or "handheld" in img_.name:
        bpy.data.images.remove(img_)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(DIR_MOD, "Aeropedia.fbx"), use_selection=True,
                         object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                         use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(DIR_ART, "Aeropedia.blend"), compress=True)
print(f"[Aeropedia] aspecto de la pantalla = {ASPECTO_PANTALLA:.3f}")

# ---------------------------------------------------------------- vista previa (abierta y cerrada)
if preview:
    os.makedirs(preview, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 48
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = 1200, 760
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Punchy'
    w = bpy.data.worlds.new("cielo"); sc.world = w; w.use_nodes = True
    nt = w.node_tree; bg = nt.nodes["Background"]
    grad = nt.nodes.new("ShaderNodeTexGradient"); coord = nt.nodes.new("ShaderNodeTexCoord")
    mapa = nt.nodes.new("ShaderNodeMapping"); mapa.inputs["Rotation"].default_value = (0, math.radians(90), 0)
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.55, 0.80, 1.0, 1); ramp.color_ramp.elements[1].color = (0.97, 0.99, 1.0, 1)
    nt.links.new(coord.outputs["Generated"], mapa.inputs["Vector"]); nt.links.new(mapa.outputs["Vector"], grad.inputs["Vector"])
    nt.links.new(grad.outputs["Fac"], ramp.inputs["Fac"]); nt.links.new(ramp.outputs["Color"], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = 0.55
    for nombre, pos, energia, tam in (("Clave", (-1.2, -2.0, 1.6), 140, 1.2), ("Relleno", (1.6, -1.2, 0.6), 40, 1.5), ("Borde", (0.2, 1.8, 1.4), 120, 1.0)):
        l = bpy.data.objects.new(nombre, bpy.data.lights.new(nombre, 'AREA')); sc.collection.objects.link(l)
        l.data.energy = energia; l.data.size = tam; l.location = pos
        l.rotation_euler = (Vector((0, 0, CENTRO_Z)) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    suelo = bpy.data.objects.new("Suelo", bpy.data.meshes.new("Suelo")); sc.collection.objects.link(suelo)
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=4); bm.to_mesh(suelo.data); bm.free()
    suelo.is_shadow_catcher = True
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 70
    cam.location = (0.75, -2.15, 1.05)
    cam.rotation_euler = (Vector((0, 0, CENTRO_Z * 0.9)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    # cara de prueba en la pantalla (solo para la imagen): pantalla cian con ojos de pastilla blancos
    tex = bpy.data.images.new("CaraPrueba", 512, int(512 / ASPECTO_PANTALLA))
    Wc, Hc = tex.size
    yy, xx = np.mgrid[0:Hc, 0:Wc]
    u = (xx / Wc - 0.5) * ASPECTO_PANTALLA; vv = yy / Hc - 0.5
    cara = np.zeros((Hc, Wc, 4), dtype=np.float32); cara[..., :3] = (0.30, 0.86, 0.98); cara[..., 3] = 1
    for ox in (-0.22, 0.22):
        dentro = ((u - ox) / 0.07) ** 2 + (vv / 0.15) ** 2 < 1
        cara[dentro, :3] = 1.0
    tex.pixels.foreach_set(cara.ravel())
    ntp = M_PANTALLA.node_tree; tn = ntp.nodes.new("ShaderNodeTexImage"); tn.image = tex
    bp = ntp.nodes["Principled BSDF"]
    ntp.links.new(tn.outputs["Color"], bp.inputs["Base Color"]); ntp.links.new(tn.outputs["Color"], bp.inputs["Emission Color"])

    def poner(t):
        izq.location.x = -BORDE * t; der.location.x = BORDE * t
        s = max(t, 1e-4); vidrio.scale.x = s; pantalla.scale.x = s
        vidrio.hide_render = pantalla.hide_render = t < 0.01
    for nombre, t in (("abierta", 1.0), ("cerrada", 0.0)):
        poner(t)
        sc.render.filepath = os.path.join(preview, f"aeropedia_{nombre}.png")
        bpy.ops.render.render(write_still=True)
    poner(1.0)
print("[Aeropedia] listo")

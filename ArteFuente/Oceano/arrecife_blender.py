# Arrecife Frutiger Aero para el fondo del mar del Hub (Blender 4.5, sin addons): corales y flora de formas
# suaves y redondeadas (Unity les pone materiales brillantes por nombre). Un FBX por modelo en
# Assets/_Project/Shared/Models/Oceano/Arrecife. Origen = base del modelo (apoya en el fondo), arriba = +Z.
#   Coral_Rama      coral ramificado (cuerno de ciervo)         Coral_Rosa
#   Coral_Cerebro   coral cerebro (domo con surcos)             Coral_Lima
#   Coral_Abanico   gorgonia en abanico                         Coral_Violeta
#   Coral_Tubos     esponjas de tubo                            Coral_Naranja / Coral_Interior
#   Anemona         anémona con tentáculos                       Anemona_Base / Anemona_Tentaculo
#   Alga_Kelp       algas altas (Unity las mece)                 Alga_Verde
#   Pasto_Marino    mata de pasto marino                         Alga_Clara
#   Estrella_Mar    estrella de mar                              Estrella_Naranja
#   Roca_Mar        roca redondeada                              Roca_Mar
# Uso: blender -b --factory-startup --python ArteFuente/Oceano/arrecife_blender.py
import bpy, bmesh, os, math, random
from mathutils import Vector, Matrix, noise

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SALIDA = os.path.join(RAIZ, "Assets/_Project/Shared/Models/Oceano/Arrecife")
os.makedirs(SALIDA, exist_ok=True)
rnd = random.Random(5)


def mat(nombre):
    return bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)


def nueva(nombre):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return bmesh.new()


def exportar(nombre, bm, mats, suave=True):
    me = bpy.data.meshes.new(nombre)
    bm.normal_update(); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(mat(m))
    for p in me.polygons: p.use_smooth = suave
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, nombre + ".fbx"), use_selection=True, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
    print("exportado", nombre, len(me.polygons), "caras")


def marco(t):
    a = t.cross(Vector((0, 0, 1)))
    if a.length < 1e-3: a = t.cross(Vector((1, 0, 0)))
    a.normalize()
    return a, t.cross(a).normalized()


def tubo(bm, pts, radios, lados=8, mi=0, tapa_ini=True, tapa_fin=True, abierto=False):
    """Tubo por una lista de puntos con radio variable; tapas redondeadas (o abierto al final)."""
    anillos = []
    for k, p in enumerate(pts):
        t = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        a, b = marco(t)
        anillos.append([bm.verts.new(p + (a * math.cos(2 * math.pi * s / lados) + b * math.sin(2 * math.pi * s / lados)) * radios[k]) for s in range(lados)])
    for k in range(len(anillos) - 1):
        for s in range(lados):
            f = bm.faces.new((anillos[k][s], anillos[k][(s + 1) % lados], anillos[k + 1][(s + 1) % lados], anillos[k + 1][s]))
            f.material_index = mi
    if tapa_ini:
        c = bm.verts.new(pts[0] - (pts[1] - pts[0]).normalized() * radios[0] * 0.5)
        for s in range(lados):
            bm.faces.new((anillos[0][(s + 1) % lados], anillos[0][s], c)).material_index = mi
    if tapa_fin and not abierto:
        c = bm.verts.new(pts[-1] + (pts[-1] - pts[-2]).normalized() * radios[-1] * 0.8)
        for s in range(lados):
            bm.faces.new((anillos[-1][s], anillos[-1][(s + 1) % lados], c)).material_index = mi
    return anillos


def curva(p0, d, largo, n, doblar=Vector((0, 0, 0)), ruido=0.0, semilla=0):
    pts, p, d = [], p0.copy(), d.normalized()
    for k in range(n + 1):
        pts.append(p.copy())
        d = (d + doblar * (largo / n) + Vector((noise.noise(Vector((k * 0.7, semilla, 0))), noise.noise(Vector((semilla, k * 0.7, 1))), 0)) * ruido).normalized()
        p = p + d * (largo / n)
    return pts


# ---------------------------------------------------------------- coral ramificado
bm = nueva("Coral_Rama")


def rama(p, d, largo, r, nivel, semilla):
    n = 6
    pts = curva(p, d, largo, n, doblar=Vector((0, 0, 0.25)), ruido=0.25, semilla=semilla)
    tubo(bm, pts, [r * (1 - 0.45 * k / n) for k in range(n + 1)], lados=8, tapa_ini=nivel == 0)
    if nivel < 3:
        for h in range(2 if nivel < 2 else rnd.randint(1, 2)):
            k = rnd.randint(3, n - 1)
            nd = (d + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(0.2, 0.9)))).normalized()
            rama(pts[k], nd, largo * rnd.uniform(0.6, 0.8), r * (1 - 0.45 * k / n) * 0.9, nivel + 1, semilla * 7 + h + 1)


for i in range(5):
    ang = 2 * math.pi * i / 5 + rnd.uniform(-0.3, 0.3)
    rama(Vector((math.cos(ang) * 0.12, math.sin(ang) * 0.12, 0)), Vector((math.cos(ang) * 0.5, math.sin(ang) * 0.5, 1)), 0.55, 0.075, 0, i + 1)
exportar("Coral_Rama", bm, ["Coral_Rosa"])

# ---------------------------------------------------------------- coral cerebro
bm = nueva("Coral_Cerebro")
ret = bmesh.ops.create_uvsphere(bm, u_segments=96, v_segments=48, radius=0.6)
for v in ret['verts']:
    d = v.co.normalized()
    surco = abs(math.sin(noise.noise(d * 2.2) * 9 + d.x * 4))     # surcos serpenteantes
    v.co = d * 0.6 * (1 - 0.13 * (1 - surco) ** 4)
    v.co.z = v.co.z * 0.72
    if v.co.z < -0.05: v.co.z = -0.05 - (v.co.z + 0.05) * 0.05      # base plana
for f in bm.faces: f.material_index = 0
bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0, 0, 0.06)))
exportar("Coral_Cerebro", bm, ["Coral_Lima"])

# ---------------------------------------------------------------- abanico
bm = nueva("Coral_Abanico")


def rama_plana(p, ang, largo, r, nivel, semilla):
    n = 5
    d = Vector((math.sin(ang), 0, math.cos(ang)))
    pts = curva(p, d, largo, n, ruido=0.12, semilla=semilla)
    for q in pts: q.y = 0.02 * math.sin(q.z * 6 + semilla)
    tubo(bm, pts, [r * (1 - 0.4 * k / n) for k in range(n + 1)], lados=5, tapa_ini=nivel == 0)
    if nivel < 5:
        for h, da in enumerate((-0.3, 0.3)):
            rama_plana(pts[-1], ang + da + rnd.uniform(-0.1, 0.1), largo * 0.74, max(0.008, r * 0.72), nivel + 1, semilla * 3 + h)


for i, a0 in enumerate((-0.5, 0.0, 0.5)):
    rama_plana(Vector((0, 0, 0)), a0, 0.3, 0.04, 0, i + 1)
exportar("Coral_Abanico", bm, ["Coral_Violeta"])

# ---------------------------------------------------------------- esponjas de tubo
bm = nueva("Coral_Tubos")
for i in range(6):
    ang = rnd.uniform(0, 2 * math.pi); dist = 0 if i == 0 else rnd.uniform(0.15, 0.3)
    base = Vector((math.cos(ang) * dist, math.sin(ang) * dist, 0))
    alto = rnd.uniform(0.45, 1.1); r = rnd.uniform(0.08, 0.13)
    d = Vector((base.x * 0.6, base.y * 0.6, 1)).normalized()
    pts = curva(base, d, alto, 6, ruido=0.08, semilla=i + 3)
    rs = [r * (0.9 + 0.25 * (k / 6) ** 2) for k in range(7)]
    fuera = tubo(bm, pts, rs, lados=14, mi=0, abierto=True)
    dentro = tubo(bm, pts[2:], [x * 0.78 for x in rs[2:]], lados=14, mi=1, tapa_ini=True, abierto=True)
    for s in range(14):     # labio: une el borde de afuera con el de adentro
        f = bm.faces.new((fuera[-1][s], dentro[-1][s], dentro[-1][(s + 1) % 14], fuera[-1][(s + 1) % 14]))
        f.material_index = 0
bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.material_index == 0])
exportar("Coral_Tubos", bm, ["Coral_Naranja", "Coral_Interior"])

# ---------------------------------------------------------------- anémona
bm = nueva("Anemona")
tubo(bm, [Vector((0, 0, 0)), Vector((0, 0, 0.12)), Vector((0, 0, 0.22))], [0.2, 0.17, 0.22], lados=20, mi=0)
for i in range(46):
    ang = i * 2.39996; rr = 0.04 + 0.16 * math.sqrt((i + 0.5) / 46)
    p = Vector((math.cos(ang) * rr, math.sin(ang) * rr, 0.23))
    afuera = Vector((math.cos(ang), math.sin(ang), 0))
    pts = curva(p, afuera * (rr * 2.2) + Vector((0, 0, 1)), rnd.uniform(0.28, 0.42), 5, doblar=afuera * 0.9, ruido=0.1, semilla=i)
    tubo(bm, pts, [0.022 * (1 - 0.6 * k / 5) for k in range(6)], lados=6, mi=1, tapa_ini=False)
exportar("Anemona", bm, ["Anemona_Base", "Anemona_Tentaculo"])

# ---------------------------------------------------------------- kelp
bm = nueva("Alga_Kelp")
uv = bm.loops.layers.uv.new()
for i in range(4):
    ang = 2 * math.pi * i / 4 + rnd.uniform(-0.4, 0.4); base = Vector((math.cos(ang) * 0.15, math.sin(ang) * 0.15, 0))
    alto = rnd.uniform(2.6, 4.2); n = 18
    tallo = [base + Vector((0.12 * math.sin(k * 0.5 + i), 0.12 * math.cos(k * 0.4 + i), alto * k / n)) for k in range(n + 1)]
    tubo(bm, tallo, [0.025] * (n + 1), lados=5, mi=0)
    for k in range(2, n, 2):        # hojas: cintas onduladas a los lados del tallo
        lado = 1 if k % 4 == 0 else -1
        p = tallo[k]; dirh = Vector((math.cos(ang + lado * 1.3 + k), math.sin(ang + lado * 1.3 + k), 0.9)).normalized()
        largo = 0.55 * (1 - 0.4 * k / n) + 0.25
        filas = []
        for s in range(7):
            q = p + dirh * largo * s / 6 + Vector((0, 0, -0.08 * (s / 6) ** 2))
            ancho = 0.09 * math.sin(math.pi * min(1, (s + 0.4) / 6.4)) + 0.005
            perp = dirh.cross(Vector((0, 0, 1))).normalized()
            ond = 0.02 * math.sin(s * 2.1)
            filas.append((bm.verts.new(q + perp * ancho + Vector((0, 0, ond))), bm.verts.new(q - perp * ancho - Vector((0, 0, ond)))))
        for s in range(6):
            f = bm.faces.new((filas[s][0], filas[s][1], filas[s + 1][1], filas[s + 1][0])); f.material_index = 0
exportar("Alga_Kelp", bm, ["Alga_Verde"])

# ---------------------------------------------------------------- pasto marino
bm = nueva("Pasto_Marino")
for i in range(28):
    ang = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0, 0.25)
    base = Vector((math.cos(ang) * r, math.sin(ang) * r, 0))
    afuera = Vector((math.cos(ang), math.sin(ang), 0))
    alto = rnd.uniform(0.35, 0.75); giro = rnd.uniform(0, math.pi)
    perp = Vector((math.cos(giro), math.sin(giro), 0))
    filas = []
    for s in range(6):
        t = s / 5
        q = base + afuera * (0.18 * t * t) + Vector((0, 0, alto * t))
        w = 0.022 * (1 - t) + 0.003
        filas.append((bm.verts.new(q + perp * w), bm.verts.new(q - perp * w)))
    for s in range(5):
        bm.faces.new((filas[s][0], filas[s][1], filas[s + 1][1], filas[s + 1][0]))
exportar("Pasto_Marino", bm, ["Alga_Clara"])

# ---------------------------------------------------------------- estrella de mar
bm = nueva("Estrella_Mar")
N = 80
arriba = bm.verts.new(Vector((0, 0, 0.045))); abajo = bm.verts.new(Vector((0, 0, 0.0)))
borde = []
for k in range(N):
    a = 2 * math.pi * k / N
    r = 0.05 + 0.15 * (0.5 + 0.5 * math.cos(a * 5)) ** 2.2
    borde.append(bm.verts.new(Vector((math.cos(a) * r, math.sin(a) * r, 0.006))))
medio = []
for k in range(N):     # anillo intermedio: los brazos se abultan hacia el centro
    v = borde[k].co
    medio.append(bm.verts.new(Vector((v.x * 0.55, v.y * 0.55, 0.03))))
for k in range(N):
    k2 = (k + 1) % N
    bm.faces.new((borde[k], borde[k2], medio[k2], medio[k]))
    bm.faces.new((medio[k], medio[k2], arriba))
    bm.faces.new((borde[k2], borde[k], abajo))
exportar("Estrella_Mar", bm, ["Estrella_Naranja"])

# ---------------------------------------------------------------- roca
bm = nueva("Roca_Mar")
ret = bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.7)
for v in bm.verts:
    d = v.co.normalized()
    v.co = d * 0.7 * (1 + 0.18 * noise.noise(d * 1.6) + 0.06 * noise.noise(d * 4.5))
    v.co.z *= 0.6
    if v.co.z < -0.1: v.co.z = -0.1
bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0, 0, 0.1)))
exportar("Roca_Mar", bm, ["Roca_Mar"])

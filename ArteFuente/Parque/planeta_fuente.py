# Fuente-planeta del centro del parque (Blender 4.5, sin addons): un globo de vidrio azul con meridianos y
# paralelos blancos, roto arriba a la derecha (borde de cáscara irregular, con grosor), lleno de agua que se
# desborda por la abertura en un chorro que cae en arco hasta la pileta; gotas sobre el vidrio.
# Partes (Unity asigna materiales por nombre):
#   Globo (Planeta_Vidrio por fuera, Planeta_Interior por dentro y en el canto), Lineas (Planeta_Lineas),
#   Agua_Dentro (superficie del agua dentro del globo), Chorro (Planeta_Agua, UV v a lo largo: se desplaza),
#   Gotas (Planeta_Gota), Pileta (Fuente_Perla), Agua_Pileta (Planeta_Agua_Pileta), Pedestal (Fuente_Cromo).
# El frente es -Y de Blender; la abertura mira hacia +X (y un poco al frente). Unidades: metros.
# Uso: blender -b --factory-startup --python ArteFuente/Parque/planeta_fuente.py
import bpy, bmesh, math, os, random
from mathutils import Vector, noise

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DIR_MOD = os.path.join(RAIZ, "Assets/_Project/Shared/Models/Parque")

R = 2.0                                   # radio del globo
C = Vector((0, 0, 3.15))                  # centro del globo
CORTE = Vector((0.66, -0.2, 0.72)).normalized()   # hacia dónde mira la abertura
ANG_CORTE = math.radians(42)              # tamaño de la abertura
NIVEL = C.z + 0.75                        # nivel del agua dentro del globo
Y_PILETA = 0.62                           # superficie del agua de la pileta
R_PILETA = 4.6

bpy.ops.wm.read_factory_settings(use_empty=True)
os.makedirs(DIR_MOD, exist_ok=True)


def mat(nombre, color):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.diffuse_color = (*color, 1)
    return m


def objeto(nombre, bm, mats, suave=True):
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for p in me.polygons: p.use_smooth = suave
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def borde(d):
    """< 0 dentro de la abertura, > 0 en la cáscara. Borde irregular, como cáscara rota."""
    return d.angle(CORTE) - (ANG_CORTE + 0.13 * noise.noise(d * 2.6) + 0.05 * noise.noise(d * 7.5))


def cortado(d):
    return borde(d) < 0


def al_borde(d):
    """Mueve una dirección dentro de la abertura hasta el borde, por el círculo máximo que pasa por CORTE."""
    eje = CORTE.cross(d)
    if eje.length < 1e-6: return d
    eje.normalize()
    lo, hi = d.angle(CORTE), math.pi
    for _ in range(24):
        m = (lo + hi) * 0.5
        q = (CORTE * math.cos(m) + eje.cross(CORTE) * math.sin(m)).normalized()
        if borde(q) < 0: lo = m
        else: hi = m
    return (CORTE * math.cos(hi) + eje.cross(CORTE) * math.sin(hi)).normalized()


# ------------------------------------------------------------------ globo (cáscara con grosor)
M_VIDRIO = mat("Planeta_Vidrio", (0.1, 0.45, 0.95))
M_INTERIOR = mat("Planeta_Interior", (0.05, 0.3, 0.75))
bm = bmesh.new()
uv = bm.loops.layers.uv.new()
SEG, AN = 128, 64
GROSOR = 0.07

# direcciones de la malla: las que caen en la abertura pero tocan la cáscara se llevan al borde (borde suave)
dirs, estado = {}, {}
for i in range(AN + 1):
    th = math.pi * i / AN
    for j in range(SEG + 1):
        ph = 2 * math.pi * j / SEG
        dirs[(i, j)] = Vector((math.sin(th) * math.cos(ph), math.sin(th) * math.sin(ph), math.cos(th)))
        estado[(i, j)] = not cortado(dirs[(i, j)])
quedan = []
for i in range(AN):
    for j in range(SEG):
        q = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
        if any(estado[k] for k in q): quedan.append(q)
usados = {k for q in quedan for k in q}
for k in usados:
    if not estado[k]: dirs[k] = al_borde(dirs[k])


def capa(radio, adentro):
    vs = {}
    for k in usados:
        vs[k] = bm.verts.new(C + dirs[k] * radio)
    for q in quedan:
        orden = q[::-1] if adentro else q
        try:
            f = bm.faces.new([vs[k] for k in orden])
        except ValueError:
            continue
        f.material_index = 1 if adentro else 0
        for li, k in enumerate(orden): f.loops[li][uv].uv = (k[1] / SEG, 1 - k[0] / AN)
    return vs


fuera = capa(R, False)
dentro = capa(R - GROSOR, True)
bm.edges.ensure_lookup_table()
mapa = {v: k for k, v in fuera.items()}
for e in list(bm.edges):
    if len(e.link_faces) != 1: continue
    a, b = e.verts
    if a not in mapa or b not in mapa: continue
    ka, kb = mapa[a], mapa[b]
    f0 = e.link_faces[0]
    # orientar el canto hacia afuera de la abertura
    vs_ = [a, b]
    idx = [l.vert for l in f0.loops]
    ia = idx.index(a)
    if idx[(ia + 1) % len(idx)] != b: vs_ = [b, a]; ka, kb = kb, ka
    try:
        f = bm.faces.new((vs_[1], vs_[0], dentro[ka], dentro[kb])); f.material_index = 1
    except ValueError:
        pass
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
objeto("Globo", bm, [M_VIDRIO, M_INTERIOR])

# ------------------------------------------------------------------ meridianos y paralelos
M_LINEAS = mat("Planeta_Lineas", (0.85, 0.95, 1.0))
bm = bmesh.new()


def tubo(puntos, r=0.018, lados=6):
    prev = None
    for k, p in enumerate(puntos):
        t = (puntos[min(k + 1, len(puntos) - 1)] - puntos[max(k - 1, 0)]).normalized()
        a = t.cross(Vector((0, 0, 1)))
        if a.length < 1e-3: a = t.cross(Vector((1, 0, 0)))
        a.normalize(); b = t.cross(a)
        anillo = [bm.verts.new(p + (a * math.cos(2 * math.pi * s / lados) + b * math.sin(2 * math.pi * s / lados)) * r) for s in range(lados)]
        if prev:
            for s in range(lados):
                bm.faces.new((prev[s], prev[(s + 1) % lados], anillo[(s + 1) % lados], anillo[s]))
        prev = anillo


def trazar(dirs):
    tramo = []
    for d in dirs:
        if cortado(d) or d.angle(CORTE) < ANG_CORTE + 0.28:
            if len(tramo) > 1: tubo(tramo)
            tramo = []
        else:
            tramo.append(C + d * (R + 0.012))
    if len(tramo) > 1: tubo(tramo)


for k in range(12):                       # meridianos
    ph = math.pi * k / 6
    trazar([Vector((math.sin(math.pi * i / 80) * math.cos(ph), math.sin(math.pi * i / 80) * math.sin(ph), math.cos(math.pi * i / 80))) for i in range(1, 80)])
for lat in (-60, -30, 0, 30, 60):         # paralelos
    th = math.radians(90 - lat)
    trazar([Vector((math.sin(th) * math.cos(2 * math.pi * i / 120), math.sin(th) * math.sin(2 * math.pi * i / 120), math.cos(th))) for i in range(121)])
objeto("Lineas", bm, [M_LINEAS])

# ------------------------------------------------------------------ dónde se derrama: el punto más bajo del borde
borde_pts = []
for k in range(720):
    ang = 2 * math.pi * k / 720
    e1 = CORTE.cross(Vector((0, 0, 1))).normalized(); e2 = CORTE.cross(e1).normalized()
    d = (CORTE * math.cos(0.15) + (e1 * math.cos(ang) + e2 * math.sin(ang)) * math.sin(0.15)).normalized()
    borde_pts.append(al_borde(d))
LIP = min(borde_pts, key=lambda d: d.z)
NIVEL = C.z + LIP.z * R + 0.025                 # el agua llega justo al borde (y un poco más: rebosa)
print("borde mas bajo", tuple(round(x, 2) for x in LIP), "nivel", round(NIVEL, 2))

# ------------------------------------------------------------------ agua dentro (se ve por la abertura)
M_AGUA = mat("Planeta_Agua", (0.55, 0.85, 1.0))
bm = bmesh.new()
uv = bm.loops.layers.uv.new()
h = NIVEL - C.z
rr = math.sqrt((R - GROSOR) ** 2 - h * h) - 0.01
centro = bm.verts.new(Vector((C.x, C.y, NIVEL)))
anillo = []
for j in range(64):
    a = 2 * math.pi * j / 64
    anillo.append(bm.verts.new(Vector((C.x + math.cos(a) * rr, C.y + math.sin(a) * rr, NIVEL))))
for j in range(64):
    f = bm.faces.new((centro, anillo[j], anillo[(j + 1) % 64]))
    for li, v in enumerate(f.verts): f.loops[li][uv].uv = ((v.co.x - C.x) / 3, (v.co.y - C.y) / 3)
objeto("Agua_Dentro", bm, [M_AGUA])

# ------------------------------------------------------------------ chorro: se derrama por el borde y cae junto al globo
bm = bmesh.new()
uv = bm.loops.layers.uv.new()
horiz = Vector((LIP.x, LIP.y, 0)).normalized()      # hacia afuera, por donde se derrama
lado = horiz.cross(Vector((0, 0, 1))).normalized()
rim = C + LIP * R                                    # borde exterior de la cáscara, donde rebosa
labio = rim + horiz * 0.04 + Vector((0, 0, 0.02))
# trayecto: lengua sobre el agua de adentro -> por encima del borde -> cae en parábola suave (poca velocidad)
camino = []
for k in range(7):                                   # lengua: desde adentro hasta pasar el borde
    u = k / 6
    q = C + LIP * (R - 0.45 + 0.5 * u)
    q.z = NIVEL + 0.012 + 0.035 * math.sin(u * math.pi) - 0.02 * u
    camino.append(q)
v0, g = 0.85, 9.81
t_fin = math.sqrt(2 * (labio.z - Y_PILETA + 0.05) / g)
for k in range(1, 41):
    t = (k / 40) ** 1.15 * t_fin
    camino.append(labio + horiz * (v0 * t) + Vector((0, 0, -0.5 * g * t * t)))
N = len(camino)
largo = [0.0]
for k in range(1, N): largo.append(largo[-1] + (camino[k] - camino[k - 1]).length)
LADOS = 16
filas = []
for k, p in enumerate(camino):
    tg = (camino[min(k + 1, N - 1)] - camino[max(k - 1, 0)]).normalized()
    a2 = tg.cross(lado).normalized()                 # grosor (vertical en la lengua)
    a1 = a2.cross(tg).normalized()                   # ancho (de lado)
    if k < 7:
        ancho, grueso = 0.4, 0.035                   # lámina delgada sobre el borde
    else:
        u = (k - 6) / (N - 7)
        ancho = 0.4 * (1 - u) ** 2.2 + 0.15 + 0.08 * u ** 2     # se cierra en un chorro redondo y se abre al final
        grueso = 0.035 + 0.11 * min(1, u * 3) + 0.05 * u ** 2
    fila = []
    for sidx in range(LADOS + 1):
        ang = 2 * math.pi * sidx / LADOS
        ond = 1 + 0.07 * noise.noise(Vector((largo[k] * 2.5, sidx * 0.6, 0)))
        fila.append(bm.verts.new(p + (a1 * math.cos(ang) * ancho + a2 * math.sin(ang) * grueso) * ond))
    filas.append(fila)
for k in range(N - 1):
    for sidx in range(LADOS):
        f = bm.faces.new((filas[k][sidx], filas[k + 1][sidx], filas[k + 1][sidx + 1], filas[k][sidx + 1]))
        for li, (ds, dk) in enumerate(((0, 0), (0, 1), (1, 1), (1, 0))):
            f.loops[li][uv].uv = ((sidx + ds) / LADOS, largo[k + dk] / 1.2)
caida = sum((v.co for v in filas[-1][:-1]), Vector()) / LADOS
objeto("Chorro", bm, [M_AGUA])

# ------------------------------------------------------------------ gotas sobre el vidrio
M_GOTA = mat("Planeta_Gota", (0.8, 0.95, 1.0))
bm = bmesh.new()
for d, s in ((Vector((-0.25, -0.9, 0.35)), 0.11), (Vector((-0.05, -0.95, 0.12)), 0.08), (Vector((0.35, -0.85, -0.25)), 0.06), (Vector((-0.6, -0.7, -0.1)), 0.05)):
    d.normalize()
    ret = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=s)
    base = C + d * (R + s * 0.3)
    for v in ret['verts']:
        rel = Vector(v.co)
        v.co = base + rel - d * rel.dot(d) * 0.6 + Vector((0, 0, -abs(rel.z) * 0.15))   # aplastada contra el vidrio, un poco caída
objeto("Gotas", bm, [M_GOTA])

# ------------------------------------------------------------------ pedestal y pileta
M_PERLA = mat("Fuente_Perla", (0.97, 0.98, 1.0))
M_CROMO = mat("Fuente_Cromo", (0.8, 0.85, 0.9))
M_AGUA_P = mat("Planeta_Agua_Pileta", (0.3, 0.8, 1.0))
bm = bmesh.new()
# pedestal: copa cromada que sostiene el globo
perfil = [(0.0, 0.0), (0.75, 0.0), (0.75, 0.15), (0.45, 0.3), (0.32, 0.8), (0.5, 1.05), (0.95, 1.22), (0.0, 1.22)]
anterior = None
for j in range(49):
    a = 2 * math.pi * j / 48
    fila = [bm.verts.new(Vector((math.cos(a) * r, math.sin(a) * r, z))) for r, z in perfil]
    if anterior:
        for k in range(len(perfil) - 1):
            bm.faces.new((anterior[k], fila[k], fila[k + 1], anterior[k + 1]))
    anterior = fila
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
objeto("Pedestal", bm, [M_CROMO])

bm = bmesh.new()
# pileta: borde redondeado de perla, por dentro baja hasta el fondo
perfil = [(R_PILETA - 0.2, 0.05), (R_PILETA - 0.2, 0.75), (R_PILETA + 0.05, 0.92), (R_PILETA + 0.35, 0.85), (R_PILETA + 0.5, 0.55), (R_PILETA + 0.5, 0.0)]
anterior = None
for j in range(97):
    a = 2 * math.pi * j / 96
    fila = [bm.verts.new(Vector((math.cos(a) * r, math.sin(a) * r, z))) for r, z in perfil]
    if anterior:
        for k in range(len(perfil) - 1):
            bm.faces.new((anterior[k + 1], fila[k + 1], fila[k], anterior[k]))
    anterior = fila
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
ret = bmesh.ops.create_circle(bm, cap_ends=True, segments=96, radius=R_PILETA - 0.2)
for v in ret['verts']: v.co.z = 0.05
objeto("Pileta", bm, [M_PERLA])

bm = bmesh.new()
uv = bm.loops.layers.uv.new()
centro = bm.verts.new(Vector((0, 0, Y_PILETA)))
anillo = [bm.verts.new(Vector((math.cos(2 * math.pi * j / 96) * (R_PILETA - 0.19), math.sin(2 * math.pi * j / 96) * (R_PILETA - 0.19), Y_PILETA))) for j in range(96)]
for j in range(96):
    f = bm.faces.new((centro, anillo[j], anillo[(j + 1) % 96]))
    for li, v in enumerate(f.verts): f.loops[li][uv].uv = (v.co.x / 3, v.co.y / 3)
objeto("Agua_Pileta", bm, [M_AGUA_P])

# marcador donde cae el chorro (Unity pone ahí la salpicadura)
e = bpy.data.objects.new("Caida", None); e.location = (caida.x, caida.y, Y_PILETA)
bpy.context.scene.collection.objects.link(e)
e2 = bpy.data.objects.new("Labio", None); e2.location = labio
bpy.context.scene.collection.objects.link(e2)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(DIR_MOD, "Fuente_Planeta.fbx"), use_selection=True,
                         object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                         add_leaf_bones=False, use_mesh_modifiers=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__), "Fuente_Planeta.blend"))
print("exportado Fuente_Planeta", "caida", tuple(round(x, 2) for x in caida))

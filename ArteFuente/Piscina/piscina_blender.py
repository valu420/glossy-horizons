# Modelos de la piscina del Hub (Blender 4.5, sin addons):
#   Palmera_Coco_1/2: palmera de coco realista: tronco curvo con anillos, 12-14 pencas arqueadas con foliolos, cocos.
#   Pato_Goma:        pato de hule inflable gigante (cuerpo con cola levantada, cabeza, pico, alas, ojos brillantes).
#   Pelota_Playa:     pelota de playa de 6 gajos de colores con tapas blancas.
#   Flotador_Aro:     aro inflable a rayas rosa / blanco.
# Uso: blender -b --factory-startup --python ArteFuente/Piscina/piscina_blender.py
# Exporta FBX a Assets/_Project/Shared/Models/Piscina (Unity asigna los materiales por nombre).
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DIR_MOD = os.path.join(RAIZ, "Assets/_Project/Shared/Models/Piscina")


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nombre, color):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.diffuse_color = (*color, 1.0)
    return m


def objeto(nombre, bm, mats, suave=True):
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for p in me.polygons: p.use_smooth = suave
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def exportar(nombre):
    os.makedirs(DIR_MOD, exist_ok=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(DIR_MOD, nombre + ".fbx"), use_selection=True,
                             object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, use_mesh_modifiers=True)
    print("exportado", nombre)


def esfera(bm, centro, radios, seg=24, anillos=14, mat=0, deformar=None):
    """Esfera UV (radios x,y,z) añadida al bmesh; 'deformar' recibe y devuelve cada vértice."""
    verts = []
    top = bm.verts.new(centro + Vector((0, 0, radios[2])))
    for i in range(1, anillos):
        th = math.pi * i / anillos
        fila = []
        for j in range(seg):
            ph = 2 * math.pi * j / seg
            v = Vector((math.sin(th) * math.cos(ph) * radios[0], math.sin(th) * math.sin(ph) * radios[1], math.cos(th) * radios[2]))
            if deformar: v = deformar(v)
            fila.append(bm.verts.new(centro + v))
        verts.append(fila)
    bot = bm.verts.new(centro + (deformar(Vector((0, 0, -radios[2]))) if deformar else Vector((0, 0, -radios[2]))))
    caras = []
    for j in range(seg):
        caras.append(bm.faces.new((top, verts[0][j], verts[0][(j + 1) % seg])))
    for i in range(anillos - 2):
        for j in range(seg):
            a, b = verts[i][j], verts[i][(j + 1) % seg]
            c, d = verts[i + 1][(j + 1) % seg], verts[i + 1][j]
            caras.append(bm.faces.new((a, d, c, b)))
    for j in range(seg):
        caras.append(bm.faces.new((bot, verts[-1][(j + 1) % seg], verts[-1][j])))
    for f in caras: f.material_index = mat
    return caras, verts


# ------------------------------------------------------------------ palmera
def palmera(nombre, semilla, alto, inclinacion, pencas):
    limpiar()
    rnd = random.Random(semilla)
    tronco_m = material("Palmera_Tronco", (0.55, 0.42, 0.3))
    hoja_m = material("Palmera_Hoja", (0.2, 0.6, 0.15))
    coco_m = material("Palmera_Coco", (0.42, 0.3, 0.12))

    # tronco: curva suave que se inclina más arriba, anillos marcados, base ensanchada
    def eje(t):
        return Vector((inclinacion * t ** 1.7, 0.15 * inclinacion * math.sin(t * 2.2), alto * t))

    bm = bmesh.new()
    uv = bm.loops.layers.uv.new()
    seg, filas = 14, 56
    anillos = []
    for k in range(filas + 1):
        t = k / filas
        c = eje(t)
        tg = (eje(min(1, t + 0.01)) - eje(max(0, t - 0.01))).normalized()
        lado = tg.cross(Vector((0, 1, 0))).normalized()
        arriba = lado.cross(tg).normalized()
        r = 0.2 * (1 - 0.3 * t) + 0.16 * (1 - t) ** 6 + 0.012 * (0.5 + 0.5 * math.cos(t * filas * math.pi))
        fila = []
        for j in range(seg):
            a = 2 * math.pi * j / seg
            fila.append(bm.verts.new(c + (lado * math.cos(a) + arriba * math.sin(a)) * r))
        anillos.append(fila)
    for k in range(filas):
        for j in range(seg):
            f = bm.faces.new((anillos[k][j], anillos[k][(j + 1) % seg], anillos[k + 1][(j + 1) % seg], anillos[k + 1][j]))
            for li, (dj, dk) in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))):
                f.loops[li][uv].uv = ((j + dj) / seg, (k + dk) / filas * alto / 0.9)
    copa = eje(1.0)
    tronco = objeto("Tronco", bm, [tronco_m])

    # pencas: raquis arqueado con foliolos a los dos lados que cuelgan
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new()

    def tira(puntos, anchos, normal_lado, v0=0.0):
        """Cinta (lista de puntos centrales y anchos) orientada con 'normal_lado'."""
        prev = None
        n = len(puntos)
        for i, (p, w) in enumerate(zip(puntos, anchos)):
            a = bm.verts.new(p - normal_lado * w * 0.5)
            b = bm.verts.new(p + normal_lado * w * 0.5)
            if prev:
                f = bm.faces.new((prev[0], a, b, prev[1]))
                for li, (u_, v_) in enumerate(((0, (i - 1) / (n - 1)), (0, i / (n - 1)), (1, i / (n - 1)), (1, (i - 1) / (n - 1)))):
                    f.loops[li][uv].uv = (u_, v0 + v_ * (1 - v0))
            prev = (a, b)

    for i in range(pencas):
        yaw = 2 * math.pi * i / pencas + rnd.uniform(-0.15, 0.15)
        capa = i % 3
        pitch = math.radians([38, 18, -2][capa] + rnd.uniform(-6, 6))
        largo = rnd.uniform(3.4, 4.3) * (0.85 if capa == 0 else 1.0)
        horiz = Vector((math.cos(yaw), math.sin(yaw), 0))
        lado = Vector((-math.sin(yaw), math.cos(yaw), 0))
        pts = []
        p = copa.copy()
        d = (horiz * math.cos(pitch) + Vector((0, 0, math.sin(pitch)))).normalized()
        pasos = 18
        for s in range(pasos + 1):
            pts.append(p.copy())
            p += d * (largo / pasos)
            d = (d + Vector((0, 0, -0.09 - 0.01 * capa))).normalized()        # se arquea hacia abajo
        tira(pts, [0.07 * (1 - s / pasos) + 0.015 for s in range(pasos + 1)], lado)
        # foliolos
        for s in range(3, pasos):
            base = pts[s]
            sig = (pts[s + 1] - pts[s]).normalized()
            u = s / pasos
            lf = 0.95 * math.sin(math.pi * min(1, u * 1.05)) ** 0.7 + 0.12
            for lad in (-1, 1):
                sl = (lado * lad)
                dirf = (sl * 0.82 + sig * 0.45 + Vector((0, 0, -0.55 - 0.3 * u))).normalized()
                fp = [base + dirf * lf * (k / 3) + Vector((0, 0, -0.12 * lf * (k / 3) ** 2)) for k in range(4)]
                nl = dirf.cross(Vector((0, 0, 1))).normalized()
                if nl.length < 0.1: nl = sig
                tira(fp, [0.11, 0.1, 0.07, 0.01], nl, v0=0.1)
    hojas = objeto("Hojas", bm, [hoja_m], suave=False)

    # cocos y base de la copa
    bm = bmesh.new()
    for c in range(rnd.randint(3, 5)):
        a = c * 2.2 + rnd.uniform(-0.3, 0.3)
        esfera(bm, copa + Vector((math.cos(a) * 0.24, math.sin(a) * 0.24, -0.32 - rnd.uniform(0, 0.15))), (0.16, 0.16, 0.18), 12, 8)
    esfera(bm, copa + Vector((0, 0, -0.05)), (0.26, 0.26, 0.3), 14, 8)
    objeto("Cocos", bm, [coco_m])
    exportar(nombre)


# ------------------------------------------------------------------ pato de hule
def pato():
    limpiar()
    amarillo = material("Pato_Amarillo", (1.0, 0.82, 0.1))
    naranja = material("Pato_Naranja", (1.0, 0.45, 0.05))
    ojo = material("Pato_Ojo", (0.02, 0.02, 0.03))
    blanco = material("Pato_Brillo", (1, 1, 1))
    bm = bmesh.new()

    def cuerpo(v):
        # mira hacia -Y; la cola (+Y) se levanta en punta, la panza se aplana
        if v.y > 0.25: v.z += (v.y - 0.25) ** 1.6 * 0.9
        if v.z < -0.15: v.z = -0.15 + (v.z + 0.15) * 0.55
        return v
    esfera(bm, Vector((0, 0, 0.32)), (0.42, 0.55, 0.36), 32, 18, 0, cuerpo)
    esfera(bm, Vector((0, -0.36, 0.86)), (0.27, 0.27, 0.27), 28, 16, 0)                    # cabeza
    for lad in (-1, 1):                                                                     # alas
        esfera(bm, Vector((lad * 0.36, 0.1, 0.3)), (0.08, 0.3, 0.14), 16, 10, 0, lambda v: Vector((v.x, v.y, v.z + 0.22 * max(0, v.y))))
    esfera(bm, Vector((0, -0.62, 0.8)), (0.15, 0.13, 0.05), 20, 10, 1)                       # pico
    esfera(bm, Vector((0, -0.6, 0.75)), (0.12, 0.1, 0.035), 16, 8, 1)
    for lad in (-1, 1):
        esfera(bm, Vector((lad * 0.13, -0.56, 0.95)), (0.055, 0.04, 0.065), 14, 8, 2)         # ojos
        esfera(bm, Vector((lad * 0.14, -0.6, 0.975)), (0.018, 0.012, 0.018), 8, 6, 3)         # brillito
    objeto("Pato", bm, [amarillo, naranja, ojo, blanco])
    exportar("Pato_Goma")


# ------------------------------------------------------------------ pelota de playa
def pelota():
    limpiar()
    colores = [("Pelota_Rojo", (0.95, 0.12, 0.15)), ("Pelota_Blanco", (1, 1, 1)), ("Pelota_Azul", (0.1, 0.4, 0.95)),
               ("Pelota_Amarillo", (1.0, 0.85, 0.1))]
    mats = [material(n, c) for n, c in colores]
    bm = bmesh.new()
    seg, anillos = 48, 24
    caras, _ = esfera(bm, Vector((0, 0, 0)), (0.45, 0.45, 0.45), seg, anillos, 0)
    for f in caras:
        c = f.calc_center_median()
        if abs(c.z) > 0.41: f.material_index = 1              # tapas blancas
        else:
            a = (math.atan2(c.y, c.x) + math.pi) / (2 * math.pi)
            f.material_index = [0, 1, 2, 1, 3, 1][int(a * 6) % 6]     # rojo, blanco, azul, blanco, amarillo, blanco
    objeto("Pelota", bm, mats)
    exportar("Pelota_Playa")


# ------------------------------------------------------------------ aro inflable
def aro():
    limpiar()
    rosa = material("Flotador_Rosa", (1.0, 0.35, 0.6))
    blanco = material("Flotador_Blanco", (1, 1, 1))
    bm = bmesh.new()
    R, r, n, m = 0.62, 0.21, 48, 18
    filas = []
    for i in range(n):
        a = 2 * math.pi * i / n
        fila = []
        for j in range(m):
            b = 2 * math.pi * j / m
            fila.append(bm.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b) * 0.92)))
        filas.append(fila)
    for i in range(n):
        for j in range(m):
            f = bm.faces.new((filas[i][j], filas[(i + 1) % n][j], filas[(i + 1) % n][(j + 1) % m], filas[i][(j + 1) % m]))
            f.material_index = (i * 8 // n) % 2
    objeto("Aro", bm, [rosa, blanco])
    exportar("Flotador_Aro")


palmera("Palmera_Coco_1", 7, 7.2, 1.6, 13)
palmera("Palmera_Coco_2", 21, 6.0, 2.4, 12)
pato()
pelota()
aro()

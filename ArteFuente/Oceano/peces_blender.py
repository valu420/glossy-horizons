# Orca y peces del océano del Hub (Blender 4.5): convierte los .glb de ArteFuente/Oceano/Modelos_glb a FBX
# para Unity en Assets/_Project/Shared/Models/Oceano, con texturas en Texturas/ y un manifiesto JSON de
# materiales (Unity arma los materiales URP con él).
#   - Modelos "por piezas" (orca, payaso, loro, cirujano amarillo): cuerpo + Tail_1/Tail_2 + aletas como
#     objetos separados; Unity mueve la cola y las aletas por código (no usamos sus animaciones).
#   - Modelos de una sola malla (los demás): se aligeran (~3500 caras) y se les agregan 4 formas
#     (blend shapes) de onda: OndaS+, OndaS-, OndaC+, OndaC-. Unity las combina con seno/coseno del tiempo
#     y el cuerpo ondula como un pez de verdad (la cabeza casi quieta, la cola se mueve mucho).
# Todos quedan normalizados: largo 1 m, centrados, la cabeza hacia -Y de Blender, y un vacío "Cabeza" en la
# punta de la cabeza (Unity lo usa para saber hacia dónde mira).
# Uso: blender -b --factory-startup --python ArteFuente/Oceano/peces_blender.py
import bpy, bmesh, os, json, math
from mathutils import Vector

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(AQUI, "..", ".."))
FUENTES = os.path.join(AQUI, "Modelos_glb")
SALIDA = os.path.join(RAIZ, "Assets/_Project/Shared/Models/Oceano")
TEX = os.path.join(SALIDA, "Texturas")
os.makedirs(TEX, exist_ok=True)

ESPECIES = [
    ("orca", "Orca", "piezas"),
    ("clownfish", "Pez_Payaso", "piezas"),
    ("parrotfish", "Pez_Loro", "piezas"),
    ("yellow-tang", "Pez_Cirujano_Amarillo", "piezas"),
    ("blue-tang-fish", "Pez_Cirujano_Azul", "onda"),
    ("cartoon-angelfish", "Pez_Angel", "onda"),
    ("lionfish", "Pez_Leon", "onda"),
    ("longnose-butterflyfish", "Pez_Mariposa", "onda"),
    ("moorish-idol", "Pez_Idolo", "onda"),
    ("neon-tetra-fish", "Pez_Neon", "onda"),
]
CARAS = 3500
manifiesto = {}


def limites(obs):
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def guardar_imagen(img, nombre, tam=1024):
    if img is None: return None
    if max(img.size) > tam:
        img.scale(tam, tam * img.size[1] // max(1, img.size[0]))
    ruta = os.path.join(TEX, nombre + ".png")
    img.filepath_raw = ruta
    img.file_format = 'PNG'
    img.save()
    return nombre + ".png"


def imagen_de(nodo_entrada):
    """Imagen conectada (directa o vía un nodo de normal map) a una entrada del Principled."""
    if not nodo_entrada.is_linked: return None
    n = nodo_entrada.links[0].from_node
    if n.type == 'NORMAL_MAP' and n.inputs['Color'].is_linked: n = n.inputs['Color'].links[0].from_node
    if n.type == 'SEPARATE_COLOR' and n.inputs[0].is_linked: n = n.inputs[0].links[0].from_node
    return n.image if n.type == 'TEX_IMAGE' else None


def materiales(nombre, obs):
    datos, hechas = {}, {}
    for o in obs:
        for slot in o.material_slots:
            m = slot.material
            if m is None or m.name in datos: continue
            nuevo = f"{nombre}_{m.name}".replace(".", "_").replace(" ", "_")
            info = {"color": [1, 1, 1, 1], "tex": None, "normal": None, "suave": 0.6, "metal": 0.0}
            b = m.node_tree.nodes.get("Principled BSDF") if m.use_nodes else None
            if b:
                info["color"] = list(b.inputs["Base Color"].default_value)
                info["suave"] = 1.0 - float(b.inputs["Roughness"].default_value)
                info["metal"] = float(b.inputs["Metallic"].default_value)
                for clave, entrada, sufijo in (("tex", "Base Color", "Color"), ("normal", "Normal", "Normal")):
                    img = imagen_de(b.inputs[entrada])
                    if img is None: continue
                    if img.name not in hechas: hechas[img.name] = guardar_imagen(img, f"{nombre}_{sufijo}_{len(hechas)}")
                    info[clave] = hechas[img.name]
            m.name = nuevo
            datos[nuevo] = info
    return datos


def onda(o):
    """4 formas de onda lateral (X de Blender) sobre la malla ya normalizada (largo 1 en Y, cabeza en -Y)."""
    me = o.data
    o.shape_key_add(name="Base", from_mix=False)
    ys = [v.co.y for v in me.vertices]
    y0, y1 = min(ys), max(ys)
    k = 2 * math.pi * 0.75                    # 3/4 de onda a lo largo del cuerpo
    for nombre, f, signo in (("OndaS+", math.sin, 1), ("OndaS-", math.sin, -1), ("OndaC+", math.cos, 1), ("OndaC-", math.cos, -1)):
        sk = o.shape_key_add(name=nombre, from_mix=False)
        for i, v in enumerate(me.vertices):
            s = (v.co.y - y0) / (y1 - y0)     # 0 cabeza .. 1 cola
            a = 0.012 + 0.11 * s * s
            sk.data[i].co.x = v.co.x + signo * a * f(k * s)


for archivo, nombre, tipo in ESPECIES:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(FUENTES, archivo + ".glb"))
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for o in bpy.data.objects:
        o.animation_data_clear()
    mallas = [o for o in bpy.data.objects if o.type == 'MESH']
    raices = [o for o in bpy.data.objects if o.parent is None]
    mn, mx = limites(mallas)
    escala = 1.0 / (mx.y - mn.y)
    centro = (mn + mx) * 0.5
    # punta de la cabeza: el vértice con menor Y (promedio de los más adelantados)
    adelante = []
    for o in mallas:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            if w.y < mn.y + (mx.y - mn.y) * 0.03: adelante.append(w)
    cabeza = sum(adelante, Vector()) / max(1, len(adelante)) if adelante else Vector((centro.x, mn.y, centro.z))
    for o in raices:
        o.location = (o.location - centro) * escala
        o.scale = o.scale * escala
    bpy.context.view_layer.update()
    if tipo == "onda":
        o = mallas[0]
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        caras = len(o.data.polygons)
        if caras > CARAS:
            mod = o.modifiers.new("Aligerar", 'DECIMATE'); mod.ratio = CARAS / caras
            bpy.ops.object.modifier_apply(modifier=mod.name)
        for p in o.data.polygons: p.use_smooth = True
        onda(o)
        o.name = nombre
    else:
        for o in raices:
            if o.type == 'MESH' and not o.name.startswith(("Tail", "Fin", "Flipper")): o.name = "Cuerpo"
        # peces pequeños por piezas: aligerar cada pieza (habrá muchos nadando a la vez); la orca queda igual
        total = sum(len(o.data.polygons) for o in mallas)
        if nombre != "Orca" and total > 4500:
            for o in mallas:
                bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
                mod = o.modifiers.new("Aligerar", 'DECIMATE'); mod.ratio = 4500 / total
                bpy.ops.object.modifier_apply(modifier=mod.name)
        # piezas sin giro ni escala propios, cada una con el origen en su articulación y sin anidar: el FBX con
        # "bake space transform" acomoda mal a los hijos (la cola quedaba separada del cuerpo)
        juntas = {o.name: o.matrix_world.translation.copy() for o in mallas}
        for o in mallas:
            mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
            if o.data.users > 1: o.data = o.data.copy()
        for o in mallas:
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        # todas las piezas al mismo nivel (sin anidar): Unity (PezNado) encadena Tail_2 detrás de Tail_1
        for o in mallas:
            o.location = juntas[o.name]
        bpy.context.view_layer.update()
        if nombre == "Orca":
            # la aleta caudal del modelo se ve muy chica en el agua: más grande, desde su articulación
            for o in mallas:
                if o.name.startswith("Tail_2"):
                    for v in o.data.vertices: v.co *= 1.5
    e = bpy.data.objects.new("Cabeza", None)
    e.location = (cabeza - centro) * escala
    bpy.context.scene.collection.objects.link(e)
    mallas = [o for o in bpy.data.objects if o.type == 'MESH']
    manifiesto[nombre] = {"tipo": tipo, "materiales": materiales(nombre, mallas),
                          "piezas": sorted(o.name for o in mallas),
                          "caras": sum(len(o.data.polygons) for o in mallas)}
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, nombre + ".fbx"), use_selection=True,
                             object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=True, path_mode='STRIP')
    print("exportado", nombre, manifiesto[nombre]["caras"], "caras", manifiesto[nombre]["piezas"])

with open(os.path.join(SALIDA, "Peces_Materiales.json"), "w", encoding="utf-8") as f:
    json.dump({"especies": [{"nombre": k, **v, "materiales": [{"nombre": mk, **mv} for mk, mv in v["materiales"].items()]}
                            for k, v in manifiesto.items()]}, f, indent=1)
print("manifiesto listo")

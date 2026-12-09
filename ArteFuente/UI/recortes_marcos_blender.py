# Recortes 3D para los collages de los marcos del modo cámara (HU-48, épica E11 · Cámara fotográfica).
# Cada recorte es un PNG con fondo transparente: modelos del propio juego (mariposas, CamaraBot,
# dirigible, globos, flores) y objetos "Aero" hechos aquí (orbes, burbujas, gotas, cubos de laca,
# estrellas, dianas, murciélagos, humo...). Luego `collage_marcos.py` los amontona en los bordes.
#   blender -b --python ArteFuente/UI/recortes_marcos_blender.py -- <carpeta del proyecto> [--muestras N] [--solo a,b,c]
#   --cpu renderiza sin GPU (cuando Unity en Play ocupa la memoria de video).
# Salida: ArteFuente/UI/Recortes/<nombre>.png (800x800, recortado luego por el collage).
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
RAIZ = argv[0] if argv and not argv[0].startswith("--") else os.getcwd()
MUESTRAS = int(argv[argv.index("--muestras") + 1]) if "--muestras" in argv else 96
SOLO = set(argv[argv.index("--solo") + 1].split(",")) if "--solo" in argv else None
RES = int(argv[argv.index("--res") + 1]) if "--res" in argv else 800
ASSETS = os.path.join(RAIZ, "Assets/_Project/")
SALIDA = os.path.join(RAIZ, "ArteFuente/UI/Recortes")
os.makedirs(SALIDA, exist_ok=True)


# ================================================================ escena y render
def escena_nueva(mundo="estudio"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    e = bpy.context.scene
    e.render.engine = "CYCLES"
    e.cycles.samples = MUESTRAS
    e.cycles.use_denoising = True
    e.cycles.film_transparent_glass = True
    e.render.film_transparent = True
    e.render.resolution_x = e.render.resolution_y = RES
    e.render.image_settings.file_format = "PNG"
    e.render.image_settings.color_mode = "RGBA"
    e.render.image_settings.color_depth = "8"
    e.view_settings.view_transform = "Standard"
    e.view_settings.look = "None"
    e.cycles.max_bounces = 12
    e.cycles.transmission_bounces = 12
    e.cycles.transparent_max_bounces = 16
    try:
        if "--cpu" in argv:  # p. ej. si Unity está en Play y ocupa la memoria de la GPU
            raise RuntimeError("cpu")
        prefs = bpy.context.preferences.addons["cycles"].preferences
        for tipo in ("OPTIX", "CUDA"):
            try:
                prefs.compute_device_type = tipo
                prefs.get_devices()
                if any(d.type == tipo for d in prefs.devices):
                    for d in prefs.devices:
                        d.use = d.type == tipo
                    e.cycles.device = "GPU"
                    break
            except TypeError:
                pass
    except Exception:
        pass
    mundo_cielo(mundo)
    return e


def mundo_cielo(tipo):
    """Entorno de estudio: degradado cielo/blanco para reflejos glossy (no se ve: film transparente)."""
    w = bpy.data.worlds.new("Mundo")
    bpy.context.scene.world = w
    w.use_nodes = True
    nt = w.node_tree
    n = nt.nodes
    fondo = n["Background"]
    coord = n.new("ShaderNodeTexCoord")
    sep = n.new("ShaderNodeSeparateXYZ")
    ramp = n.new("ShaderNodeValToRGB")
    nt.links.new(coord.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], fondo.inputs["Color"])
    cr = ramp.color_ramp
    if tipo == "oscuro":
        cols = [(0.0, (0.01, 0.01, 0.015)), (0.48, (0.05, 0.05, 0.06)), (0.53, (0.9, 0.9, 0.95)), (0.6, (0.02, 0.02, 0.03)), (1.0, (0.25, 0.25, 0.3))]
    elif tipo == "evil":
        cols = [(0.0, (0.02, 0.0, 0.01)), (0.48, (0.25, 0.02, 0.04)), (0.53, (1.0, 0.6, 0.5)), (0.6, (0.05, 0.0, 0.05)), (1.0, (0.3, 0.1, 0.3))]
    else:
        cols = [(0.0, (0.35, 0.5, 0.3)), (0.47, (0.85, 0.95, 0.9)), (0.52, (1.0, 1.0, 1.0)), (0.62, (0.55, 0.8, 1.0)), (1.0, (0.15, 0.45, 0.95))]
    cr.elements[0].position, cr.elements[0].color = cols[0][0], (*cols[0][1], 1)
    cr.elements[1].position, cr.elements[1].color = cols[-1][0], (*cols[-1][1], 1)
    for pos, c in cols[1:-1]:
        el = cr.elements.new(pos)
        el.color = (*c, 1)
    fondo.inputs["Strength"].default_value = 1.0


def luces(fuerza=1.0, tinte=(1, 1, 1), rim=(0.7, 0.9, 1.0), tam_clave=5):
    def area(nombre, pos, tam, energia, color):
        d = bpy.data.lights.new(nombre, "AREA")
        d.size = tam
        d.energy = energia * fuerza
        d.color = color
        o = bpy.data.objects.new(nombre, d)
        bpy.context.scene.collection.objects.link(o)
        o.location = pos
        dir_ = -Vector(pos)
        o.rotation_euler = dir_.to_track_quat("-Z", "Y").to_euler()
        return o
    area("Clave", (-4, -5, 7), tam_clave, 900 * (5 / tam_clave) ** 0.5 if tam_clave < 5 else 900, tinte)
    area("Relleno", (6, -4, 2), 6, 300, (1, 1, 1))
    area("Contra", (2, 6, 5), 3, 700, rim)


def camara_encuadre(az=20, el=25, lente=60, margen=1.12, rot_z=0.0):
    """Encuadra todos los objetos visibles desde el ángulo dado (grados)."""
    bpy.context.view_layer.update()
    puntos = []
    for o in bpy.context.scene.objects:
        if o.type in ("MESH", "CURVE", "META", "FONT") and not o.hide_render and o.get("sin_encuadre") is None:
            puntos += [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector([min(p[i] for p in puntos) for i in range(3)])
    mx = Vector([max(p[i] for p in puntos) for i in range(3)])
    centro = (mn + mx) / 2
    radio = max((p - centro).length for p in puntos)
    cd = bpy.data.cameras.new("Cam")
    cd.lens = lente
    cd.sensor_width = 36
    cam = bpy.data.objects.new("Cam", cd)
    bpy.context.scene.collection.objects.link(cam)
    fov = 2 * math.atan(18 / lente)
    dist = radio / math.sin(fov / 2) * margen
    a, b = math.radians(az), math.radians(el)
    direc = Vector((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)))
    cam.location = centro + direc * dist
    q = (-direc).to_track_quat("-Z", "Y")
    cam.rotation_euler = q.to_euler()
    cam.rotation_euler.rotate_axis("Z", math.radians(rot_z))
    cd.clip_end = dist * 4
    bpy.context.scene.camera = cam
    return cam


def renderizar(nombre):
    ruta = os.path.join(SALIDA, nombre + ".png")
    bpy.context.scene.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    print("RECORTE", ruta)


# ================================================================ materiales
def _mat(nombre):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    return m, m.node_tree.nodes["Principled BSDF"]


def mat_brillante(nombre, color, rugosidad=0.12, metal=0.0, coat=1.0, emision=0.0, sss=0.0):
    """Plástico/laca glossy con capa de barniz (el 'gel' Aero)."""
    m, b = _mat(nombre)
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rugosidad
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Coat Roughness"].default_value = 0.02
    if emision:
        b.inputs["Emission Color"].default_value = (*color, 1)
        b.inputs["Emission Strength"].default_value = emision
    if sss:
        b.inputs["Subsurface Weight"].default_value = sss
        b.inputs["Subsurface Radius"].default_value = (0.3, 0.15, 0.1)
    return m


def mat_vidrio(nombre, color, borde=0.55, base=0.08, pelicula=0.0, ior=1.45, brillo_inf=0.0):
    """Vidrio Aero: transmisión real (sale transparente) + un borde de color opaco por Fresnel,
    para que el tinte sobreviva sobre cualquier foto. `pelicula` = iridiscencia (nm) de burbuja."""
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    nt = m.node_tree
    n = nt.nodes
    n.remove(n["Principled BSDF"])
    out = n["Material Output"]
    vid = n.new("ShaderNodeBsdfPrincipled")
    vid.inputs["Base Color"].default_value = (*[0.5 + 0.5 * c for c in color], 1)
    vid.inputs["Transmission Weight"].default_value = 1.0
    vid.inputs["Roughness"].default_value = 0.0
    vid.inputs["IOR"].default_value = ior
    if pelicula:
        vid.inputs["Thin Film Thickness"].default_value = pelicula
        vid.inputs["Thin Film IOR"].default_value = 1.33
    tinte = n.new("ShaderNodeBsdfPrincipled")
    tinte.inputs["Base Color"].default_value = (*color, 1)
    tinte.inputs["Roughness"].default_value = 0.05
    tinte.inputs["Coat Weight"].default_value = 1.0
    tinte.inputs["Emission Color"].default_value = (*color, 1)
    tinte.inputs["Emission Strength"].default_value = 0.35 + brillo_inf
    if pelicula:
        tinte.inputs["Thin Film Thickness"].default_value = pelicula
    lw = n.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.35
    mr = n.new("ShaderNodeMapRange")
    mr.inputs["To Min"].default_value = base
    mr.inputs["To Max"].default_value = base + borde
    nt.links.new(lw.outputs["Facing"], mr.inputs["Value"])
    fac = mr.outputs["Result"]
    if brillo_inf:
        # resplandor en la parte de abajo del orbe (luz que lo atraviesa)
        geo = n.new("ShaderNodeNewGeometry")
        sep = n.new("ShaderNodeSeparateXYZ")
        mr2 = n.new("ShaderNodeMapRange")
        mr2.inputs["From Min"].default_value = -0.2
        mr2.inputs["From Max"].default_value = -1.0
        mr2.inputs["To Max"].default_value = brillo_inf
        suma = n.new("ShaderNodeMath")
        suma.operation = "ADD"
        suma.use_clamp = True
        nt.links.new(geo.outputs["Normal"], sep.inputs[0])
        nt.links.new(sep.outputs["Z"], mr2.inputs["Value"])
        nt.links.new(fac, suma.inputs[0])
        nt.links.new(mr2.outputs["Result"], suma.inputs[1])
        fac = suma.outputs[0]
    mix = n.new("ShaderNodeMixShader")
    nt.links.new(fac, mix.inputs["Fac"])
    nt.links.new(vid.outputs[0], mix.inputs[1])
    nt.links.new(tinte.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    return m


def mat_emision_degradado(nombre, colores, fuerza=3.0, alfa_eje="Y"):
    """Cinta de luz (aurora): degradado de color a lo largo de U y transparencia en los bordes de V."""
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    nt = m.node_tree
    n = nt.nodes
    n.remove(n["Principled BSDF"])
    out = n["Material Output"]
    uv = n.new("ShaderNodeTexCoord")
    sep = n.new("ShaderNodeSeparateXYZ")
    nt.links.new(uv.outputs["UV"], sep.inputs[0])
    ramp = n.new("ShaderNodeValToRGB")
    nt.links.new(sep.outputs["X"], ramp.inputs[0])
    cr = ramp.color_ramp
    cr.elements[0].color = (*colores[0], 1)
    cr.elements[1].color = (*colores[-1], 1)
    for i, c in enumerate(colores[1:-1], 1):
        cr.elements.new(i / (len(colores) - 1)).color = (*c, 1)
    # alfa: 0 en los bordes de V, 1 al centro-abajo (cortina)
    ra = n.new("ShaderNodeValToRGB")
    nt.links.new(sep.outputs["Y"], ra.inputs[0])
    ca = ra.color_ramp
    ca.elements[0].position, ca.elements[0].color = 0.0, (0, 0, 0, 1)
    ca.elements[1].position, ca.elements[1].color = 1.0, (0, 0, 0, 1)
    ca.elements.new(0.25).color = (1, 1, 1, 1)
    ca.elements.new(0.55).color = (0.55, 0.55, 0.55, 1)
    em = n.new("ShaderNodeEmission")
    em.inputs["Strength"].default_value = fuerza
    nt.links.new(ramp.outputs[0], em.inputs["Color"])
    tr = n.new("ShaderNodeBsdfTransparent")
    mix = n.new("ShaderNodeMixShader")
    nt.links.new(ra.outputs[0], mix.inputs["Fac"])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    m.blend_method = "BLEND"
    return m


def mat_humo(nombre, color, densidad=6.0, escala=2.5, emision=None):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    nt = m.node_tree
    n = nt.nodes
    n.remove(n["Principled BSDF"])
    out = n["Material Output"]
    vol = n.new("ShaderNodeVolumePrincipled")
    vol.inputs["Color"].default_value = (*color, 1)
    if emision:
        vol.inputs["Emission Color"].default_value = (*emision, 1)
        vol.inputs["Emission Strength"].default_value = 0.6
    tc = n.new("ShaderNodeTexCoord")
    ruido = n.new("ShaderNodeTexNoise")
    ruido.inputs["Scale"].default_value = escala
    ruido.inputs["Detail"].default_value = 8
    ruido.inputs["Roughness"].default_value = 0.6
    # máscara esférica: densidad baja hacia el borde del contenedor
    dist = n.new("ShaderNodeVectorMath")
    dist.operation = "DISTANCE"
    dist.inputs[1].default_value = (0, 0, 0)
    nt.links.new(tc.outputs["Object"], dist.inputs[0])
    nt.links.new(tc.outputs["Object"], ruido.inputs["Vector"])
    caida = n.new("ShaderNodeMapRange")
    caida.inputs["From Min"].default_value = 1.0
    caida.inputs["From Max"].default_value = 0.2
    nt.links.new(dist.outputs["Value"], caida.inputs["Value"])
    rr = n.new("ShaderNodeMapRange")
    rr.inputs["From Min"].default_value = 0.45
    rr.inputs["From Max"].default_value = 0.75
    nt.links.new(ruido.outputs["Fac"], rr.inputs["Value"])
    mul = n.new("ShaderNodeMath")
    mul.operation = "MULTIPLY"
    nt.links.new(rr.outputs["Result"], mul.inputs[0])
    nt.links.new(caida.outputs["Result"], mul.inputs[1])
    mul2 = n.new("ShaderNodeMath")
    mul2.operation = "MULTIPLY"
    mul2.inputs[1].default_value = densidad
    nt.links.new(mul.outputs[0], mul2.inputs[0])
    nt.links.new(mul2.outputs[0], vol.inputs["Density"])
    nt.links.new(vol.outputs[0], out.inputs["Volume"])
    return m


# ================================================================ utilidades de malla
def activo():
    return bpy.context.active_object


def suave(o, sub=2):
    if sub:
        s = o.modifiers.new("Sub", "SUBSURF")
        s.levels = s.render_levels = sub
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.shade_smooth()
    return o


def asignar(o, m):
    o.data.materials.clear()
    o.data.materials.append(m)
    return o


def esfera(pos=(0, 0, 0), r=1.0, m=None, seg=64):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=pos, segments=seg, ring_count=seg // 2)
    o = activo()
    bpy.ops.object.shade_smooth()
    if m:
        asignar(o, m)
    return o


def cubo_redondo(pos=(0, 0, 0), tam=1.0, rot=(0, 0, 0), m=None, bisel=0.12, escala=(1, 1, 1)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=pos, rotation=rot)
    o = activo()
    o.scale = (tam * escala[0], tam * escala[1], tam * escala[2])
    bpy.ops.object.transform_apply(scale=True)
    b = o.modifiers.new("Bisel", "BEVEL")
    b.width = bisel * tam
    b.segments = 8
    bpy.ops.object.shade_smooth()
    if m:
        asignar(o, m)
    return o


def perfil_extruido(puntos, grosor=0.15, bisel=0.05, m=None, pos=(0, 0, 0), rot=(0, 0, 0), escala=1.0, cerrado=True, suave_curva=False):
    """Contorno 2D (lista de (x,y)) extruido con bisel redondo: estrellas, murciélagos, hojas..."""
    cd = bpy.data.curves.new("Perfil", "CURVE")
    cd.dimensions = "2D"
    cd.fill_mode = "BOTH"
    cd.extrude = grosor
    cd.bevel_depth = bisel
    cd.bevel_resolution = 6
    cd.resolution_u = 24
    sp = cd.splines.new("BEZIER" if suave_curva else "POLY")
    if suave_curva:
        sp.bezier_points.add(len(puntos) - 1)
        for bp, (x, y) in zip(sp.bezier_points, puntos):
            bp.co = (x * escala, y * escala, 0)
            bp.handle_left_type = bp.handle_right_type = "AUTO"
    else:
        sp.points.add(len(puntos) - 1)
        for p, (x, y) in zip(sp.points, puntos):
            p.co = (x * escala, y * escala, 0, 1)
    sp.use_cyclic_u = cerrado
    o = bpy.data.objects.new("Perfil", cd)
    bpy.context.scene.collection.objects.link(o)
    o.location = pos
    o.rotation_euler = rot
    if m:
        cd.materials.append(m)
    return o


def tubo(puntos, radio=0.08, m=None, cerrado=False):
    cd = bpy.data.curves.new("Tubo", "CURVE")
    cd.dimensions = "3D"
    cd.bevel_depth = radio
    cd.bevel_resolution = 8
    cd.use_fill_caps = True
    sp = cd.splines.new("POLY")
    sp.points.add(len(puntos) - 1)
    for p, c in zip(sp.points, puntos):
        p.co = (*c, 1)
    sp.use_cyclic_u = cerrado
    o = bpy.data.objects.new("Tubo", cd)
    bpy.context.scene.collection.objects.link(o)
    if m:
        cd.materials.append(m)
    return o


def metabolas(elementos, m=None, umbral=0.6, res=0.04):
    """elementos: (tipo, pos, radio, tam_xyz_o_None, rot). Devuelve objeto meta (se convierte a malla)."""
    md = bpy.data.metaballs.new("Meta")
    md.resolution = md.render_resolution = res
    md.threshold = umbral
    for tipo, pos, r, tam, rot in elementos:
        el = md.elements.new(type=tipo)
        el.co = pos
        el.radius = r
        if tam:
            el.size_x, el.size_y, el.size_z = tam
        if rot:
            el.rotation = Euler(rot).to_quaternion()
    o = bpy.data.objects.new("Meta", md)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.convert(target="MESH")
    o = activo()
    bpy.ops.object.shade_smooth()
    if m:
        asignar(o, m)
    return o


def importar_fbx(rel, materiales=None):
    """Importa un FBX del juego; `materiales` = función(nombre_mat, color) -> material nuevo o None."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ASSETS, rel))
    nuevos = [o for o in bpy.data.objects if o not in antes]
    cache = {}
    for o in nuevos:
        if o.type != "MESH":
            continue
        bpy.context.view_layer.objects.active = o
        for i, slot in enumerate(o.material_slots):
            mv = slot.material
            if not mv:
                continue
            if mv.name not in cache:
                col = (0.8, 0.8, 0.8)
                if mv.use_nodes and "Principled BSDF" in mv.node_tree.nodes:
                    col = tuple(mv.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value)[:3]
                nuevo = materiales(mv.name, col) if materiales else None
                cache[mv.name] = nuevo or mv
                if not nuevo and mv.use_nodes and "Principled BSDF" in mv.node_tree.nodes:
                    b = mv.node_tree.nodes["Principled BSDF"]
                    b.inputs["Roughness"].default_value = min(b.inputs["Roughness"].default_value, 0.25)
                    b.inputs["Coat Weight"].default_value = 0.8
                    b.inputs["Coat Roughness"].default_value = 0.03
            slot.material = cache[mv.name]
        for p in o.data.polygons:
            p.use_smooth = True
    return nuevos


def girar_todo(objs, rot):
    vacio = bpy.data.objects.new("Pivote", None)
    bpy.context.scene.collection.objects.link(vacio)
    for o in objs:
        if o.parent is None:
            o.parent = vacio
    vacio.rotation_euler = [math.radians(a) for a in rot]
    bpy.context.view_layer.update()
    return vacio


# ================================================================ recortes
RECORTES = {}


def recorte(nombre, mundo="estudio", **cam):
    def deco(f):
        RECORTES[nombre] = (f, mundo, cam)
        return f
    return deco


# ---------- vidrio y agua
def _orbe(color, pelicula=0.0, brillo=0.9):
    luces()
    o = esfera(r=1.0, m=mat_vidrio("Orbe", color, borde=0.6, base=0.06, pelicula=pelicula, brillo_inf=brillo))
    # reflejo interior "sonrisa" de los orbes Aero: casquete brillante arriba
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.93, location=(0, 0, 0.04), segments=64, ring_count=32)
    cap = activo()
    bm = bmesh.new()
    bm.from_mesh(cap.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < 0.35], context="VERTS")
    bm.to_mesh(cap.data)
    bm.free()
    cap.scale = (0.86, 0.86, 1.0)
    bpy.ops.object.shade_smooth()
    m, b = _mat("Brillo")
    b.inputs["Base Color"].default_value = (1, 1, 1, 1)
    b.inputs["Emission Color"].default_value = (1, 1, 1, 1)
    b.inputs["Emission Strength"].default_value = 1.2
    b.inputs["Alpha"].default_value = 0.55
    asignar(cap, m)


for _n, _c in {"orbe_aqua": (0.1, 0.75, 0.95), "orbe_lima": (0.45, 0.9, 0.1), "orbe_rosa": (1.0, 0.35, 0.7),
               "orbe_azul": (0.1, 0.35, 1.0), "orbe_violeta": (0.55, 0.25, 1.0), "orbe_ambar": (1.0, 0.6, 0.1)}.items():
    recorte(_n, el=8)(lambda c=_c: _orbe(c))


@recorte("burbuja", el=5)
def _burbuja():
    luces(1.2)
    esfera(r=1.0, m=mat_vidrio("Burbuja", (0.85, 0.95, 1.0), borde=0.5, base=0.02, pelicula=520, ior=1.05))


@recorte("burbuja_iris", el=5)
def _burbuja2():
    luces(1.2)
    esfera(r=1.0, m=mat_vidrio("Burbuja", (0.7, 0.9, 1.0), borde=0.45, base=0.02, pelicula=820, ior=1.05))


def _gota(color=(0.15, 0.6, 1.0)):
    luces()
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1, segments=64, ring_count=48)
    o = activo()
    for v in o.data.vertices:
        z = v.co.z
        if z > -0.2:
            t = (z + 0.2) / 1.2
            k = max(0.0, 1 - t) ** 1.6
            v.co.x *= k
            v.co.y *= k
            v.co.z = z + t * 1.3
    bpy.ops.object.shade_smooth()
    suave(o, 1)
    asignar(o, mat_vidrio("Gota", color, borde=0.55, base=0.05, brillo_inf=0.8))


recorte("gota_agua", el=4)(lambda: _gota())
recorte("gota_rosa", el=4)(lambda: _gota((1.0, 0.25, 0.6)))


@recorte("salpicadura", el=22, lente=50)
def _salpicadura():
    luces()
    random.seed(7)
    el = [("ELLIPSOID", (0, 0, 0), 1.0, (2.4, 2.4, 0.25), None)]
    for i in range(26):
        a = i / 26 * math.tau + random.uniform(-0.05, 0.05)
        h = random.uniform(0.9, 1.5)
        r = 1.9
        el.append(("CAPSULE", (math.cos(a) * r, math.sin(a) * r, h / 2), 0.4, (h / 2, 0.1, 0.1),
                   (0, -math.pi / 2 + random.uniform(-0.3, 0.3) * 0, a)))
        el.append(("BALL", (math.cos(a) * (r + 0.15 * h), math.sin(a) * (r + 0.15 * h), h + 0.25), 0.36, None, None))
    for i in range(9):
        a = random.uniform(0, math.tau)
        el.append(("BALL", (math.cos(a) * random.uniform(1.5, 3.0), math.sin(a) * random.uniform(1.5, 3.0), random.uniform(1.4, 2.6)), random.uniform(0.18, 0.32), None, None))
    # columna central
    el.append(("CAPSULE", (0, 0, 1.0), 0.45, (0.9, 0.1, 0.1), (0, -math.pi / 2, 0)))
    el.append(("BALL", (0, 0, 2.35), 0.55, None, None))
    metabolas(el, mat_vidrio("Agua", (0.1, 0.6, 1.0), borde=0.6, base=0.08, brillo_inf=0.6), umbral=0.5, res=0.05)


@recorte("ola_agua", el=12)
def _ola():
    luces()
    pts = []
    for i in range(160):
        t = i / 159
        a = t * math.tau * 1.7
        r = 2.2 - 1.6 * t
        pts.append((math.cos(a) * r, math.sin(a) * r * 0.55, t * 1.5 + 0.3 * math.sin(a * 2)))
    o = tubo(pts, radio=0.32, m=mat_vidrio("Agua", (0.1, 0.65, 1.0), borde=0.6, base=0.08, brillo_inf=0.6))
    o.data.taper_object = None
    # adelgaza hacia la punta
    for p, w in zip(o.data.splines[0].points, [1 - 0.75 * i / 159 for i in range(160)]):
        p.radius = w


@recorte("cubo_vidrio", el=28, az=35)
def _cubo_vidrio():
    luces()
    cubo_redondo(tam=1.4, rot=(0.3, 0.2, 0.5), m=mat_vidrio("CuboV", (0.2, 0.8, 0.95), borde=0.7, base=0.1), bisel=0.14)


@recorte("capsula_vidrio", el=15)
def _capsula():
    luces()
    metabolas([("CAPSULE", (0, 0, 0), 0.7, (1.0, 0.1, 0.1), (0, 0, 0.5))],
              mat_vidrio("Capsula", (0.35, 0.95, 0.4), borde=0.6, base=0.08, brillo_inf=0.6), res=0.03)


@recorte("anillo_vidrio", el=35)
def _anillo():
    luces()
    bpy.ops.mesh.primitive_torus_add(major_radius=1.2, minor_radius=0.28, major_segments=96, minor_segments=32, rotation=(0.6, 0.2, 0))
    o = activo()
    bpy.ops.object.shade_smooth()
    asignar(o, mat_vidrio("Anillo", (0.1, 0.8, 0.9), borde=0.6, base=0.1, brillo_inf=0.4))


@recorte("cristal_prisma", el=20, az=30)
def _prisma():
    luces()
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.7, radius2=0.0, depth=1.6, location=(0, 0, 0.8))
    a = activo()
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.7, radius2=0.0, depth=0.9, location=(0, 0, -0.45), rotation=(math.pi, 0, 0))
    b = activo()
    for o in (a, b):
        asignar(o, mat_vidrio("Cristal", (0.6, 0.4, 1.0), borde=0.75, base=0.15, pelicula=600, ior=1.6))
    girar_todo([a, b], (15, 10, 0))


@recorte("control_juego", el=48, az=8)
def _control():
    """Mando translúcido estilo consola de los 2000 (aqua gel)."""
    luces()
    cuerpo = metabolas([
        ("CAPSULE", (0, 0, 0), 1.0, (1.3, 0.1, 0.1), None),
        ("ELLIPSOID", (-1.55, -0.85, -0.05), 0.95, (0.55, 0.95, 0.45), (0, 0, -0.35)),
        ("ELLIPSOID", (1.55, -0.85, -0.05), 0.95, (0.55, 0.95, 0.45), (0, 0, 0.35)),
    ], mat_vidrio("Mando", (0.1, 0.75, 0.9), borde=0.75, base=0.35, brillo_inf=0.4), umbral=0.6, res=0.05)
    cuerpo.scale = (1, 1, 0.55)
    gris = mat_brillante("Cruz", (0.05, 0.08, 0.12), 0.15)
    cubo_redondo((-1.35, 0.05, 0.62), 1, m=gris, escala=(0.7, 0.22, 0.14), bisel=0.05)
    cubo_redondo((-1.35, 0.05, 0.62), 1, m=gris, escala=(0.22, 0.7, 0.14), bisel=0.05)
    for (x, y), c in zip([(1.35, 0.4), (1.75, 0.0), (0.95, 0.0), (1.35, -0.4)],
                         [(0.2, 0.9, 0.2), (1.0, 0.15, 0.15), (0.15, 0.4, 1.0), (1.0, 0.8, 0.05)]):
        esfera((x, y, 0.55), 0.2, mat_brillante("Boton", c, 0.08, emision=0.4))
    for x in (-0.6, 0.6):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.3, depth=0.25, location=(x, -0.7, 0.55), vertices=48)
        bpy.ops.object.shade_smooth()
        asignar(activo(), mat_brillante("Stick", (0.92, 0.95, 1.0), 0.2))
    esfera((-0.22, 0.35, 0.5), 0.09, mat_brillante("Start", (0.92, 0.95, 1.0), 0.2))
    esfera((0.22, 0.35, 0.5), 0.09, mat_brillante("Start", (0.92, 0.95, 1.0), 0.2))


# ---------- naturaleza (modelos del mariposario)
def _mat_mariposa(color, pelicula):
    def f(nombre, col):
        if nombre.lower().startswith(("vidrio", "ala", "cristal", "prisma", "cuarzo", "oro", "dorad")) or True:
            return None
    return f


def _mariposa(rel, rot=(0, 0, 0), vidrio=None, pelicula=0):
    luces(1.1)

    def mats(nombre, col):
        if vidrio is not None:
            return mat_vidrio("Ala_" + nombre, col if vidrio == "propio" else vidrio, borde=0.75, base=0.3, pelicula=pelicula, brillo_inf=0.3)
        return mat_brillante("M_" + nombre, col, 0.1, emision=0.1)
    objs = importar_fbx(rel, mats)
    girar_todo(objs, rot)


recorte("mariposa_cristal", el=70, az=10)(lambda: _mariposa("Shared/Models/Mariposario/Mariposa_Cristal.fbx", vidrio="propio", pelicula=380))
recorte("mariposa_prisma", el=65, az=-15)(lambda: _mariposa("Shared/Models/Mariposario/Mariposa_Prisma.fbx", vidrio="propio", pelicula=700))
recorte("mariposa_rosa", el=60, az=25)(lambda: _mariposa("Shared/Models/Mariposario/Mariposa_CuarzoRosa.fbx", vidrio="propio", pelicula=300))
recorte("mariposa_dorada", el=70, az=-25)(lambda: _mariposa("Shared/Models/Mariposario/Mariposa_Dorada.fbx"))
recorte("mariposa_mensajera", el=62, az=30)(lambda: _mariposa("Shared/Models/Mariposario/Mariposa_Mensajera.fbx"))


def _modelo(rel, rot=(0, 0, 0), fuerza=1.0):
    luces(fuerza)
    objs = importar_fbx(rel)
    girar_todo(objs, rot)
    return objs


recorte("tulipan", el=12, az=15)(lambda: _modelo("Shared/Models/Mariposario/Flor_Tulipan.fbx"))
recorte("hibisco", el=40, az=20)(lambda: _modelo("Shared/Models/Mariposario/Flor_Hibisco.fbx"))
recorte("margarita", el=55, az=10)(lambda: _modelo("Shared/Models/Mariposario/Flor_Margarita.fbx"))
recorte("loto", el=30, az=0)(lambda: _modelo("Shared/Models/Mariposario/Flor_Loto.fbx"))
recorte("nenufar", el=55, az=0)(lambda: _modelo("Shared/Models/Mariposario/Nenufar.fbx"))
recorte("monstera", el=25, az=30)(lambda: _modelo("Shared/Models/Mariposario/Planta_Monstera.fbx"))
recorte("capullo", el=10, az=20)(lambda: _modelo("Shared/Models/Mariposario/Capullo.fbx"))


def _hoja(color=(0.2, 0.75, 0.1)):
    luces()
    pts = []
    for i in range(41):
        t = i / 40
        pts.append((math.sin(t * math.pi) ** 0.9 * 0.55, t * 2.2 - 1.1))
    pts += [(-x, y) for x, y in reversed(pts[1:-1])]
    o = perfil_extruido(pts, grosor=0.03, bisel=0.03, m=mat_brillante("Hoja", color, 0.1, sss=0.2))
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.convert(target="MESH")
    o = activo()
    for v in o.data.vertices:  # curvatura de la hoja
        v.co.z += 0.35 * (v.co.x ** 2) * 2 - 0.15 * (v.co.y ** 2)
    suave(o, 1)
    # nervadura
    tubo([(0, -1.25, 0.06), (0, 1.0, -0.12)], 0.025, mat_brillante("Nervio", (0.7, 0.95, 0.4), 0.2))
    o.rotation_euler = (0.25, 0.1, 0.6)
    o.select_set(True)
    for t in bpy.context.scene.objects:
        if t.name.startswith("Tubo"):
            t.parent = o


recorte("hoja_verde", el=80, az=10)(lambda: _hoja())
recorte("hoja_lima", el=80, az=-20)(lambda: _hoja((0.5, 0.9, 0.1)))


@recorte("mariquita", el=55, az=20)
def _mariquita():
    luces()
    cuerpo = esfera(r=1, m=mat_brillante("Rojo", (0.95, 0.05, 0.02), 0.06))
    cuerpo.scale = (0.9, 1.1, 0.6)
    esfera((0, 1.0, 0.05), 0.45, mat_brillante("Negro", (0.01, 0.01, 0.01), 0.08)).scale = (1, 0.8, 0.7)
    negro = bpy.data.materials["Negro"]
    for x, y in [(0.35, 0.4), (-0.35, 0.4), (0.45, -0.2), (-0.45, -0.2), (0.25, -0.7), (-0.25, -0.7)]:
        z = 0.6 * math.sqrt(max(0.0, 1 - (x / 0.9) ** 2 - (y / 1.1) ** 2))
        esfera((x, y, z - 0.02), 0.17, negro).scale = (1, 1, 0.4)
    tubo([(0, 1.05, 0.62), (0, -1.08, 0.08)], 0.015, negro)


# ---------- modelos del juego
def _mats_camarabot(nombre, col):
    tex = os.path.join(ASSETS, "Core/Models/CamaraBot/CamaraBot_Color.png")
    if nombre == "Camara_Cuerpo" and os.path.exists(tex):
        m, b = _mat("CB_Cuerpo")
        img = m.node_tree.nodes.new("ShaderNodeTexImage")
        img.image = bpy.data.images.load(tex)
        m.node_tree.links.new(img.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = 0.12
        b.inputs["Coat Weight"].default_value = 1.0
        return m
    if nombre == "Camara_Pantalla":
        return mat_brillante("CB_Pantalla", col, 0.05, emision=0.25)
    return None


recorte("camarabot", el=12, az=-28)(lambda: (luces(), girar_todo(importar_fbx("Core/Models/CamaraBot/CamaraBot.fbx", _mats_camarabot), (0, 0, 0))))
def _mats_dirigible(nombre, col):
    """El logo "Glossy Horizons" va en una textura con alfa (como M_Dirigible_logo en Unity)."""
    tex = os.path.join(ASSETS, "Shared/Models/Dirigible/T_Dirigible_Logo.png")
    if nombre != "Dirigible_logo" or not os.path.exists(tex):
        return None
    m, b = _mat("Logo")
    nt = m.node_tree
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = bpy.data.images.load(tex)
    nt.links.new(img.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(img.outputs["Alpha"], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.15
    b.inputs["Coat Weight"].default_value = 1.0
    return m


recorte("dirigible", el=8, az=22, lente=70)(lambda: (luces(), girar_todo(importar_fbx("Shared/Models/Dirigible/Dirigible.fbx", _mats_dirigible), (0, 0, 0))))
recorte("globo_1", el=8, az=10)(lambda: _modelo("Shared/Models/Globos/Globo_1.fbx"))
recorte("globo_2", el=8, az=40)(lambda: _modelo("Shared/Models/Globos/Globo_2.fbx"))
recorte("globo_3", el=8, az=-20)(lambda: _modelo("Shared/Models/Globos/Globo_3.fbx"))
recorte("globo_4", el=8, az=70)(lambda: _modelo("Shared/Models/Globos/Globo_4.fbx"))


def _portal(neon, marco, mundo_oscuro=False):
    luces(0.8)
    bpy.ops.mesh.primitive_torus_add(major_radius=1.5, minor_radius=0.22, major_segments=128, minor_segments=32, rotation=(math.pi / 2, 0, 0))
    bpy.ops.object.shade_smooth()
    asignar(activo(), mat_brillante("Marco", marco, 0.08, metal=0.3))
    bpy.ops.mesh.primitive_torus_add(major_radius=1.5, minor_radius=0.07, major_segments=128, minor_segments=16, location=(0, -0.2, 0), rotation=(math.pi / 2, 0, 0))
    bpy.ops.object.shade_smooth()
    asignar(activo(), mat_brillante("Neon", neon, 0.1, emision=6.0))
    # velo del portal: disco emisivo semitransparente con remolino
    bpy.ops.mesh.primitive_circle_add(radius=1.42, fill_type="NGON", vertices=96, rotation=(math.pi / 2, 0, 0))
    m = bpy.data.materials.new("Velo")
    m.use_nodes = True
    nt = m.node_tree
    n = nt.nodes
    n.remove(n["Principled BSDF"])
    em = n.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*neon, 1)
    em.inputs["Strength"].default_value = 2.0
    tr = n.new("ShaderNodeBsdfTransparent")
    mix = n.new("ShaderNodeMixShader")
    tc = n.new("ShaderNodeTexCoord")
    ond = n.new("ShaderNodeTexWave")
    ond.wave_type = "RINGS"
    ond.inputs["Scale"].default_value = 1.4
    ond.inputs["Distortion"].default_value = 6
    mr = n.new("ShaderNodeMapRange")
    mr.inputs["To Min"].default_value = 0.15
    mr.inputs["To Max"].default_value = 0.65
    nt.links.new(tc.outputs["Object"], ond.inputs["Vector"])
    nt.links.new(ond.outputs["Fac"], mr.inputs["Value"])
    nt.links.new(mr.outputs["Result"], mix.inputs["Fac"])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], n["Material Output"].inputs["Surface"])
    asignar(activo(), m)


recorte("portal_aqua", el=5, az=-25)(lambda: _portal((0.1, 0.9, 1.0), (0.85, 0.92, 1.0)))
recorte("portal_dark", "oscuro", el=5, az=25)(lambda: _portal((0.5, 1.0, 0.1), (0.01, 0.01, 0.012)))
recorte("portal_evil", "evil", el=5, az=-20)(lambda: _portal((1.0, 0.05, 0.1), (0.05, 0.0, 0.03)))


# ---------- Y2K vectorial
def _estrella_pts(puntas=5, r1=1.0, r2=0.45):
    return [((r1 if i % 2 == 0 else r2) * math.sin(i * math.pi / puntas), (r1 if i % 2 == 0 else r2) * math.cos(i * math.pi / puntas)) for i in range(puntas * 2)]


def _estrella(color, metal=0.0, puntas=5, r2=0.45, rot=(0.35, -0.3, 0.2)):
    luces()
    perfil_extruido(_estrella_pts(puntas, 1.0, r2), grosor=0.12, bisel=0.12, m=mat_brillante("Estrella", color, 0.06, metal=metal, emision=0.0 if metal else 0.15), rot=rot)


recorte("estrella_cromo", el=88)(lambda: _estrella((0.95, 0.97, 1.0), metal=1.0))
recorte("estrella_amarilla", el=88)(lambda: _estrella((1.0, 0.82, 0.05)))
recorte("estrella_rosa", el=88)(lambda: _estrella((1.0, 0.25, 0.65), rot=(-0.3, 0.4, -0.3)))
recorte("estrella_aqua4", el=88)(lambda: _estrella((0.1, 0.85, 0.95), puntas=4, r2=0.3, rot=(0.2, 0.3, 0.4)))
recorte("destello_cromo", el=88)(lambda: _estrella((0.95, 0.97, 1.0), metal=1.0, puntas=4, r2=0.16, rot=(0.25, -0.2, 0.0)))


def _diana(colores, rot=(0.5, -0.35, 0.1)):
    luces()
    objs = []
    n = len(colores)
    for i, c in enumerate(colores):
        r = 1.0 - i / n
        bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=0.16 + i * 0.05, vertices=128, location=(0, 0, i * 0.025))
        o = activo()
        b = o.modifiers.new("Bisel", "BEVEL")
        b.width = 0.04
        b.segments = 6
        bpy.ops.object.shade_smooth()
        asignar(o, mat_brillante("Anillo%d" % i, c, 0.07, metal=1.0 if c == "cromo" else 0.0) if c != "cromo" else mat_brillante("Cromo", (0.95, 0.97, 1.0), 0.05, metal=1.0))
        objs.append(o)
    girar_todo(objs, [math.degrees(a) for a in rot])


recorte("diana_roja", el=88)(lambda: _diana([(0.95, 0.08, 0.1), (1, 1, 1), (0.95, 0.08, 0.1), (1, 1, 1), (0.95, 0.08, 0.1)]))
recorte("diana_aqua", el=88)(lambda: _diana([(0.05, 0.6, 1.0), "cromo", (0.5, 1.0, 0.1), "cromo", (0.05, 0.6, 1.0)], rot=(-0.45, 0.4, 0.0)))


def _espiral(color, metal=0.0, vueltas=3.0):
    luces()
    pts = []
    for i in range(240):
        t = i / 239
        a = t * math.tau * vueltas
        r = 0.1 + 1.0 * t
        pts.append((math.cos(a) * r, math.sin(a) * r, 0.0))
    o = tubo(pts, 0.08, mat_brillante("Espiral", color, 0.06, metal=metal))
    o.rotation_euler = (0.5, 0.3, 0)


recorte("espiral_cromo", el=88)(lambda: _espiral((0.95, 0.97, 1.0), metal=1.0))
recorte("espiral_lima", el=88)(lambda: _espiral((0.45, 0.95, 0.1)))
recorte("espiral_rosa", el=88)(lambda: _espiral((1.0, 0.3, 0.7), vueltas=2.5))


@recorte("orbe_cromo", el=10)
def _orbe_cromo():
    luces()
    esfera(r=1.0, m=mat_brillante("Cromo", (0.95, 0.97, 1.0), 0.03, metal=1.0))
    bpy.ops.mesh.primitive_torus_add(major_radius=1.45, minor_radius=0.06, major_segments=128, minor_segments=16, rotation=(1.25, 0.3, 0))
    bpy.ops.object.shade_smooth()
    asignar(activo(), mat_brillante("AnilloNeon", (0.1, 0.9, 1.0), 0.1, emision=2.0))


# ---------- Dark Aero
def _cubo_laca(semilla, n=1, acento=None):
    luces(1.3, rim=(0.8, 1.0, 0.7), tam_clave=1.5)
    random.seed(semilla)
    laca = mat_brillante("LacaNegra", (0.004, 0.004, 0.005), 0.08)
    for i in range(n):
        pos = (random.uniform(-0.6, 0.6) * (n > 1), random.uniform(-0.6, 0.6) * (n > 1), i * 0.9 * (n > 1))
        cubo_redondo(pos, random.uniform(0.8, 1.2) if n > 1 else 1.4, rot=[random.uniform(0, math.pi) for _ in range(3)], m=laca, bisel=0.1)
    if acento:
        # filo de neón en una arista: tubo emisivo pegado al cubo
        bpy.ops.mesh.primitive_torus_add(major_radius=1.25, minor_radius=0.035, major_segments=4, minor_segments=12, rotation=(0.2, 0.9, 0.4))
        bpy.ops.object.shade_smooth()
        asignar(activo(), mat_brillante("Filo", acento, 0.1, emision=5.0))


recorte("cubo_negro_1", "oscuro", el=25, az=30)(lambda: _cubo_laca(1))
recorte("cubo_negro_2", "oscuro", el=35, az=-15)(lambda: _cubo_laca(2))
recorte("cubo_negro_3", "oscuro", el=15, az=60)(lambda: _cubo_laca(3))
recorte("cubos_negros_pila", "oscuro", el=20, az=25)(lambda: _cubo_laca(4, n=3))
recorte("cubo_negro_rojo", "evil", el=25, az=20)(lambda: _cubo_laca(5, acento=(1.0, 0.05, 0.08)))


@recorte("orbe_negro", "oscuro", el=8)
def _orbe_negro():
    luces(1.3)
    esfera(r=1.0, m=mat_brillante("Laca", (0.004, 0.004, 0.006), 0.04))
    bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=0.025, major_segments=128, minor_segments=12, rotation=(math.pi / 2 - 0.25, 0, 0.3))
    bpy.ops.object.shade_smooth()
    asignar(activo(), mat_brillante("NeonLima", (0.45, 1.0, 0.1), 0.1, emision=6.0))


@recorte("orbe_negro_vidrio", "oscuro", el=8)
def _orbe_negro2():
    luces(1.4)
    esfera(r=1.0, m=mat_vidrio("Humo", (0.02, 0.03, 0.04), borde=0.5, base=0.55))


@recorte("barra_negra", "oscuro", el=25, az=40)
def _barra():
    luces(1.3)
    cubo_redondo(tam=1, rot=(0.3, 0.1, 0.6), escala=(3.2, 0.6, 0.6), m=mat_brillante("Laca", (0.004, 0.004, 0.005), 0.08), bisel=0.12)


@recorte("piramide_negra", "oscuro", el=15, az=20)
def _piramide():
    luces(1.3)
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=1.2, depth=1.6, rotation=(0.15, 0.1, 0.4))
    o = activo()
    b = o.modifiers.new("Bisel", "BEVEL")
    b.width = 0.06
    b.segments = 6
    bpy.ops.object.shade_smooth()
    asignar(o, mat_brillante("Laca", (0.004, 0.004, 0.005), 0.06))


# ---------- Frutiger Evil
def _silueta_murcielago():
    """Mitad derecha del contorno: cabeza con oreja, borde de ataque curvo y tres festones abajo."""
    pts = [(0, 0.16), (0.045, 0.2), (0.075, 0.36), (0.1, 0.2), (0.14, 0.17)]
    for i in range(1, 13):  # borde de ataque: arco hasta la punta del ala
        t = i / 12
        pts.append((0.14 + 0.86 * t, 0.17 + 0.3 * math.sin(t * math.pi * 0.85) - 0.02 * t))
    puntas = [(1.0, 0.36), (0.74, 0.02), (0.48, -0.06), (0.24, -0.12), (0.08, -0.06)]
    for (x0, y0), (x1, y1) in zip(puntas[:-1], puntas[1:]):  # festones: arcos hacia arriba
        for k in range(1, 9):
            t = k / 8
            pts.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + 0.12 * math.sin(t * math.pi)))
    pts += [(0.04, -0.14), (0, -0.2)]
    return pts


BAT = _silueta_murcielago()


def _murcielago(rot=(0.2, -0.15, 0.1)):
    luces(0.5, rim=(1.0, 0.2, 0.3), tam_clave=1.0)
    pts = BAT + [(-x, y) for x, y in reversed(BAT[1:-1])]
    m = mat_brillante("Murcielago", (0.035, 0.005, 0.04), 0.3, coat=0.0)
    m.node_tree.nodes["Principled BSDF"].inputs["Specular Tint"].default_value = (0.5, 0.03, 0.12, 1)  # reflejos rojizos
    perfil_extruido(pts, grosor=0.03, bisel=0.025, escala=2.0, m=m, rot=rot)
    for x in (-0.09, 0.09):
        esfera((x, 0.33, 0.07), 0.04, mat_brillante("Ojo", (1.0, 0.05, 0.05), 0.1, emision=8.0)).rotation_euler = rot


recorte("murcielago_1", "evil", el=88)(lambda: _murcielago())
recorte("murcielago_2", "evil", el=88)(lambda: _murcielago((-0.15, 0.25, -0.4)))
recorte("murcielago_3", "evil", el=88)(lambda: _murcielago((0.1, -0.3, 0.35)))


def _humo(semilla, color=(0.12, 0.05, 0.15), emision=None):
    luces(1.0, tinte=(1.0, 0.8, 0.9), rim=(1.0, 0.2, 0.3))
    bpy.ops.mesh.primitive_cube_add(size=2.0)
    o = activo()
    m = mat_humo("Humo", color, densidad=14.0, escala=1.8 + semilla * 0.3, emision=emision)
    m.node_tree.nodes["Noise Texture"].noise_dimensions = "4D"
    m.node_tree.nodes["Noise Texture"].inputs["W"].default_value = semilla * 3.1
    asignar(o, m)
    o.scale = (1.6, 1.0, 1.0)
    bpy.context.scene.cycles.volume_bounces = 2


recorte("humo_1", "evil", el=5, margen=0.95)(lambda: _humo(1))
recorte("humo_2", "evil", el=5, margen=0.95)(lambda: _humo(2, (0.3, 0.05, 0.08)))
recorte("humo_3", "evil", el=5, margen=0.95)(lambda: _humo(3, (0.08, 0.06, 0.1), (0.6, 0.0, 0.2)))


@recorte("cometa", "evil", el=0, az=0)
def _cometa():
    luces(0.5)
    esfera(r=0.6, m=mat_vidrio("Nucleo", (1.0, 0.35, 0.05), borde=0.7, base=0.35, brillo_inf=1.5))
    esfera(r=0.3, m=mat_brillante("Brasa", (1.0, 0.55, 0.15), 0.2, emision=1.5))
    return
    # cola: cono emisivo que se desvanece
    bpy.ops.mesh.primitive_cone_add(vertices=64, radius1=0.6, radius2=0.02, depth=4.5, location=(2.25, 0, 0), rotation=(0, math.pi / 2, 0))
    cola = activo()
    bpy.ops.object.shade_smooth()
    m = bpy.data.materials.new("Cola")
    m.use_nodes = True
    nt = m.node_tree
    n = nt.nodes
    n.remove(n["Principled BSDF"])
    tc = n.new("ShaderNodeTexCoord")
    sep = n.new("ShaderNodeSeparateXYZ")
    ramp = n.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0, 0, 0, 1)
    ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
    mr = n.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = 1.0
    mr.inputs["From Max"].default_value = -1.0
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
    nt.links.new(mr.outputs["Result"], ramp.inputs[0])
    em = n.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (1.0, 0.15, 0.05, 1)
    em.inputs["Strength"].default_value = 4.0
    tr = n.new("ShaderNodeBsdfTransparent")
    mix = n.new("ShaderNodeMixShader")
    nt.links.new(sep.outputs["Z"], mix.inputs["Fac"])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], n["Material Output"].inputs["Surface"])
    asignar(cola, m)
    for o in (cola,):
        pass
    piv = girar_todo([o for o in bpy.context.scene.objects if o.type == "MESH"], (0, 25, -20))


def _goteo(semilla, color=(0.75, 0.0, 0.03), ancho=3.0):
    luces(1.2, rim=(1.0, 0.6, 0.6))
    random.seed(semilla)
    el = [("CAPSULE", (0, 0, 0), 0.45, (ancho / 2, 0.1, 0.1), None)]
    x = -ancho / 2 + 0.2
    while x < ancho / 2 - 0.1:
        largo = random.uniform(0.3, 2.2)
        el.append(("CAPSULE", (x, 0, -largo / 2), 0.22, (largo / 2, 0.05, 0.05), (0, math.pi / 2, 0)))
        el.append(("BALL", (x, 0, -largo - 0.1), random.uniform(0.25, 0.34), None, None))
        x += random.uniform(0.35, 0.7)
    metabolas(el, mat_brillante("Liquido", color, 0.03, sss=0.4), umbral=0.55, res=0.04)


recorte("liquido_rojo", "evil", el=5, az=8)(lambda: _goteo(3))
recorte("liquido_rojo_2", "evil", el=5, az=-10)(lambda: _goteo(9, ancho=2.2))


@recorte("charco_rojo", "evil", el=55)
def _charco():
    luces(1.2, rim=(1.0, 0.6, 0.6))
    random.seed(11)
    el = [("ELLIPSOID", (0, 0, 0), 1.0, (1.4, 1.0, 0.12), None)]
    for i in range(10):
        a = random.uniform(0, math.tau)
        d = random.uniform(1.0, 1.9)
        el.append(("ELLIPSOID", (math.cos(a) * d, math.sin(a) * d * 0.8, 0), random.uniform(0.4, 0.7), (1, 1, 0.12), None))
    metabolas(el, mat_brillante("Liquido", (0.7, 0.0, 0.03), 0.02, sss=0.3), umbral=0.5, res=0.05)


@recorte("orbe_rojo", "evil", el=8)
def _orbe_rojo():
    luces(1.1, rim=(1.0, 0.3, 0.3))
    esfera(r=1.0, m=mat_vidrio("OrbeRojo", (0.8, 0.02, 0.08), borde=0.6, base=0.25, brillo_inf=1.2))


# ---------- aurora
def _cinta(colores, semilla, fuerza=1.1):
    random.seed(semilla)
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=160, y_subdivisions=24, size=1.0)
    o = activo()
    f1, f2 = random.uniform(1.5, 2.5), random.uniform(3, 5)
    for v in o.data.vertices:
        u = v.co.x + 0.5
        v.co.x = u * 6 - 3
        v.co.z = (v.co.y + 0.5) * 2.0 + 0.5 * math.sin(u * f1 * math.pi + semilla)
        v.co.y = 0.9 * math.sin(u * f2 + semilla) + 0.25 * math.sin(u * 11)
    bpy.ops.object.shade_smooth()
    asignar(o, mat_emision_degradado("Aurora", colores, fuerza))
    o.rotation_euler = (0, random.uniform(-0.2, 0.2), 0)


recorte("aurora_1", el=8, margen=0.95)(lambda: _cinta([(0.1, 1.0, 0.5), (0.1, 0.9, 0.95), (0.5, 0.3, 1.0), (1.0, 0.3, 0.8)], 1))
recorte("aurora_2", el=8, margen=0.95)(lambda: _cinta([(1.0, 0.4, 0.7), (0.6, 0.3, 1.0), (0.1, 0.7, 1.0), (0.2, 1.0, 0.6)], 2))
recorte("aurora_3", el=8, margen=0.95)(lambda: _cinta([(0.2, 1.0, 0.8), (0.3, 0.6, 1.0), (0.8, 0.4, 1.0)], 3))


def _orbe_degradado(c1, c2):
    luces()
    m = mat_vidrio("OrbeD", c1, borde=0.6, base=0.12, brillo_inf=1.0)
    t = m.node_tree.nodes
    # el color del borde pasa de c1 (arriba) a c2 (abajo)
    geo = t.new("ShaderNodeNewGeometry")
    sep = t.new("ShaderNodeSeparateXYZ")
    ramp = t.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (*c2, 1)
    ramp.color_ramp.elements[1].color = (*c1, 1)
    mr = t.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = -1.0
    m.node_tree.links.new(geo.outputs["Normal"], sep.inputs[0])
    m.node_tree.links.new(sep.outputs["Z"], mr.inputs["Value"])
    m.node_tree.links.new(mr.outputs["Result"], ramp.inputs[0])
    for nodo in t:
        if nodo.type == "BSDF_PRINCIPLED" and nodo.inputs["Transmission Weight"].default_value < 0.5:
            m.node_tree.links.new(ramp.outputs[0], nodo.inputs["Base Color"])
            m.node_tree.links.new(ramp.outputs[0], nodo.inputs["Emission Color"])
    esfera(r=1.0, m=m)


recorte("orbe_aurora_1", el=8)(lambda: _orbe_degradado((0.2, 1.0, 0.6), (0.6, 0.2, 1.0)))
recorte("orbe_aurora_2", el=8)(lambda: _orbe_degradado((1.0, 0.4, 0.8), (0.1, 0.7, 1.0)))
recorte("orbe_aurora_3", el=8)(lambda: _orbe_degradado((1.0, 0.85, 0.2), (1.0, 0.2, 0.6)))


# ================================================================ main
for nombre, (f, mundo, cam) in RECORTES.items():
    if SOLO and nombre not in SOLO:
        continue
    escena_nueva(mundo)
    f()
    camara_encuadre(**cam)
    renderizar(nombre)
print("LISTO", len(RECORTES))

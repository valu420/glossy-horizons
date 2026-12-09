# Aeropedia (Glossy Horizons, épica E12): versión modelada a mano por script (geometría limpia).
# El modelo de Tripo traía la textura con sombras y reflejos pintados y la malla con bultos: de cerca (la cámara lo
# ve a pocos centímetros) se veía sucio. Aquí las agarraderas se construyen con curvas y primitivas redondeadas:
# carcasa de caramelo, riel blanco con una línea de luz, palancas, cruceta, botones X / A / B / Y con sus letras,
# + / – y home. Mismas medidas y la misma jerarquía que antes, así Unity no cambia nada:
#   Aeropedia (vacío)
#     ├ TapaIzquierda  origen en x = -BORDE      ├ Vidrio    origen en el centro
#     ├ TapaDerecha    origen en x = +BORDE      └ Pantalla  origen en el centro
#
#   blender -b --factory-startup --python ArteFuente/Aeropedia/aeropedia_procedural.py -- <carpeta del proyecto> [--preview <carpeta>]
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
raiz = args[0] if len(args) > 0 else os.getcwd()
preview = args[args.index("--preview") + 1] if "--preview" in args else ""
DIR_MOD = os.path.join(raiz, "Assets/_Project/Core/Models/Aeropedia")
DIR_ART = os.path.join(raiz, "ArteFuente/Aeropedia")
os.makedirs(DIR_MOD, exist_ok=True); os.makedirs(DIR_ART, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)

BORDE = 0.2545
CENTRO_Z = 0.248
VIDRIO = dict(x=0.262, y0=-0.019, y1=0.013, z0=0.039, z1=0.458, r=0.010)
PANTALLA = dict(x=0.236, z0=0.057, z1=0.440, y=-0.0196)
ASPECTO_PANTALLA = (2 * PANTALLA["x"]) / (PANTALLA["z1"] - PANTALLA["z0"])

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


M = {
    "carcasa": material("Aeropedia_Carcasa", (0.20, 0.62, 0.86), rugosidad=0.08, transmision=0.35),
    "perla":   material("Aeropedia_Perla", (0.93, 0.95, 0.97), rugosidad=0.18),
    "lima":    material("Aeropedia_Lima", (0.50, 0.86, 0.16), rugosidad=0.12),
    "aqua":    material("Aeropedia_AquaClaro", (0.55, 0.88, 0.95), rugosidad=0.12),
}
M_VIDRIO = material("Aeropedia_Vidrio", (0.75, 0.95, 1.0), rugosidad=0.03, alfa=0.35, transmision=0.9)
M_PANTALLA = material("Aeropedia_Pantalla", (0.45, 0.97, 1.0), rugosidad=0.05, emision=(0.45, 0.97, 1.0))
col = bpy.context.collection

def origen_en(ob, punto):
    d = Vector(punto) - ob.location
    ob.data.transform(Matrix.Translation(-d))
    ob.location = Vector(punto)

def activo(ob):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)

def con_mat(ob, mat):
    ob.data.materials.clear(); ob.data.materials.append(mat); return ob

def suave(ob, angulo=40):
    for p in ob.data.polygons: p.use_smooth = True
    ob.data.set_sharp_from_angle(angle=math.radians(angulo))

def caja(nombre, x0, x1, y0, y1, z0, z1, r, mat, seg=5):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((x0 + (v.co.x + 0.5) * (x1 - x0), y0 + (v.co.y + 0.5) * (y1 - y0), z0 + (v.co.z + 0.5) * (z1 - z0)))
    me = bpy.data.meshes.new(nombre); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nombre, me); col.objects.link(ob)
    bv = ob.modifiers.new("b", 'BEVEL'); bv.width = r; bv.segments = seg; bv.limit_method = 'NONE'
    activo(ob); bpy.ops.object.modifier_apply(modifier="b")
    con_mat(ob, mat); suave(ob); return ob

def boton(nombre, x, z, radio, y_frente, alto, mat, bisel=None):
    """Cilindro con el eje en Y, su cara de arriba mira a -Y (hacia el jugador) y sobresale 'alto' del frente."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=48, radius1=radio, radius2=radio, depth=alto + 0.01)
    bm.transform(Matrix.Rotation(math.radians(90), 4, 'X'))
    bm.transform(Matrix.Translation((x, y_frente - (alto - 0.01) / 2, z)))
    me = bpy.data.meshes.new(nombre); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nombre, me); col.objects.link(ob)
    bv = ob.modifiers.new("b", 'BEVEL'); bv.width = bisel if bisel else radio * 0.35; bv.segments = 5
    activo(ob); bpy.ops.object.modifier_apply(modifier="b")
    con_mat(ob, mat); suave(ob, 50); return ob

def anillo(nombre, x, z, radio, grueso, y, mat):
    bpy.ops.mesh.primitive_torus_add(major_radius=radio, minor_radius=grueso, major_segments=64, minor_segments=16,
                                     location=(x, y, z), rotation=(math.radians(90), 0, 0))
    ob = bpy.context.active_object; ob.name = nombre
    con_mat(ob, mat); suave(ob, 60); return ob

def letra(texto, x, z, y, tam, mat):
    cu = bpy.data.curves.new("t_" + texto, 'FONT'); cu.body = texto
    cu.size = tam; cu.extrude = 0.0006; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
    ob = bpy.data.objects.new("t_" + texto, cu); col.objects.link(ob)
    ob.location = (x, y, z); ob.rotation_euler = (math.radians(90), 0, 0)
    activo(ob); bpy.ops.object.convert(target='MESH')
    con_mat(ob, mat); return ob

def silueta(lado):
    """Cuerpo de la agarradera: contorno 2D redondeado, extruido y con borde de almohada."""
    B = 0.022           # radio del borde (la curva lo agrega hacia afuera)
    pts = [(0.272, 0.463, 'VECTOR'), (0.40, 0.468, 'AUTO'), (0.462, 0.432, 'AUTO'), (0.478, 0.30, 'AUTO'),
           (0.474, 0.11, 'AUTO'), (0.44, 0.024, 'AUTO'), (0.385, 0.020, 'AUTO'), (0.33, 0.048, 'AUTO'),
           (0.272, 0.052, 'VECTOR')]
    cu = bpy.data.curves.new("silueta", 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'
    cu.extrude = 0.045; cu.bevel_depth = B; cu.bevel_resolution = 8; cu.resolution_u = 24
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(pts) - 1); sp.use_cyclic_u = True
    for bp, (x, z, h) in zip(sp.bezier_points, pts):
        bp.co = (lado * x, z, 0); bp.handle_left_type = bp.handle_right_type = h
    ob = bpy.data.objects.new("Cuerpo", cu); col.objects.link(ob)
    ob.rotation_euler = (math.radians(90), 0, 0)
    activo(ob); bpy.ops.object.convert(target='MESH')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # la cara de adelante tiene que mirar a -Y
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    con_mat(ob, M["carcasa"]); suave(ob, 35)
    return ob

def cruz(xc, zc, largo, medio, mat):
    """Cruceta de una sola pieza (contorno en cruz extruido con borde redondeado; sin caras encimadas)."""
    L, W, B = largo - 0.004, medio, 0.004
    pts = [(W, L), (W, W), (L, W), (L, -W), (W, -W), (W, -L), (-W, -L), (-W, -W), (-L, -W), (-L, W), (-W, W), (-W, L)]
    cu = bpy.data.curves.new("cruz", 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'
    cu.extrude = 0.006; cu.bevel_depth = B; cu.bevel_resolution = 4
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1); sp.use_cyclic_u = True
    for p_, (x, z) in zip(sp.points, pts): p_.co = (xc + x, zc + z, 0, 1)
    ob = bpy.data.objects.new("Cruceta", cu); col.objects.link(ob)
    ob.rotation_euler = (math.radians(90), 0, 0); ob.location = (0, Y_F - 0.004, 0)
    activo(ob); bpy.ops.object.convert(target='MESH')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    con_mat(ob, mat); suave(ob, 50); return ob

Y_F = -0.067        # cara de adelante de la carcasa (la pantalla mira a -Y)

def agarradera(nombre, lado):
    s = lado
    piezas = [silueta(lado)]
    # riel blanco junto al vidrio, con una línea de luz aqua
    piezas.append(caja("Riel", s * 0.250, s * 0.288, -0.072, 0.072, 0.030, 0.470, 0.012, M["perla"]))
    piezas.append(caja("Luz", s * 0.2655, s * 0.2725, -0.0745, -0.069, 0.10, 0.40, 0.0025, M["aqua"], 3))
    # palanca: aro blanco y botón aqua claro con la punta redondeada
    xs, zs = s * 0.378, 0.352
    piezas.append(anillo("Aro", xs, zs, 0.050, 0.009, Y_F - 0.002, M["perla"]))
    piezas.append(boton("Palanca", xs, zs, 0.038, Y_F, 0.026, M["aqua"], 0.016))
    piezas.append(anillo("Agarre", xs, zs, 0.028, 0.004, Y_F - 0.026, M["perla"]))
    if lado < 0:
        # cruceta
        xc, zc = s * 0.378, 0.195
        piezas.append(cruz(xc, zc, 0.046, 0.0125, M["perla"]))
        # home
        piezas.append(boton("Home", s * 0.318, 0.078, 0.0135, Y_F, 0.007, M["perla"], 0.004))
        piezas.append(boton("HomeLuz", s * 0.318, 0.078, 0.0065, Y_F - 0.007, 0.0015, M["aqua"], 0.0015))
    else:
        # X / A / B / Y
        xc, zc, d = s * 0.378, 0.188, 0.040
        for txt, dx, dz, m in (("X", 0, d, "carcasa"), ("A", d, 0, "lima"), ("B", 0, -d, "carcasa"), ("Y", -d, 0, "lima")):
            piezas.append(anillo("Aro" + txt, xc + dx, zc + dz, 0.0215, 0.0028, Y_F - 0.001, M["perla"]))
            piezas.append(boton("Boton" + txt, xc + dx, zc + dz, 0.0195, Y_F, 0.012, M[m], 0.006))
            piezas.append(letra(txt, xc + dx, zc + dz, Y_F - 0.0122, 0.022, M["perla"]))
        # + y –
        for txt, z in (("+", 0.110), ("-", 0.066)):
            piezas.append(boton("Boton" + txt, s * 0.318, z, 0.0135, Y_F, 0.007, M["perla"], 0.004))
        piezas.append(caja("Mas1", s * 0.318 - 0.007, s * 0.318 + 0.007, Y_F - 0.0082, Y_F - 0.0068, 0.1085, 0.1115, 0.0006, M["aqua"], 2))
        piezas.append(caja("Mas2", s * 0.318 - 0.0015, s * 0.318 + 0.0015, Y_F - 0.0082, Y_F - 0.0068, 0.103, 0.117, 0.0006, M["aqua"], 2))
        piezas.append(caja("Menos", s * 0.318 - 0.007, s * 0.318 + 0.007, Y_F - 0.0082, Y_F - 0.0068, 0.0645, 0.0675, 0.0006, M["aqua"], 2))
    # burbujas del plástico (Frutiger Aero): gotitas aqua claro sobre el frente
    rng = np.random.default_rng(7 if lado > 0 else 11)
    for i in range(9):
        bx = s * rng.uniform(0.30, 0.46); bz = rng.uniform(0.06, 0.44)
        if math.hypot(abs(bx) - 0.378, bz - 0.352) < 0.07 or math.hypot(abs(bx) - 0.378, bz - 0.19) < 0.065: continue
        if abs(bx) < 0.34 and bz < 0.13: continue
        bpy.ops.mesh.primitive_uv_sphere_add(radius=rng.uniform(0.003, 0.0055), segments=16, ring_count=8,
                                             location=(bx, Y_F + 0.0015, bz))
        b = bpy.context.active_object; con_mat(b, M["aqua"]); suave(b, 80); piezas.append(b)
    # unir todo en una pieza
    bpy.ops.object.select_all(action='DESELECT')
    for p in piezas: p.select_set(True)
    bpy.context.view_layer.objects.active = piezas[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object; ob.name = ob.data.name = nombre
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    origen_en(ob, (lado * BORDE, 0, CENTRO_Z))
    return ob

izq = agarradera("TapaIzquierda", -1)
der = agarradera("TapaDerecha", 1)
print("[Aeropedia] agarraderas modeladas", len(izq.data.polygons), len(der.data.polygons))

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

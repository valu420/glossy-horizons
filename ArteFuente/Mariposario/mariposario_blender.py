# Modelos y texturas del mariposario (Glossy Horizons). Se corre con Blender 4.5 sin ventana:
#   blender -b --python ArteFuente/Mariposario/mariposario_blender.py -- <carpeta del proyecto> [--solo fichas,deck]
# Genera en Assets/_Project/Shared/Models/Mariposario:
#   Mariposa_Cristal.fbx  : cuerpo, cabeza y 4 alas de vidrio grueso (bordes redondeados, un poco curvadas)
#   Banca_Cristal.fbx     : banca orgánica de una pieza (asiento que sube al respaldo) + base cromada
#   Jardinera_Aether.fbx  : maceta blanca tipo cápsula con aro luminoso y tierra
#   Farol_Aether.fbx      : poste blanco curvo que sostiene un orbe de vidrio
#   Placa_Info.fbx        : atril blanco inclinado con pantalla de vidrio
#   Arco_Aether.fbx       : arco blanco de pérgola con una línea de luz aqua
# y en Assets/_Project/Shared/Textures:
#   T_DeckMariposario.png (+ _N) : tablas de deck claras (gris perla / lila suave)
#   T_SueloMariposario.png       : cobertura de hojitas, musgo y florecitas
import bpy, bmesh, math, os, sys
import numpy as np

raiz = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
DIR_MOD = os.path.join(raiz, "Assets/_Project/Shared/Models/Mariposario")
DIR_TEX = os.path.join(raiz, "Assets/_Project/Shared/Textures")
os.makedirs(DIR_MOD, exist_ok=True)


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(nombre, color):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.diffuse_color = (*color, 1.0)
    return m


def objeto(nombre, bm, material=None):
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(ob)
    if material: me.materials.append(material)
    return ob


def modificar(ob, solid=0.0, bevel=0.0, sub=0, suave=True):
    if solid:
        m = ob.modifiers.new("s", "SOLIDIFY"); m.thickness = solid; m.offset = 0.0
    if bevel:
        m = ob.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = 3; m.limit_method = 'ANGLE'
    if sub:
        m = ob.modifiers.new("ss", "SUBSURF"); m.levels = sub; m.render_levels = sub
    bpy.context.view_layer.objects.active = ob
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    if suave:
        for p in ob.data.polygons: p.use_smooth = True


def exportar(nombre):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(DIR_MOD, nombre + ".fbx"), use_selection=True,
                             object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, use_mesh_modifiers=True)
    print("exportado", nombre)


# ---------- formas 2D con anillos concéntricos (buena topología para suavizar) ----------
def lamina(nombre, contorno, centro, material, curva=0.0, anillos=5):
    """contorno: lista de (x, y). Crea una lámina plana en XY hecha de anillos hacia 'centro'."""
    bm = bmesh.new()
    cx, cy = centro
    filas = []
    for k in range(anillos):
        f = 1.0 - k / anillos
        fila = []
        for (x, y) in contorno:
            px, py = cx + (x - cx) * f, cy + (y - cy) * f
            fila.append(bm.verts.new((px, py, curva * px * px)))
        filas.append(fila)
    c = bm.verts.new((cx, cy, curva * cx * cx))
    n = len(contorno)
    for k in range(anillos - 1):
        a, b = filas[k], filas[k + 1]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    ult = filas[-1]
    for i in range(n):
        bm.faces.new((ult[i], ult[(i + 1) % n], c))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return objeto(nombre, bm, material)


def elipse(cx, cy, a, b, rot, n=48, pot=2.0, apretar=None):
    pts = []
    cr, sr = math.cos(rot), math.sin(rot)
    for i in range(n):
        t = 2 * math.pi * i / n
        ct, st = math.cos(t), math.sin(t)
        x = a * math.copysign(abs(ct) ** (2 / pot), ct)
        y = b * math.copysign(abs(st) ** (2 / pot), st)
        if apretar: x, y = apretar(x, y)
        pts.append((cx + x * cr - y * sr, cy + x * sr + y * cr))
    return pts


def elipsoide(nombre, pos, esc, material, seg=24):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1.0)
    for v in bm.verts:
        v.co.x = v.co.x * esc[0] + pos[0]; v.co.y = v.co.y * esc[1] + pos[1]; v.co.z = v.co.z * esc[2] + pos[2]
    ob = objeto(nombre, bm, material)
    for p in ob.data.polygons: p.use_smooth = True
    return ob


def tubo(nombre, puntos, radio, material, radio_fin=None):
    cu = bpy.data.curves.new(nombre, 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(puntos) - 1)
    for bp, p in zip(sp.bezier_points, puntos):
        bp.co = p; bp.handle_left_type = bp.handle_right_type = 'AUTO'
    if radio_fin is not None:
        for i, bp in enumerate(sp.bezier_points):
            bp.radius = 1.0 + (radio_fin / radio - 1.0) * i / (len(puntos) - 1)
    cu.bevel_depth = radio; cu.bevel_resolution = 4; cu.use_fill_caps = True; cu.resolution_u = 16
    ob = bpy.data.objects.new(nombre, cu)
    bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.view_layer.objects.active
    ob.select_set(False)
    if material: ob.data.materials.append(material)
    for p in ob.data.polygons: p.use_smooth = True
    return ob


def torno(nombre, perfil, material, seg=48):
    """perfil: lista de (radio, altura) de abajo hacia arriba; gira alrededor de Z."""
    bm = bmesh.new()
    filas = []
    for (r, z) in perfil:
        fila = []
        for i in range(seg):
            t = 2 * math.pi * i / seg
            fila.append(bm.verts.new((r * math.cos(t), r * math.sin(t), z)))
        filas.append(fila)
    for k in range(len(filas) - 1):
        a, b = filas[k], filas[k + 1]
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = objeto(nombre, bm, material)
    for p in ob.data.polygons: p.use_smooth = True
    return ob


def caja_redonda(nombre, centro, tam, material, bevel=0.03):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = v.co.x * tam[0] + centro[0]; v.co.y = v.co.y * tam[1] + centro[1]; v.co.z = v.co.z * tam[2] + centro[2]
    ob = objeto(nombre, bm, material)
    modificar(ob, bevel=bevel, sub=1)
    return ob


# ======================= MARIPOSA =======================
def mariposa():
    limpiar()
    vidrio = mat("Vidrio", (0.2, 0.45, 1.0))
    # Ala superior: grande y redondeada, hacia arriba/adelante (Y = adelante, X = hacia afuera)
    sup = elipse(0.19, 0.10, 0.18, 0.15, math.radians(38), n=56, pot=2.3)
    inf = elipse(0.13, -0.08, 0.12, 0.105, math.radians(-35), n=48, pot=2.1)
    for lado, s in (("L", -1), ("R", 1)):
        for nombre, cont, c in (("Ala_Sup_", sup, (0.17, 0.09)), ("Ala_Inf_", inf, (0.12, -0.07))):
            pts = [(s * x, y) for (x, y) in cont]
            if s < 0: pts.reverse()
            ob = lamina(nombre + lado, pts, (s * c[0], c[1]), vidrio, curva=0.35)
            modificar(ob, solid=0.022, sub=2)
    # cuerpo: tórax + abdomen, cabeza aparte
    t = elipsoide("Torax", (0, 0.015, 0), (0.032, 0.05, 0.034), vidrio)
    a = elipsoide("Abdomen", (0, -0.085, -0.004), (0.026, 0.085, 0.026), vidrio)
    bpy.ops.object.select_all(action='DESELECT')
    t.select_set(True); a.select_set(True); bpy.context.view_layer.objects.active = t
    bpy.ops.object.join(); t.name = "Cuerpo"
    cab = elipsoide("Cabeza", (0, 0.078, 0.008), (0.028, 0.026, 0.026), vidrio)
    for s in (-1, 1):
        an = tubo("Antena", [(s * 0.01, 0.09, 0.02), (s * 0.035, 0.14, 0.06), (s * 0.06, 0.17, 0.085)], 0.0035, vidrio)
        punta = elipsoide("Punta", (s * 0.06, 0.17, 0.085), (0.008, 0.008, 0.008), vidrio, seg=12)
        bpy.ops.object.select_all(action='DESELECT')
        for o in (cab, an, punta): o.select_set(True)
        bpy.context.view_layer.objects.active = cab
        bpy.ops.object.join()
    cab.name = "Cabeza"
    exportar("Mariposa_Cristal")


# ======================= BANCA =======================
def banca():
    limpiar()
    cristal = mat("Cristal", (0.6, 1.0, 0.25))
    cromo = mat("Cromo", (0.9, 0.9, 0.95))
    # perfil lateral (Y = adelante, Z = arriba): asiento que se curva hacia el respaldo
    perfil = [(0.36, 0.44), (0.30, 0.47), (0.10, 0.47), (-0.12, 0.46), (-0.24, 0.50), (-0.31, 0.62), (-0.35, 0.80), (-0.37, 0.98), (-0.36, 1.06)]
    L, N = 2.3, 40
    bm = bmesh.new()
    filas = []
    for i in range(N + 1):
        x = -L / 2 + L * i / N
        # los extremos se redondean (el respaldo baja un poco en las puntas)
        f = 1.0 - (abs(x) / (L / 2)) ** 6
        fila = []
        for (y, z) in perfil:
            zz = 0.44 + (z - 0.44) * (0.75 + 0.25 * f)
            fila.append(bm.verts.new((x, y, zz)))
        filas.append(fila)
    for i in range(N):
        a, b = filas[i], filas[i + 1]
        for k in range(len(perfil) - 1):
            bm.faces.new((a[k], b[k], b[k + 1], a[k + 1]))
    ob = objeto("Asiento", bm, cristal)
    modificar(ob, solid=0.07, bevel=0.02, sub=2)
    # base: dos patines cromados en arco
    for s in (-1, 1):
        x = s * 0.85
        tubo("Base", [(x, 0.30, 0.0), (x, 0.24, 0.30), (x, 0.0, 0.42), (x, -0.22, 0.30), (x, -0.28, 0.0)], 0.03, cromo)
        tubo("Base", [(x, 0.30, 0.0), (x, -0.28, 0.0)], 0.03, cromo)
    bpy.ops.object.select_all(action='DESELECT')
    bases = [o for o in bpy.data.objects if o.name.startswith("Base")]
    for o in bases: o.select_set(True)
    bpy.context.view_layer.objects.active = bases[0]
    bpy.ops.object.join(); bases[0].name = "Base"
    exportar("Banca_Cristal")


# ======================= JARDINERA =======================
def jardinera():
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); aro = mat("Aro", (0.3, 1, 0.95)); tierra = mat("Tierra", (0.25, 0.18, 0.12))
    perfil = [(0.0, 0.0), (0.42, 0.0), (0.58, 0.05), (0.66, 0.18), (0.68, 0.34), (0.66, 0.46), (0.70, 0.50), (0.72, 0.53),
              (0.68, 0.55), (0.62, 0.52)]
    ob = torno("Maceta", perfil, blanco, seg=64)
    modificar(ob, sub=1)
    torno("Aro", [(0.69, 0.20), (0.70, 0.22), (0.70, 0.26), (0.69, 0.28)], aro, seg=64)
    torno("Tierra", [(0.0, 0.47), (0.62, 0.47)], tierra, seg=48)
    exportar("Jardinera_Aether")


# ======================= FAROL =======================
def farol():
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); vidrio = mat("Vidrio", (0.6, 1, 0.95)); cromo = mat("Cromo", (0.9, 0.9, 0.95))
    torno("Base", [(0.0, 0.0), (0.16, 0.0), (0.17, 0.03), (0.12, 0.06), (0.05, 0.09)], cromo, seg=32)
    tubo("Poste", [(0, 0, 0.05), (0, 0, 1.4), (0.05, 0, 2.1), (0.3, 0, 2.45), (0.55, 0, 2.4)], 0.045, blanco, radio_fin=0.025)
    torno("Capuchon", [(0.0, 2.42), (0.12, 2.40), (0.16, 2.34), (0.0, 2.36)], blanco, seg=32).location = (0.55, 0, -0.02)
    elipsoide("Orbe", (0.55, 0, 2.18), (0.16, 0.16, 0.16), vidrio, seg=32)
    exportar("Farol_Aether")


# ======================= PLACA =======================
def placa():
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); vidrio = mat("Pantalla", (0.4, 0.9, 1))
    tubo("Pie", [(0, 0, 0), (0, -0.04, 0.5), (0, 0, 0.85)], 0.05, blanco, radio_fin=0.035)
    torno("Base", [(0.0, 0.0), (0.2, 0.0), (0.21, 0.025), (0.0, 0.05)], blanco, seg=32)
    marco = caja_redonda("Marco", (0, 0, 0), (0.62, 0.05, 0.42), blanco, bevel=0.02)
    pant = caja_redonda("Pantalla", (0, -0.03, 0), (0.54, 0.02, 0.34), vidrio, bevel=0.008)
    for o in (marco, pant):
        o.location = (0, 0.02, 0.95)
        o.rotation_euler = (math.radians(-55), 0, 0)
    exportar("Placa_Info")


# ======================= TEXTURAS =======================
def guardar_png(ruta, rgb):
    h, w, _ = rgb.shape
    img = bpy.data.images.new("tmp", w, h, alpha=True)
    px = np.ones((h, w, 4), np.float32)
    px[:, :, :3] = np.clip(rgb, 0, 1)
    img.pixels.foreach_set(px[::-1].ravel())
    img.filepath_raw = ruta; img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    print("textura", ruta)


def ruido(n, escala, sem):
    r = np.random.default_rng(sem)
    g = r.random((escala, escala))
    # interpolación bilineal periódica (se repite sin cortes)
    x = np.linspace(0, escala, n, endpoint=False)
    i0 = np.floor(x).astype(int); f = x - i0; i1 = (i0 + 1) % escala
    f = f * f * (3 - 2 * f)
    a = g[i0][:, i0] * (1 - f)[None, :] + g[i0][:, i1] * f[None, :]
    b = g[i1][:, i0] * (1 - f)[None, :] + g[i1][:, i1] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


def deck():
    n = 1024
    tablas = 8                      # tablas a lo largo de V (cada una ~0.2 m si la textura mide 1.6 m)
    y = np.arange(n)[:, None].repeat(n, 1); x = np.arange(n)[None, :].repeat(n, 0)
    alto = n // tablas
    idx = y // alto; v = (y % alto) / alto
    r = np.random.default_rng(3)
    tonos = r.uniform(-0.05, 0.05, tablas)
    base = np.array([0.78, 0.75, 0.81])          # gris perla con un toque lila (deck compuesto)
    # vetas: líneas paralelas a la tabla que ondulan muy despacio a lo largo
    lento = ruido(n, 3, 1)[:, :]
    lento = np.roll(lento, 0, 0)
    fase = (y % alto) + lento * 40 + idx[:, :] * 13
    vetas = (np.sin(fase * 2 * math.pi / 11.0) * 0.5 + np.sin(fase * 2 * math.pi / 4.3) * 0.25) * 0.018
    fibra = (r.random((n, 1)) - 0.5) * 0.03 + (r.random((n, n)) - 0.5) * 0.015
    # cada tabla tiene una junta transversal en un lugar distinto (tablas escalonadas)
    corte = r.uniform(0, n, tablas).astype(int)
    dxc = np.abs(((x - corte[idx]) + n // 2) % n - n // 2)
    junta = np.clip(dxc / 3.0, 0, 1)
    tono2 = np.where(((x - corte[idx]) % n) < n // 2, 0.0, r.uniform(-0.03, 0.03))
    col = base[None, None, :] + (tonos[idx] + tono2 + vetas + fibra)[:, :, None]
    # junta oscura entre tablas y bordes redondeados (más claros arriba)
    borde = np.clip(np.minimum(v, 1 - v) * alto / 6.0, 0, 1) * junta
    col *= (0.55 + 0.45 * borde)[:, :, None]
    col += (0.04 * (1 - v))[:, :, None]
    guardar_png(os.path.join(DIR_TEX, "T_DeckMariposario.png"), col)
    # normal: a partir de la altura (tablas redondeadas + vetas suaves)
    h = borde * 1.0 + vetas * 2
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 2.0; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 2.0
    nz = np.ones_like(h); l = np.sqrt(dx * dx + dy * dy + 1)
    nm = np.stack([(-dx / l) * 0.5 + 0.5, (dy / l) * 0.5 + 0.5, (nz / l) * 0.5 + 0.5], 2)
    guardar_png(os.path.join(DIR_TEX, "T_DeckMariposario_N.png"), nm)


def suelo():
    n = 1024
    r = np.random.default_rng(11)
    base = ruido(n, 8, 21) * 0.5 + ruido(n, 32, 22) * 0.5
    col = np.zeros((n, n, 3))
    col[:] = np.array([0.10, 0.26, 0.08])
    col += (base[:, :, None] - 0.5) * np.array([0.08, 0.14, 0.05])
    yy, xx = np.mgrid[0:n, 0:n]
    verdes = np.array([[0.18, 0.48, 0.12], [0.26, 0.60, 0.16], [0.36, 0.70, 0.20], [0.14, 0.40, 0.14], [0.45, 0.78, 0.25], [0.20, 0.55, 0.30]])
    # muchas hojitas (elipses con sombra) dibujadas con repetición en los bordes
    for i in range(5200):
        cx, cy = r.uniform(0, n), r.uniform(0, n)
        L = r.uniform(7, 20); W = L * r.uniform(0.35, 0.6); ang = r.uniform(0, math.pi)
        c = verdes[r.integers(len(verdes))] * r.uniform(0.8, 1.15)
        x0, x1 = int(cx - L - 1), int(cx + L + 2); y0, y1 = int(cy - L - 1), int(cy + L + 2)
        sx = np.arange(x0, x1); sy = np.arange(y0, y1)
        X, Y = np.meshgrid(sx, sy)
        dx, dy = X - cx, Y - cy
        u = dx * math.cos(ang) + dy * math.sin(ang); w = -dx * math.sin(ang) + dy * math.cos(ang)
        d = (u / L) ** 2 + (w / W) ** 2
        m = d < 1
        if not m.any(): continue
        sombra = 0.75 + 0.35 * (1 - d) + 0.12 * (u / L)
        nervio = np.where(np.abs(w) < 0.8, 1.12, 1.0)
        X %= n; Y %= n
        col[Y[m], X[m]] = (c[None, :] * (sombra * nervio)[m][:, None])
    # florecitas (blancas, rosas, amarillas, lila)
    flores = np.array([[1, 1, 0.97], [1, 0.55, 0.75], [1, 0.88, 0.3], [0.75, 0.6, 1], [1, 0.35, 0.35]])
    for i in range(260):
        cx, cy = r.uniform(0, n), r.uniform(0, n); c = flores[r.integers(len(flores))]
        for k in range(5):
            a = k * 2 * math.pi / 5
            px, py = cx + math.cos(a) * 3.2, cy + math.sin(a) * 3.2
            X, Y = np.meshgrid(np.arange(int(px) - 4, int(px) + 5), np.arange(int(py) - 4, int(py) + 5))
            m = (X - px) ** 2 + (Y - py) ** 2 < 7
            col[Y[m] % n, X[m] % n] = c
        X, Y = np.meshgrid(np.arange(int(cx) - 3, int(cx) + 4), np.arange(int(cy) - 3, int(cy) + 4))
        m = (X - cx) ** 2 + (Y - cy) ** 2 < 4
        col[Y[m] % n, X[m] % n] = (1, 0.85, 0.2)
    guardar_png(os.path.join(DIR_TEX, "T_SueloMariposario.png"), col)


# ======================= ARCO =======================
def arco():
    """Arco blanco de pérgola (3 m de ancho, 3.4 m de alto) con una línea de luz aqua por dentro; en el plano XZ."""
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); luz = mat("Luz", (0.3, 1, 0.95))
    pts = [(1.5, 0, 0.0)] + [(1.5 * math.cos(math.pi * i / 12), 0, 1.9 + 1.5 * math.sin(math.pi * i / 12)) for i in range(13)] + [(-1.5, 0, 0.0)]
    pts_luz = [(1.38 * math.cos(math.pi * i / 12), 0, 1.9 + 1.38 * math.sin(math.pi * i / 12)) for i in range(13)]
    tubo("Arco", pts, 0.075, blanco)
    tubo("Luz", pts_luz, 0.025, luz)
    for s in (-1, 1):
        torno("Pie", [(0.0, 0.0), (0.16, 0.0), (0.16, 0.05), (0.09, 0.12)], blanco, seg=32).location = (s * 1.5, 0, 0)
    exportar("Arco_Aether")


def fondo_agua():
    """Fondo del estanque visto a través del agua: piedritas redondeadas claras sobre turquesa."""
    n = 1024
    r = np.random.default_rng(31)
    col = np.zeros((n, n, 3))
    col[:] = np.array([0.18, 0.62, 0.70])
    col += (ruido(n, 6, 41)[:, :, None] - 0.5) * np.array([0.06, 0.12, 0.12])
    tonos = np.array([[0.93, 0.95, 0.92], [0.80, 0.90, 0.88], [0.70, 0.86, 0.90], [0.88, 0.84, 0.76], [0.60, 0.80, 0.82], [0.98, 0.98, 1.0]])
    for i in range(1500):
        cx, cy = r.uniform(0, n), r.uniform(0, n)
        a = r.uniform(9, 26); b = a * r.uniform(0.6, 0.95); ang = r.uniform(0, math.pi)
        c = tonos[r.integers(len(tonos))] * r.uniform(0.85, 1.05)
        x0, y0 = int(cx - a - 2), int(cy - a - 2)
        X, Y = np.meshgrid(np.arange(x0, x0 + int(2 * a) + 5), np.arange(y0, y0 + int(2 * a) + 5))
        dx, dy = X - cx, Y - cy
        u = dx * math.cos(ang) + dy * math.sin(ang); w = -dx * math.sin(ang) + dy * math.cos(ang)
        d = (u / a) ** 2 + (w / b) ** 2
        m = d < 1
        luz = 0.78 + 0.3 * np.sqrt(np.clip(1 - d, 0, 1)) - 0.12 * (u / a + w / b) * 0.5
        X %= n; Y %= n
        col[Y[m], X[m]] = c[None, :] * luz[m][:, None]
    guardar_png(os.path.join(DIR_TEX, "T_FondoEstanque.png"), col)


# ======================= NENÚFAR Y LOTO =======================
def nenufar():
    """Hoja de nenúfar: disco con la muesca típica, borde apenas levantado y ondulado. UV plana (vista de arriba)."""
    limpiar()
    hoja = mat("Hoja", (0.2, 0.55, 0.15))
    bm = bmesh.new()
    R, anillos, seg = 0.5, 8, 72
    muesca = math.radians(22)
    filas = []
    for k in range(1, anillos + 1):
        r = R * k / anillos
        fila = []
        for i in range(seg + 1):
            a = muesca / 2 + (2 * math.pi - muesca) * i / seg
            borde = (k / anillos) ** 3
            z = 0.025 * borde + 0.008 * math.sin(a * 7) * borde - 0.01 * (1 - k / anillos)
            x, y = r * math.cos(a), r * math.sin(a)
            v = bm.verts.new((x, y, z)); fila.append(v)
        filas.append(fila)
    c = bm.verts.new((0, 0, -0.012))
    for i in range(seg):
        bm.faces.new((c, filas[0][i], filas[0][i + 1]))
    for k in range(anillos - 1):
        a, b = filas[k], filas[k + 1]
        for i in range(seg):
            bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.new()
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = (l.vert.co.x / (2 * R) + 0.5, l.vert.co.y / (2 * R) + 0.5)
    ob = objeto("Hoja", bm, hoja)
    modificar(ob, solid=0.012)
    exportar("Nenufar")


def petalo(bm, uv, largo, ancho, copa, giro_z, inclinacion, z0, radio0):
    """Pétalo de loto: punta afinada y cóncavo (como una cuchara). V de la UV va de la base (0) a la punta (1)."""
    nu, nv = 6, 10
    filas = []
    for j in range(nv + 1):
        t = j / nv
        w = ancho * math.sin(math.pi * min(t * 0.9 + 0.06, 1.0)) ** 0.55 * (1 - t ** 5 * 0.7)
        fila = []
        for i in range(nu + 1):
            s = i / nu * 2 - 1
            # forma local: X a lo ancho, Y a lo largo, Z cóncavo
            px, py, pz = s * w, t * largo, copa * (s * s) * w + 0.04 * largo * t * t
            # inclinar hacia afuera y girar alrededor del centro
            ci, si = math.cos(inclinacion), math.sin(inclinacion)
            y2 = py * si - pz * ci; z2 = py * ci + pz * si
            y2 += radio0
            cg, sg = math.cos(giro_z), math.sin(giro_z)
            x3, y3 = px * cg - y2 * sg, px * sg + y2 * cg
            v = bm.verts.new((x3, y3, z2 + z0))
            fila.append((v, (i / nu, t)))
        filas.append(fila)
    for j in range(nv):
        for i in range(nu):
            q = (filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i])
            f = bm.faces.new([p[0] for p in q])
            for l, p in zip(f.loops, q): l[uv].uv = p[1]


def loto():
    limpiar()
    pet = mat("Petalo", (1, 0.6, 0.8)); centro = mat("Centro", (1, 0.85, 0.2))
    bm = bmesh.new(); uv = bm.loops.layers.uv.new()
    for (n, largo, ancho, copa, incl, z0, r0, desfase) in (
            (9, 0.20, 0.075, 0.5, math.radians(68), 0.00, 0.03, 0.0),
            (8, 0.18, 0.07, 0.6, math.radians(45), 0.015, 0.025, 0.5),
            (6, 0.15, 0.06, 0.7, math.radians(22), 0.03, 0.02, 0.0)):
        for i in range(n):
            petalo(bm, uv, largo, ancho, copa, 2 * math.pi * (i + desfase) / n, incl, z0, r0)
    ob = objeto("Petalos", bm, pet)
    modificar(ob, solid=0.006, sub=1)
    # centro: receptáculo amarillo con estambres
    torno("Centro", [(0.0, 0.035), (0.045, 0.035), (0.05, 0.06), (0.04, 0.075), (0.0, 0.078)], centro, seg=24)
    est = []
    for i in range(18):
        a = 2 * math.pi * i / 18
        est.append(tubo("Estambre", [(0.03 * math.cos(a), 0.03 * math.sin(a), 0.05), (0.055 * math.cos(a), 0.055 * math.sin(a), 0.095)], 0.004, centro))
    bpy.ops.object.select_all(action='DESELECT')
    c = bpy.data.objects["Centro"]
    for o in est + [c]: o.select_set(True)
    bpy.context.view_layer.objects.active = c
    bpy.ops.object.join()
    exportar("Flor_Loto")


def textura_nenufar():
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    x = (xx + 0.5) / n * 2 - 1; y = 1 - (yy + 0.5) / n * 2       # y hacia arriba (como la UV)
    r = np.sqrt(x * x + y * y); a = np.arctan2(y, x)
    base = np.array([0.16, 0.48, 0.12]) * (0.85 + 0.25 * r)[:, :, None]
    base += np.array([0.10, 0.12, 0.02]) * ((ruido(n, 10, 61) - 0.5) * 0.8)[:, :, None]
    # nervaduras: radiales desde el centro y que se ramifican
    rad = np.abs(np.sin(a * 13)) ** 40 + np.abs(np.sin(a * 26 + 0.4)) ** 60 * (r > 0.45)
    curvas = np.abs(np.sin(r * 22 + np.sin(a * 13) * 1.5)) ** 30 * 0.25
    nerv = np.clip(rad * 0.6 + curvas, 0, 1) * (r > 0.05)
    col = base * (1 + nerv[:, :, None] * 0.18) + np.array([0.03, 0.05, 0.0]) * nerv[:, :, None]
    # borde un poco rojizo/oscuro como las hojas reales
    borde = np.clip((r - 0.88) / 0.1, 0, 1)
    col = col * (1 - borde[:, :, None] * 0.35) + np.array([0.25, 0.12, 0.08]) * borde[:, :, None] * 0.35
    guardar_png(os.path.join(DIR_TEX, "T_Nenufar.png"), col)
    # pétalo: base blanca -> rosa en la punta, con vetas finas a lo largo
    h, w = 256, 64
    v = np.linspace(0, 1, h)[::-1][:, None].repeat(w, 1); u = np.linspace(0, 1, w)[None, :].repeat(h, 0)
    rosa = np.array([0.98, 0.42, 0.66]); blanco = np.array([1.0, 0.96, 0.97])
    t = np.clip((v - 0.25) / 0.75, 0, 1) ** 1.4
    col = blanco * (1 - t[:, :, None]) + rosa * t[:, :, None]
    vetas = 1 - 0.07 * np.abs(np.sin(u * math.pi * 9)) ** 8
    col *= vetas[:, :, None]
    col[:, :, :] *= (0.9 + 0.1 * (1 - np.abs(u - 0.5) * 2))[:, :, None]
    guardar_png(os.path.join(DIR_TEX, "T_PetaloLoto.png"), col)


# ======================= ESPECIES PARA EL MINIJUEGO =======================
def catmull(ctrl, n_por_tramo=8):
    """Curva cerrada suave que pasa por los puntos de control (Catmull-Rom)."""
    pts = []
    m = len(ctrl)
    for i in range(m):
        p0, p1, p2, p3 = ctrl[(i - 1) % m], ctrl[i], ctrl[(i + 1) % m], ctrl[(i + 2) % m]
        for k in range(n_por_tramo):
            t = k / n_por_tramo; t2, t3 = t * t, t * t * t
            pts.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2
                                     + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    return pts


def ala(nombre, contorno, material, alto_fn, anillos=8):
    """Ala con anillos concéntricos hacia su centro; alto_fn(x, y, f) da la altura (f = 1 en el borde, 0 en el centro)."""
    bm = bmesh.new()
    cx = sum(p[0] for p in contorno) / len(contorno); cy = sum(p[1] for p in contorno) / len(contorno)
    filas = []
    for k in range(anillos):
        f = 1.0 - k / anillos
        fila = []
        for (x, y) in contorno:
            px, py = cx + (x - cx) * f, cy + (y - cy) * f
            fila.append(bm.verts.new((px, py, alto_fn(px, py, f))))
        filas.append(fila)
    c = bm.verts.new((cx, cy, alto_fn(cx, cy, 0.0)))
    n = len(contorno)
    for k in range(anillos - 1):
        a, b = filas[k], filas[k + 1]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    for i in range(n):
        bm.faces.new((filas[-1][i], filas[-1][(i + 1) % n], c))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.z < 0:
            bmesh.ops.reverse_faces(bm, faces=list(bm.faces)); break
    return objeto(nombre, bm, material)


def cuerpo_mariposa(material, largo=1.0):
    t = elipsoide("Torax", (0, 0.015, 0), (0.03, 0.05, 0.032), material)
    a = elipsoide("Abdomen", (0, -0.085 * largo, -0.004), (0.024, 0.085 * largo, 0.024), material)
    bpy.ops.object.select_all(action='DESELECT')
    t.select_set(True); a.select_set(True); bpy.context.view_layer.objects.active = t
    bpy.ops.object.join(); t.name = "Cuerpo"
    return t


def cabeza_mariposa(material, antenas):
    cab = elipsoide("Cabeza", (0, 0.078, 0.008), (0.026, 0.025, 0.025), material)
    partes = [cab]
    for s in (-1, 1):
        pts = [(s * x, y, z) for (x, y, z) in antenas]
        partes.append(tubo("Antena", pts, 0.0045, material))
    bpy.ops.object.select_all(action='DESELECT')
    for o in partes: o.select_set(True)
    bpy.context.view_layer.objects.active = cab
    bpy.ops.object.join(); cab.name = "Cabeza"
    return cab


def espejo(pts):
    return [(-x, y) for (x, y) in reversed(pts)]


def mariposa_prisma():
    """Prisma: alas facetadas (polígonos de pocas caras, sin suavizar) de cuatro colores distintos, como vidrio tallado."""
    limpiar()
    sup = [(0.03, 0.02), (0.12, 0.05), (0.21, 0.13), (0.29, 0.27), (0.27, 0.36), (0.19, 0.35), (0.11, 0.25), (0.04, 0.1)]
    inf = [(0.03, -0.01), (0.11, -0.03), (0.17, -0.1), (0.15, -0.2), (0.09, -0.21), (0.04, -0.12)]
    def alto(x, y, f): return 0.035 * (1 - f) ** 0.7 + 0.25 * x * x
    for nombre, cont, color in (("Ala_Sup_R", sup, (1, 0.35, 0.15)), ("Ala_Inf_R", inf, (1, 0.8, 0.1)),
                                ("Ala_Sup_L", espejo(sup), (0.1, 0.6, 0.95)), ("Ala_Inf_L", espejo(inf), (0.45, 0.9, 0.15))):
        ob = ala(nombre, cont, mat(nombre, color), alto, anillos=3)
        modificar(ob, solid=0.025, bevel=0.005, suave=False)
    vidrio = mat("Cuerpo", (0.25, 0.4, 1))
    cuerpo_mariposa(vidrio, 1.15); cabeza_mariposa(vidrio, [(0.01, 0.09, 0.02), (0.035, 0.15, 0.06), (0.055, 0.19, 0.08)])
    for o in bpy.data.objects:
        if o.type == 'MESH' and not o.name.startswith("Ala"):
            for p in o.data.polygons: p.use_smooth = False
    exportar("Mariposa_Prisma")


def mariposa_mensajera():
    """Mensajera: cromo verde líquido; alas redondeadas e infladas con un borde grueso levantado y la superficie ondulada."""
    limpiar()
    sup = catmull([(0.03, 0.02), (0.15, 0.05), (0.27, 0.14), (0.32, 0.25), (0.27, 0.31), (0.17, 0.26), (0.07, 0.14), (0.03, 0.07)])
    inf = catmull([(0.03, -0.01), (0.13, -0.03), (0.2, -0.1), (0.18, -0.19), (0.1, -0.2), (0.04, -0.1)])
    def alto(x, y, f):
        inflado = 0.03 * math.sqrt(max(0.0, 1 - f * f))
        borde = 0.018 * math.exp(-((f - 0.93) / 0.05) ** 2)
        liquido = 0.006 * math.sin(x * 45 + y * 20) * math.sin(y * 38 - x * 12) * (1 - f)
        return inflado + borde + liquido + 0.2 * x * x
    cromo = mat("Cromo_Verde", (0.35, 0.85, 0.1))
    for nombre, cont in (("Ala_Sup_R", sup), ("Ala_Inf_R", inf), ("Ala_Sup_L", espejo(sup)), ("Ala_Inf_L", espejo(inf))):
        ob = ala(nombre, cont, cromo, alto, anillos=14)
        modificar(ob, solid=0.012, sub=1)
    cuerpo_mariposa(cromo); cabeza_mariposa(cromo, [(0.01, 0.09, 0.02), (0.03, 0.14, 0.05), (0.05, 0.17, 0.07)])
    exportar("Mariposa_Mensajera")


def mariposa_cuarzo():
    """Cuarzo Rosa: gelatina rosa brillante; alas altas y redondeadas arriba, onduladas y en punta abajo, con nervaduras
    en relieve, y antenas largas que terminan en gancho."""
    limpiar()
    sup = catmull([(0.03, 0.0), (0.1, 0.06), (0.2, 0.2), (0.26, 0.34), (0.22, 0.41), (0.14, 0.35), (0.06, 0.19), (0.03, 0.06)])
    inf = catmull([(0.03, -0.02), (0.14, -0.02), (0.27, -0.07), (0.31, -0.12), (0.2, -0.14), (0.14, -0.2), (0.08, -0.17), (0.04, -0.09)])
    def alto(x, y, f):
        inflado = 0.03 * math.sqrt(max(0.0, 1 - f * f))
        ang = math.atan2(y, abs(x) - 0.02)
        vena = 0.007 * max(0.0, math.cos(ang * 7)) ** 8 * min(1.0, f * 3) * (1 - f * 0.6)
        return inflado + vena + 0.18 * x * x
    rosa = mat("Rosa", (1, 0.35, 0.6))
    for nombre, cont in (("Ala_Sup_R", sup), ("Ala_Inf_R", inf), ("Ala_Sup_L", espejo(sup)), ("Ala_Inf_L", espejo(inf))):
        ob = ala(nombre, cont, rosa, alto, anillos=16)
        modificar(ob, solid=0.016, sub=1)
    cuerpo_mariposa(rosa, 0.8)
    cabeza_mariposa(rosa, [(0.01, 0.09, 0.02), (0.035, 0.2, 0.07), (0.06, 0.32, 0.11), (0.1, 0.37, 0.12), (0.125, 0.33, 0.11), (0.11, 0.3, 0.1)])
    exportar("Mariposa_CuarzoRosa")


def placa_grande():
    """Placa informativa grande (pantalla 16:10 de 1.8 x 1.13 m), misma forma que la chica: pie blanco curvo, marco
    redondeado inclinado hacia atrás, pantalla de vidrio y filo de luz aqua."""
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); vidrio = mat("Pantalla", (0.4, 0.9, 1)); luz = mat("Luz", (0.3, 1, 0.95))
    torno("Base", [(0.0, 0.0), (0.45, 0.0), (0.47, 0.04), (0.3, 0.09), (0.0, 0.1)], blanco, seg=48)
    tubo("Pie", [(0, 0, 0.05), (0, -0.07, 0.6), (0, 0.02, 1.0), (0, 0.05, 1.12)], 0.09, blanco, radio_fin=0.06)
    marco = caja_redonda("Marco", (0, 0, 0), (1.98, 0.09, 1.3), blanco, bevel=0.04)
    pant = caja_redonda("Pantalla", (0, -0.05, 0), (1.8, 0.02, 1.125), vidrio, bevel=0.006)
    pts = []
    for i in range(49):
        a = 2 * math.pi * i / 48
        cx, cz = math.cos(a), math.sin(a)
        pts.append((math.copysign(abs(cx) ** 0.2, cx) * 0.95, -0.052, math.copysign(abs(cz) ** 0.2, cz) * 0.615))
    filo = tubo("Luz", pts, 0.012, luz)
    for o in (marco, pant, filo):
        o.location = (0, 0.05, 1.5)
        o.rotation_euler = (math.radians(-20), 0, 0)
    exportar("Placa_Info_Grande")


# ======================= FLORES DEL MARIPOSARIO (néctar, brillantes) =======================
# Cada flor: "Tallo", hojas "Hoja*", corola "Petalo" (y "Petalo2" en el racimo), "Centro" y un vacío "Posadero"
# justo encima de la corola, donde se posan las mariposas. En Unity se colorean (materiales por nombre).
def tallo_y_hojas(alto, curva, hojas):
    verde = mat("Tallo", (0.25, 0.55, 0.15)); mh = mat("Hoja", (0.2, 0.6, 0.15))
    tope = (curva, 0.0, alto)
    tubo("Tallo", [(0, 0, 0), (curva * 0.2, 0, alto * 0.45), tope], 0.02, verde, radio_fin=0.013)
    for i, (h, largo, ancho, giro) in enumerate(hojas):
        largo, ancho = largo * 1.7, ancho * 1.8
        cont = catmull([(0, 0), (ancho * 0.5, largo * 0.28), (ancho * 0.38, largo * 0.72), (0, largo), (-ancho * 0.38, largo * 0.72), (-ancho * 0.5, largo * 0.28)], 6)
        ob = ala("Hoja_%d" % i, cont, mh, lambda x, y, f: 0.9 * abs(x) * abs(x) * 6 + 0.04 * y * y * 4, anillos=5)
        modificar(ob, solid=0.004, sub=1)
        ob.rotation_euler = (math.radians(-62), 0, math.radians(giro))
        ob.location = (curva * 0.2 * h / 0.45, 0, alto * h)
    return tope


def corola(nombre, material, capas, z0=0.0):
    """capas: lista de (n, largo, ancho, copa, inclinación°, radio0, desfase)."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new()
    for (n, largo, ancho, copa, incl, r0, desfase) in capas:
        for i in range(n):
            petalo(bm, uv, largo, ancho, copa, 2 * math.pi * (i + desfase) / n, math.radians(incl), z0, r0)
    ob = objeto(nombre, bm, material)
    modificar(ob, solid=0.003, sub=1)
    return ob


def posadero(pos):
    e = bpy.data.objects.new("Posadero", None); bpy.context.collection.objects.link(e)
    e.location = pos
    return e


def colocar_flor(obs, tope, inclinar, k=2.3):
    for o in obs:
        o.rotation_euler = (0, math.radians(inclinar), 0); o.scale = (k, k, k)
        o.location = tope


def flor_hibisco():
    limpiar()
    pet = mat("Petalo", (1, 0.3, 0.5)); cen = mat("Centro", (1, 0.85, 0.2))
    tope = tallo_y_hojas(0.85, 0.06, [(0.3, 0.16, 0.08, 0), (0.5, 0.18, 0.09, 140), (0.68, 0.14, 0.07, 260)])
    c = corola("Petalo", pet, [(5, 0.13, 0.095, 0.25, 62, 0.008, 0.0)])
    est = tubo("Centro", [(0, 0, 0), (0.01, 0, 0.07), (0.02, 0, 0.13)], 0.006, cen)
    pol = elipsoide("Polen", (0.02, 0, 0.135), (0.014, 0.014, 0.014), cen, seg=12)
    bpy.ops.object.select_all(action='DESELECT'); est.select_set(True); pol.select_set(True)
    bpy.context.view_layer.objects.active = est; bpy.ops.object.join(); est.name = "Centro"
    colocar_flor([c, est], tope, 22)
    posadero((tope[0] + 0.07, 0, tope[2] + 0.2))
    exportar("Flor_Hibisco")


def flor_tulipan():
    limpiar()
    pet = mat("Petalo", (1, 0.35, 0.2))
    tope = tallo_y_hojas(0.55, 0.02, [(0.08, 0.26, 0.07, 30), (0.12, 0.22, 0.06, 210)])
    c = corola("Petalo", pet, [(3, 0.1, 0.06, 1.1, 14, 0.012, 0.0), (3, 0.1, 0.06, 1.1, 10, 0.008, 0.5)])
    colocar_flor([c], tope, 4)
    posadero((tope[0], 0, tope[2] + 0.25))
    exportar("Flor_Tulipan")


def flor_racimo():
    """Racimo tipo lantana: una cúpula de florecitas de cinco pétalos, de dos colores (afuera y adentro)."""
    limpiar()
    p1 = mat("Petalo", (1, 0.55, 0.1)); p2 = mat("Petalo2", (1, 0.9, 0.2)); cen = mat("Centro", (0.95, 0.85, 0.3))
    tope = tallo_y_hojas(0.6, 0.03, [(0.35, 0.12, 0.07, 10), (0.35, 0.12, 0.07, 190), (0.6, 0.1, 0.06, 100)])
    import mathutils
    obs = []
    for nombre, material, anillos in (("Petalo", p1, [(0.55, 11), (0.8, 14)]), ("Petalo2", p2, [(0.0, 1), (0.3, 6)])):
        bm = bmesh.new(); uv = bm.loops.layers.uv.new()
        for (polar, cuantas) in anillos:
            for k in range(cuantas):
                az = 2 * math.pi * k / cuantas
                n0 = len(bm.verts)
                for i in range(5):
                    petalo(bm, uv, 0.022, 0.016, 0.2, 2 * math.pi * i / 5, math.radians(78), 0.0, 0.002)
                bm.verts.ensure_lookup_table()
                nuevos = bm.verts[n0:]
                rot = mathutils.Euler((polar * math.pi * 0.5 * math.cos(az) * -1, polar * math.pi * 0.5 * math.sin(az) * -1, 0)).to_matrix()
                rot = mathutils.Matrix.Rotation(polar * math.pi * 0.5, 3, mathutils.Vector((-math.sin(az), math.cos(az), 0)))
                bmesh.ops.rotate(bm, verts=nuevos, cent=(0, 0, 0), matrix=rot)
                normal = rot @ mathutils.Vector((0, 0, 1))
                bmesh.ops.translate(bm, verts=nuevos, vec=normal * 0.055)
        ob = objeto(nombre, bm, material); modificar(ob, solid=0.002); obs.append(ob)
    centro = elipsoide("Centro", (0, 0, 0.0), (0.042, 0.042, 0.038), cen, seg=16)
    obs.append(centro)
    colocar_flor(obs, tope, 8)
    posadero((tope[0], 0, tope[2] + 0.25))
    exportar("Flor_Racimo")


def flor_margarita():
    limpiar()
    pet = mat("Petalo", (1, 1, 1)); cen = mat("Centro", (1, 0.75, 0.1))
    tope = tallo_y_hojas(0.5, 0.04, [(0.1, 0.13, 0.03, 0), (0.1, 0.12, 0.03, 180), (0.3, 0.1, 0.025, 90)])
    c = corola("Petalo", pet, [(16, 0.075, 0.017, 0.15, 80, 0.018, 0.0)])
    ce = elipsoide("Centro", (0, 0, 0.008), (0.026, 0.026, 0.016), cen, seg=16)
    colocar_flor([c, ce], tope, 18)
    posadero((tope[0] + 0.04, 0, tope[2] + 0.1))
    exportar("Flor_Margarita")


def planta_heliconia():
    """Heliconia: mata tropical de hojas-remo enormes y brillantes (sin tronco) con flores colgantes de brácteas rojas
    de punta amarilla. Da altura y frondosidad sin tapar como un árbol. Mide ~1.9 m."""
    limpiar()
    import mathutils
    mh = mat("Hoja", (0.12, 0.5, 0.12)); mt = mat("Tallo", (0.3, 0.55, 0.18)); mb = mat("Bractea", (1, 0.15, 0.1)); mp = mat("Punta", (1, 0.85, 0.15))
    r = __import__("random").Random(5)
    hojas = []
    for i in range(7):
        giro = i * 360 / 7 + r.uniform(-15, 15)
        alto = r.uniform(0.55, 1.0)
        incl = r.uniform(25, 45)                  # cuánto se abre hacia afuera el pecíolo
        a = math.radians(giro)
        dx, dy = math.cos(a), math.sin(a)
        sx = math.sin(math.radians(incl))
        tope = (dx * sx * alto * 0.6, dy * sx * alto * 0.6, alto)
        hojas.append(tubo("Tallo_%d" % i, [(0, 0, 0), (tope[0] * 0.4, tope[1] * 0.4, alto * 0.55), tope], 0.022, mt, radio_fin=0.014))
        largo, ancho = r.uniform(0.85, 1.1), r.uniform(0.28, 0.36)
        cont = catmull([(0, 0), (ancho * 0.5, largo * 0.18), (ancho * 0.52, largo * 0.55), (ancho * 0.3, largo * 0.86), (0, largo),
                        (-ancho * 0.3, largo * 0.86), (-ancho * 0.52, largo * 0.55), (-ancho * 0.5, largo * 0.18)], 6)
        caida = r.uniform(0.25, 0.45)
        ob = ala("Hoja_%d" % i, cont, mh, lambda x, y, f: 0.55 * abs(x) - caida * y * y, anillos=6)
        modificar(ob, solid=0.006, sub=1)
        # la hoja sale del tope del pecíolo, apuntando hacia afuera y algo hacia arriba
        ob.rotation_euler = (math.radians(r.uniform(40, 62)), 0, a - math.pi / 2)
        ob.location = tope
        hojas.append(ob)
    # dos flores colgantes: cadena en zigzag de brácteas
    for k, giro in enumerate((40, 220)):
        a = math.radians(giro)
        base = (math.cos(a) * 0.18, math.sin(a) * 0.18, 1.15)
        tubo("Tallo_Flor_%d" % k, [(0, 0, 0), (base[0] * 0.5, base[1] * 0.5, 0.8), base], 0.015, mt)
        for j in range(7):
            s = 1 if j % 2 == 0 else -1
            z = base[2] - 0.06 - j * 0.075
            p = (base[0] + math.cos(a) * 0.02 * j + math.cos(a + math.pi / 2) * s * 0.045, base[1] + math.sin(a) * 0.02 * j + math.sin(a + math.pi / 2) * s * 0.045, z)
            tam = 0.075 * (1 - j * 0.07)
            b = elipsoide("Bractea_%d_%d" % (k, j), (0, 0, 0), (tam, tam * 0.35, tam * 0.45), mb, seg=16)
            b.location = p
            b.rotation_euler = (0, math.radians(s * 35), a)
            elipsoide("Punta_%d_%d" % (k, j), (p[0], p[1], p[2] + tam * 0.35), (tam * 0.45, tam * 0.2, tam * 0.2), mp, seg=12)
    exportar("Planta_Heliconia")


# ======================= TRÓPICO (inspirado en el mariposario del Zoológico de Cali) =======================
def hoja_larga(nombre, largo, ancho, caida, material, rasgos=0, semilla=0):
    """Hoja grande con nervio central marcado; 'rasgos' cortes laterales (como las hojas de banano rasgadas)."""
    r = __import__("random").Random(semilla)
    pts = [(0, 0)]
    n = 8
    for i in range(1, n):
        y = largo * i / n
        w = ancho * 0.5 * math.sin(math.pi * min(i / n * 1.05, 1.0)) ** 0.45
        pts.append((w, y))
    pts.append((0, largo))
    for i in range(n - 1, 0, -1):
        y = largo * i / n
        w = ancho * 0.5 * math.sin(math.pi * min(i / n * 1.05, 1.0)) ** 0.45
        pts.append((-w, y))
    cont = catmull(pts, 4)
    if rasgos:
        # cortes: algunos puntos del borde se meten hacia el nervio
        cortes = sorted(r.sample(range(4, len(cont) - 4), rasgos))
        cont = [(x * (0.6 if i in cortes else 1.0), y) for i, (x, y) in enumerate(cont)]
    ob = ala(nombre, cont, material, lambda x, y: 0.0, anillos=6) if False else \
         ala(nombre, cont, material, lambda x, y, f: 0.22 * abs(x) - caida * (y / largo) ** 2 * largo * 0.5, anillos=6)
    modificar(ob, solid=0.008, sub=1)
    return ob


def banano():
    """Mata de banano: pseudotallo grueso, ocho hojas enormes rasgadas y un racimo con su bellota morada."""
    limpiar()
    r = __import__("random").Random(11)
    mt = mat("Tallo", (0.55, 0.7, 0.3)); mh = mat("Hoja", (0.25, 0.62, 0.15)); mr = mat("Racimo", (0.75, 0.8, 0.2)); mb = mat("Bellota", (0.55, 0.12, 0.25))
    torno("Tallo", [(0.0, 0.0), (0.16, 0.0), (0.15, 0.3), (0.12, 1.2), (0.09, 2.0), (0.0, 2.05)], mt, seg=24)
    for i in range(8):
        a = math.radians(i * 45 + r.uniform(-12, 12))
        h = 1.75 + r.uniform(0, 0.3)
        ob = hoja_larga("Hoja_%d" % i, r.uniform(1.4, 1.9), r.uniform(0.55, 0.7), r.uniform(0.7, 1.2), mh, rasgos=r.randint(1, 3), semilla=i)
        ob.rotation_euler = (math.radians(r.uniform(35, 60)), 0, a - math.pi / 2)
        ob.location = (math.cos(a) * 0.06, math.sin(a) * 0.06, h)
    tubo("Tallo_Racimo", [(0.05, 0, 1.9), (0.35, 0, 1.85), (0.5, 0, 1.45)], 0.03, mt)
    for j in range(5):
        for k in range(6):
            ang = k * 60 + j * 25
            p = (0.42 + 0.06 * math.cos(math.radians(ang)), 0.06 * math.sin(math.radians(ang)), 1.78 - j * 0.07)
            b = elipsoide("Racimo_%d_%d" % (j, k), (0, 0, 0), (0.018, 0.018, 0.07), mr, seg=8)
            b.location = p; b.rotation_euler = (0, math.radians(-30), math.radians(ang))
    e = elipsoide("Bellota", (0, 0, 0), (0.06, 0.06, 0.13), mb, seg=16); e.location = (0.5, 0, 1.38)
    exportar("Planta_Banano")


def monstera():
    """Monstera: mata baja de hojas grandes en forma de corazón con cortes, sobre pecíolos largos."""
    limpiar()
    r = __import__("random").Random(3)
    mh = mat("Hoja", (0.12, 0.42, 0.14)); mt = mat("Tallo", (0.3, 0.55, 0.2))
    for i in range(9):
        a = math.radians(i * 40 + r.uniform(-15, 15))
        alto = r.uniform(0.6, 1.15)
        sale = r.uniform(0.15, 0.4)
        tope = (math.cos(a) * sale, math.sin(a) * sale, alto)
        tubo("Tallo_%d" % i, [(0, 0, 0), (tope[0] * 0.3, tope[1] * 0.3, alto * 0.6), tope], 0.015, mt)
        L, W = r.uniform(0.45, 0.65), r.uniform(0.45, 0.6)
        pts = []
        for k in range(40):
            t = 2 * math.pi * k / 40
            # corazón: escotadura en la base (y=0) y punta adelante
            x = W * 0.5 * math.sin(t)
            y = L * 0.5 * (1 - math.cos(t)) - 0.06 * L * math.cos(t * 2) * (abs(math.sin(t)) < 0.3)
            # cortes de monstera: algunos puntos del borde entran hacia el nervio
            if k in (6, 11, 16, 24, 29, 34): x *= 0.35
            pts.append((x, y))
        ob = ala("Hoja_%d" % i, pts, mh, lambda x, y, f: 0.18 * abs(x) - 0.25 * (y / L) ** 2 * L, anillos=6)
        modificar(ob, solid=0.006, sub=1)
        ob.rotation_euler = (math.radians(r.uniform(10, 35)), 0, a - math.pi / 2)
        ob.location = tope
    exportar("Planta_Monstera")


def bebedero():
    """Bebedero de mariposas (como los del mariposario de Cali): pedestal blanco, plato de vidrio con naranjas
    partidas, rodajas de banano y una flor-bebedero roja con néctar. Tres 'Posadero' sobre la fruta."""
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); vidrio = mat("Vidrio", (0.7, 0.95, 1)); nar = mat("Naranja", (1, 0.5, 0.05)); pulpa = mat("Pulpa", (1, 0.7, 0.2))
    ban = mat("Banano", (1, 0.93, 0.65)); rojo = mat("Rojo", (1, 0.15, 0.2)); nec = mat("Nectar", (1, 0.85, 0.4))
    torno("Pedestal", [(0.0, 0.0), (0.28, 0.0), (0.3, 0.04), (0.12, 0.1), (0.07, 0.5), (0.06, 0.78), (0.12, 0.84), (0.0, 0.86)], blanco, seg=40)
    torno("Plato", [(0.0, 0.84), (0.38, 0.86), (0.46, 0.92), (0.47, 0.94), (0.0, 0.875)], vidrio, seg=48)
    tubo("Columna", [(0, 0, 0.08), (0, 0, 0.86)], 0.055, blanco)
    for i, (x, y) in enumerate(((0.15, 0.08), (-0.12, 0.15), (-0.05, -0.18))):
        o = elipsoide("Naranja_%d" % i, (0, 0, 0), (0.085, 0.085, 0.05), nar, seg=20); o.location = (x, y, 0.9)
        p = torno("Pulpa_%d" % i, [(0.0, 0.0), (0.078, 0.0)], pulpa, seg=20); p.location = (x, y, 0.952)
        posadero((x, y, 0.99))
    for i in range(5):
        a = i * 1.1
        b = torno("Banano_%d" % i, [(0.0, 0.0), (0.035, 0.0), (0.035, 0.02), (0.0, 0.02)], ban, seg=16)
        b.location = (0.2 * math.cos(a + 2.6), 0.2 * math.sin(a + 2.6), 0.89)
    # flor-bebedero roja con un charquito de néctar
    bm = bmesh.new(); uv = bm.loops.layers.uv.new()
    for i in range(6):
        petalo(bm, uv, 0.09, 0.06, 0.4, 2 * math.pi * i / 6, math.radians(55), 0.0, 0.01)
    f = objeto("Flor_Bebedero", bm, rojo); modificar(f, solid=0.004, sub=1); f.location = (0.3, -0.2, 0.92)
    n = torno("Nectar", [(0.0, 0.0), (0.03, 0.0)], nec, seg=16); n.location = (0.3, -0.2, 0.94)
    exportar("Bebedero_Mariposas")


def vitrina_capullos():
    """Vitrina de capullos (pupario): mueble blanco con vitrina de vidrio, filo de luz aqua y tres varillas donde
    cuelgan las crisálidas (los capullos se ponen en Unity). Mide 2.2 x 0.8 x 2.1 m."""
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); vidrio = mat("Vidrio", (0.7, 0.95, 1)); luz = mat("Luz", (0.3, 1, 0.95)); cromo = mat("Cromo", (0.9, 0.9, 0.95))
    caja_redonda("Mueble", (0, 0, 0.42), (2.2, 0.8, 0.84), blanco, bevel=0.05)
    caja_redonda("Techo", (0, 0, 2.05), (2.3, 0.9, 0.12), blanco, bevel=0.05)
    caja_redonda("Vidrio", (0, 0, 1.44), (2.1, 0.7, 1.12), vidrio, bevel=0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            caja_redonda("Poste", (sx * 1.07, sy * 0.37, 1.44), (0.06, 0.06, 1.16), blanco, bevel=0.015)
    caja_redonda("Luz", (0, -0.41, 0.86), (2.1, 0.02, 0.03), luz, bevel=0.008)
    for i, z in enumerate((1.9, 1.62, 1.34)):
        r = tubo("Varilla_%d" % i, [(-1.0, 0, z), (1.0, 0, z)], 0.012, cromo)
    exportar("Vitrina_Capullos")


def capullo():
    """Crisálida: gota colgante con un ganchito arriba (origen en el gancho)."""
    limpiar()
    m = mat("Capullo", (0.3, 0.75, 0.4)); dorado = mat("Dorado", (1, 0.8, 0.3))
    perfil = [(0.0, -0.11), (0.012, -0.1), (0.022, -0.075), (0.027, -0.045), (0.024, -0.02), (0.014, -0.008), (0.0, -0.004)]
    ob = torno("Capullo", perfil, m, seg=20)
    modificar(ob, sub=1)
    tubo("Gancho", [(0, 0, -0.006), (0, 0, 0.01), (0.008, 0, 0.018)], 0.002, dorado)
    for i in range(3):
        elipsoide("Punto_%d" % i, (0.02 * math.cos(i * 2.1), 0.02 * math.sin(i * 2.1), -0.035 - 0.012 * i), (0.004, 0.004, 0.004), dorado, seg=8)
    exportar("Capullo")


def nebulizador():
    """Poste de nebulización (riego en niebla, como en el mariposario de Cali): tubo cromado con tres boquillas."""
    limpiar()
    cromo = mat("Cromo", (0.9, 0.9, 0.95)); blanco = mat("Blanco", (1, 1, 1))
    torno("Base", [(0.0, 0.0), (0.14, 0.0), (0.15, 0.03), (0.06, 0.08), (0.0, 0.09)], blanco, seg=24)
    tubo("Poste", [(0, 0, 0.05), (0, 0, 2.6)], 0.02, cromo)
    for i in range(3):
        a = i * 2 * math.pi / 3
        tubo("Brazo_%d" % i, [(0, 0, 2.55), (0.18 * math.cos(a), 0.18 * math.sin(a), 2.6)], 0.01, cromo)
        elipsoide("Boquilla_%d" % i, (0.19 * math.cos(a), 0.19 * math.sin(a), 2.59), (0.018, 0.018, 0.025), cromo, seg=10)
    exportar("Nebulizador")


# ======================= FICHAS DE ESPECIE (pantallas informativas) =======================
FICHAS = [
    dict(n="01", archivo="Ficha_01_Cristal", modelo="Mariposa_Cristal", nombre="Mariposa de Cristal", cientifico="Vitrea aeroensis",
         rareza="COMÚN", estrellas=1, color_rareza=(0.2, 0.68, 0.45), tinte=(0.45, 0.72, 0.98),
         alas="Vidrio grueso y pulido: azul, rosa, lima, aqua, violeta o naranja",
         estela="Una ola suave de su color con hilos de luz",
         habitat="Todo el jardín, sobre todo cerca del estanque",
         texto="La más común del mariposario. Sus alas son de vidrio translúcido, como las ventanas de cristal de "
               "los escritorios de mediados de los 2000: dejan pasar la luz y reflejan el cielo. Vuela en grupos "
               "tranquilos y le encanta posarse cerca del agua.",
         colores={"*": (0.02, 0.22, 1.0)}),
    dict(n="02", archivo="Ficha_02_Prisma", modelo="Mariposa_Prisma", nombre="Mariposa Prisma", cientifico="Prismatica quadricolor",
         rareza="MEGA RARA", estrellas=4, color_rareza=(1.0, 0.55, 0.08), tinte=(1.0, 0.93, 0.75),
         alas="Cuatro alas talladas, cada una de un color: azul, naranja, lima y amarillo",
         estela="Cuatro cintas trenzadas en espiral y destellos de arcoíris",
         habitat="Aparece muy pocas veces, cuando hay mucho sol",
         texto="Dicen que salió de la pantalla de inicio de un viejo portal de internet. Cada una de sus alas "
               "facetadas tiene un color distinto y juntas forman un prisma que descompone la luz. Es la más "
               "difícil de encontrar: cuando pasa, deja un arcoíris trenzado en el aire.",
         colores={"Ala_Sup_R": (1, 0.35, 0.12), "Ala_Inf_R": (1, 0.8, 0.08), "Ala_Sup_L": (0.08, 0.6, 0.95), "Ala_Inf_L": (0.45, 0.9, 0.12), "*": (0.25, 0.4, 1)}),
    dict(n="03", archivo="Ficha_03_Mensajera", modelo="Mariposa_Mensajera", nombre="Mariposa Mensajera", cientifico="Nuntia chromata",
         rareza="ULTRA RARA", estrellas=3, color_rareza=(0.55, 0.28, 0.95), tinte=(0.78, 1.0, 0.7),
         alas="Cromo verde líquido, infladas y con borde grueso",
         estela="Zigzag verde muy rápido con gotitas de cromo",
         habitat="Cruza el mariposario de punta a punta",
         texto="Lleva mensajes de un lado a otro del jardín, tan rápido que su estela hace zigzag. Su verde "
               "metálico recuerda al muñequito de los contactos «en línea» de la mensajería instantánea de antes. "
               "Si te mira fijamente, quizá te mande un zumbido.",
         colores={"*": (0.32, 0.85, 0.1)}, metal=True),
    dict(n="04", archivo="Ficha_04_CuarzoRosa", modelo="Mariposa_CuarzoRosa", nombre="Mariposa Cuarzo Rosa", cientifico="Gelatina rosea",
         rareza="RARA", estrellas=2, color_rareza=(0.95, 0.3, 0.6), tinte=(1.0, 0.82, 0.92),
         alas="Gelatina rosa brillante con nervaduras en relieve y antenas en gancho",
         estela="Seda rosa y lila con destellos que titilan",
         habitat="Donde el sol pega en el vidrio de la cúpula",
         texto="Es la versión más dulce del estilo Frutiger: brillante, rosada y blandita como una gomita. "
               "Vuela despacio y deja una seda rosa llena de destellos. Si la ves de cerca, sus alas parecen "
               "hechas de caramelo.",
         colores={"*": (1, 0.32, 0.6)}),
]


def fichas():
    import mathutils
    fuentes = {}
    for clave, archivo in (("r", "segoeui.ttf"), ("b", "segoeuib.ttf"), ("i", "segoeuii.ttf"), ("s", "seguisym.ttf")):
        ruta = "C:/Windows/Fonts/" + archivo
        fuentes[clave] = bpy.data.fonts.load(ruta) if os.path.exists(ruta) else None
    dir_fichas = os.path.join(DIR_TEX, "Mariposario"); os.makedirs(dir_fichas, exist_ok=True)

    # fondo: cielo aqua con cintas de luz onduladas y burbujas (como los fondos Frutiger)
    W, H = 1600, 1000
    yy, xx = np.mgrid[0:H, 0:W]
    u = xx / W; v = 1 - yy / H
    fondo = np.zeros((H, W, 3))
    arriba = np.array([0.62, 0.9, 1.0]); abajo = np.array([0.05, 0.38, 0.85])
    fondo[:] = abajo * (1 - v[:, :, None]) + arriba * v[:, :, None]
    for (amp, fre, fase, y0, ancho, fuerza) in ((0.08, 2.2, 0.3, 0.42, 0.06, 0.55), (0.06, 2.8, 1.5, 0.36, 0.025, 0.8),
                                                (0.1, 1.7, 2.4, 0.3, 0.09, 0.35), (0.05, 3.3, 0.9, 0.47, 0.012, 0.9)):
        centro = y0 + amp * np.sin(u * fre * math.pi * 2 + fase)
        d = (v - centro) / ancho
        fondo += np.exp(-d * d)[:, :, None] * np.array([0.85, 0.97, 1.0]) * fuerza * 0.6
    r = np.random.default_rng(4)
    for i in range(70):
        cx, cy, rad = r.uniform(0, W), r.uniform(0, H), r.uniform(4, 26)
        dd = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / rad
        m = dd < 1
        fondo[m] = fondo[m] * 0.7 + np.array([0.75, 0.93, 1.0]) * 0.3 + (dd[m] > 0.8)[:, None] * 0.12
    ruta_fondo = os.path.join(raiz, "ArteFuente", "Mariposario", "fondo_ficha.png")
    guardar_png(ruta_fondo, np.clip(fondo, 0, 1))

    for fi in FICHAS:
        limpiar()
        for clave, archivo in (("r", "segoeui.ttf"), ("b", "segoeuib.ttf"), ("i", "segoeuii.ttf"), ("s", "seguisym.ttf")):
            ruta_f = "C:/Windows/Fonts/" + archivo
            fuentes[clave] = bpy.data.fonts.load(ruta_f) if os.path.exists(ruta_f) else None
        sc = bpy.context.scene
        motores = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
        sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in motores else 'BLENDER_EEVEE'
        sc.render.resolution_x, sc.render.resolution_y = W, H
        sc.view_settings.view_transform = 'Standard'
        mundo = bpy.data.worlds.new("w"); sc.world = mundo; mundo.use_nodes = True
        mundo.node_tree.nodes["Background"].inputs[0].default_value = (0.7, 0.85, 1.0, 1); mundo.node_tree.nodes["Background"].inputs[1].default_value = 0.8

        def emis(nombre, color):
            m = bpy.data.materials.new(nombre); m.use_nodes = True
            nt = m.node_tree; nt.nodes.clear()
            e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*[max(0.0, c_) ** 2.2 for c_ in color], 1); e.inputs[1].default_value = 1.0
            o = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(e.outputs[0], o.inputs[0])
            return m

        def rrect(nombre, cx, cy, w, h, rad, z, mat_):
            bm = bmesh.new(); pts = []
            for (qx, qy, a0) in ((w / 2 - rad, h / 2 - rad, 0), (-w / 2 + rad, h / 2 - rad, 90), (-w / 2 + rad, -h / 2 + rad, 180), (w / 2 - rad, -h / 2 + rad, 270)):
                for k in range(9):
                    a = math.radians(a0 + 90 * k / 8)
                    pts.append(bm.verts.new((cx + qx + rad * math.cos(a), cy + qy + rad * math.sin(a), z)))
            bm.faces.new(pts)
            return objeto(nombre, bm, mat_)

        def circulo(nombre, cx, cy, rad, z, mat_, sy=1.0):
            bm = bmesh.new()
            pts = [bm.verts.new((cx + rad * math.cos(2 * math.pi * k / 64), cy + rad * sy * math.sin(2 * math.pi * k / 64), z)) for k in range(64)]
            bm.faces.new(pts)
            return objeto(nombre, bm, mat_)

        def texto(cuerpo, x, y, tam, fuente, color, alinear='LEFT', ancho=None, z=0.5):
            cu = bpy.data.curves.new("txt", 'FONT'); cu.body = cuerpo
            if fuentes.get(fuente): cu.font = fuentes[fuente]
            cu.size = tam; cu.align_x = alinear; cu.align_y = 'TOP_BASELINE' if ancho else 'CENTER'
            if ancho:
                cu.text_boxes[0].width = ancho; cu.space_line = 1.12
            ob = bpy.data.objects.new("txt", cu); bpy.context.collection.objects.link(ob)
            ob.data.materials.append(emis("t", color)); ob.location = (x, y, z)
            return ob

        marino = (0.05, 0.18, 0.42); azul = (0.12, 0.38, 0.72)
        fondo_mat = bpy.data.materials.new("fondo"); fondo_mat.use_nodes = True
        nt = fondo_mat.node_tree; nt.nodes.clear()
        tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = bpy.data.images.load(ruta_fondo)
        e = nt.nodes.new("ShaderNodeEmission"); o = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(tx.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0])
        bm = bmesh.new(); uvl = bm.loops.layers.uv.new()
        vs = [bm.verts.new(p) for p in ((-8, -5, 0), (8, -5, 0), (8, 5, 0), (-8, 5, 0))]
        f = bm.faces.new(vs)
        for l, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uvl].uv = uv
        objeto("Fondo", bm, fondo_mat)

        # cabecera de vidrio brillante
        rrect("Cabecera", 0, 4.15, 15.3, 1.2, 0.6, 0.1, emis("c", (0.93, 0.97, 1.0)))
        rrect("Cabecera_Brillo", 0, 4.38, 15.0, 0.55, 0.27, 0.15, emis("cb", (1, 1, 1)))
        rrect("Cabecera_Filo", 0, 3.56, 15.3, 0.06, 0.03, 0.12, emis("cf", (0.3, 0.85, 1.0)))
        texto("MARIPOSARIO  ·  FICHA DE ESPECIE", -7.0, 4.15, 0.42, "b", azul)
        texto("N.º " + fi["n"], 7.0, 4.15, 0.42, "b", azul, alinear='RIGHT')

        # orbe con la mariposa
        circulo("Orbe_Sombra", -4.15, -0.45, 3.4, 0.08, emis("os", (0.04, 0.3, 0.7)))
        circulo("Orbe_Aro", -4.2, -0.35, 3.35, 0.1, emis("oa", (0.97, 0.99, 1.0)))
        circulo("Orbe_Cara", -4.2, -0.35, 3.12, 0.12, emis("oc", fi["tinte"]))
        circulo("Orbe_Centro", -4.2, -0.6, 2.4, 0.13, emis("oc2", tuple(min(1, c * 1.06 + 0.06) for c in fi["tinte"])))
        circulo("Orbe_Brillo", -4.2, 1.45, 2.3, 0.14, emis("ob", tuple(min(1, c * 0.4 + 0.62) for c in fi["tinte"])), sy=0.42)
        bpy.ops.import_scene.fbx(filepath=os.path.join(DIR_MOD, fi["modelo"] + ".fbx"))
        obs = [ob for ob in bpy.context.selected_objects if ob.type == 'MESH']
        for ob in obs:
            col = next((c for k, c in fi["colores"].items() if k != "*" and ob.name.startswith(k)), fi["colores"]["*"])
            m = bpy.data.materials.new("m"); m.use_nodes = True; p = m.node_tree.nodes["Principled BSDF"]
            p.inputs["Base Color"].default_value = (*col, 1)
            p.inputs["Roughness"].default_value = 0.08
            p.inputs["Coat Weight"].default_value = 1.0
            if fi.get("metal"): p.inputs["Metallic"].default_value = 0.85
            else:
                p.inputs["Emission Color"].default_value = (*col, 1); p.inputs["Emission Strength"].default_value = 0.12
            ob.data.materials.clear(); ob.data.materials.append(m)
        raiz_m = bpy.data.objects.new("Mariposa", None); bpy.context.collection.objects.link(raiz_m)
        for ob in bpy.context.selected_objects:
            if ob.parent is None and ob != raiz_m: ob.parent = raiz_m
        bpy.context.view_layer.update()
        mn = mathutils.Vector((1e9,) * 3); mx = -mn
        for ob in obs:
            for c in ob.bound_box:
                w_ = ob.matrix_world @ mathutils.Vector(c); mn = mathutils.Vector(map(min, mn, w_)); mx = mathutils.Vector(map(max, mx, w_))
        tam = max(mx.x - mn.x, mx.y - mn.y)
        esc = 4.6 / tam
        raiz_m.scale = (esc, esc, esc)
        raiz_m.rotation_euler = (math.radians(-18), math.radians(8), math.radians(-12))
        bpy.context.view_layer.update()
        mn = mathutils.Vector((1e9,) * 3); mx = -mn
        for ob in obs:
            for c in ob.bound_box:
                w_ = ob.matrix_world @ mathutils.Vector(c); mn = mathutils.Vector(map(min, mn, w_)); mx = mathutils.Vector(map(max, mx, w_))
        raiz_m.location += mathutils.Vector((-4.2 - (mn.x + mx.x) / 2, -0.35 - (mn.y + mx.y) / 2, 2.0 - mn.z))

        # panel de datos
        px, py, pw, ph = 3.65, -0.4, 8.5, 7.1
        rrect("Panel_Sombra", px + 0.08, py - 0.1, pw, ph, 0.5, 0.08, emis("ps", (0.04, 0.3, 0.7)))
        rrect("Panel", px, py, pw, ph, 0.5, 0.1, emis("p", (0.96, 0.98, 1.0)))
        rrect("Panel_Brillo", px, py + ph / 2 - 0.55, pw - 0.4, 0.75, 0.37, 0.12, emis("pb", (1, 1, 1)))
        x0 = px - pw / 2 + 0.45
        texto(fi["nombre"], x0, 2.55, 0.66, "b", marino)
        texto(fi["cientifico"], x0, 1.9, 0.36, "i", azul)
        # insignia de rareza + estrellas
        anch = 0.34 * 0.62 * len(fi["rareza"]) + 0.8
        rrect("Rareza", x0 + anch / 2, 1.2, anch, 0.62, 0.31, 0.15, emis("rz", fi["color_rareza"]))
        rrect("Rareza_Brillo", x0 + anch / 2, 1.43, anch - 0.35, 0.1, 0.05, 0.17, emis("rzb", tuple(min(1, c * 0.5 + 0.5) for c in fi["color_rareza"])))
        texto(fi["rareza"], x0 + anch / 2, 1.2, 0.34, "b", (1, 1, 1), alinear='CENTER', z=0.6)
        texto("★" * fi["estrellas"] + "☆" * (4 - fi["estrellas"]), x0 + anch + 0.3, 1.2, 0.62, "s", (1.0, 0.68, 0.05))
        rrect("Linea", px, 0.62, pw - 0.9, 0.04, 0.02, 0.15, emis("ln", (0.6, 0.82, 0.95)))
        y = 0.25
        for etiqueta, valor in (("Alas", fi["alas"]), ("Estela", fi["estela"]), ("Hábitat", fi["habitat"])):
            texto(etiqueta + ":", x0, y, 0.33, "b", marino, ancho=1.6)
            texto(valor, x0 + 1.6, y, 0.33, "r", (0.15, 0.28, 0.45), ancho=pw - 2.55)
            y -= 0.46 * (1 + (len(valor) > 70))
        rrect("Linea2", px, y + 0.12, pw - 0.9, 0.04, 0.02, 0.15, emis("ln2", (0.6, 0.82, 0.95)))
        texto(fi["texto"], x0, y - 0.32, 0.345, "r", (0.12, 0.22, 0.38), ancho=pw - 0.9)

        texto("Glossy Horizons  ·  Jardín de Mariposas de Cristal", 0, -4.55, 0.3, "r", (0.92, 0.97, 1.0), alinear='CENTER')

        sol = bpy.data.objects.new("s", bpy.data.lights.new("s", 'SUN')); sc.collection.objects.link(sol)
        sol.rotation_euler = (math.radians(35), math.radians(-25), 0); sol.data.energy = 5
        cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = 16; cam.location = (0, 0, 20); cam.data.clip_end = 100
        sc.render.filepath = os.path.join(dir_fichas, fi["archivo"] + ".png")
        bpy.ops.render.render(write_still=True)
        print("ficha", fi["archivo"])


def mariposa_dorada():
    """Dorada (Golden Aero), la mariposa de la realeza: alas tipo cola de golondrina talladas en facetas como una joya,
    con filigrana de oro en el borde y en las nervaduras, gemas, una corona y antenas rizadas que terminan en estrella.
    Piezas: Ala_* (oro), Filigrana_* (van con su ala), Gema_* (diamantes), Cuerpo, Cabeza (con corona y antenas)."""
    limpiar()
    import random as _r
    rnd = _r.Random(8)
    oro = mat("Oro", (1, 0.78, 0.3)); gema = mat("Gema", (0.95, 0.98, 1))
    sup = catmull([(0.03, 0.0), (0.12, 0.05), (0.24, 0.16), (0.35, 0.31), (0.33, 0.37), (0.21, 0.31), (0.09, 0.17), (0.03, 0.06)], 3)
    inf = catmull([(0.03, -0.01), (0.12, -0.02), (0.2, -0.06), (0.22, -0.12), (0.18, -0.17), (0.155, -0.3), (0.13, -0.3),
                   (0.12, -0.19), (0.07, -0.15), (0.03, -0.07)], 3)
    def alto(x, y, f):
        # facetas: alturas que saltan entre anillos (sin suavizar quedan como joya tallada)
        return 0.03 * (1 - f) ** 0.8 + rnd.uniform(-0.004, 0.004) + 0.22 * x * x
    for nombre, cont in (("Ala_Sup_R", sup), ("Ala_Inf_R", inf), ("Ala_Sup_L", espejo(sup)), ("Ala_Inf_L", espejo(inf))):
        ob = ala(nombre, cont, oro, alto, anillos=4)
        modificar(ob, solid=0.014, bevel=0.003, suave=False)
        # filigrana: borde de oro y nervaduras en relieve, unidos a su ala
        cx = sum(p[0] for p in cont) / len(cont); cy = sum(p[1] for p in cont) / len(cont)
        piezas = [ob]
        borde = [(x, y, 0.22 * x * x + 0.012) for (x, y) in cont] + [(cont[0][0], cont[0][1], 0.22 * cont[0][0] ** 2 + 0.012)]
        piezas.append(tubo("Filigrana", borde, 0.0045, oro))
        base = (math.copysign(0.03, cx), 0.0)
        for k in range(0, len(cont), max(1, len(cont) // 5)):
            px, py = cont[k]
            mx, my = base[0] + (px - base[0]) * 0.85, base[1] + (py - base[1]) * 0.85
            piezas.append(tubo("Filigrana", [(base[0], base[1], 0.02), ((base[0] + mx) / 2, (base[1] + my) / 2, 0.03 + 0.22 * ((base[0] + mx) / 2) ** 2),
                                              (mx, my, 0.014 + 0.22 * mx * mx)], 0.0028, oro))
        # gemas: dos diamantes por ala
        for (fx, fy, tam) in ():                 # sin diamantes: oro y filigrana solamente
            gx, gy = cx + (cont[len(cont) // 3][0] - cx) * fx, cy + (cont[len(cont) // 3][1] - cy) * fy
            g = elipsoide("Gema", (gx, gy, 0.035 + 0.22 * gx * gx), (tam, tam, tam * 0.6), gema, seg=6)
            for p in g.data.polygons: p.use_smooth = False
            piezas.append(g)
        bpy.ops.object.select_all(action='DESELECT')
        for o in piezas: o.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.join(); ob.name = nombre
    cuerpo = cuerpo_mariposa(oro, 1.1)
    # antenas rizadas que terminan en una estrellita
    partes = []
    cab = elipsoide("Cabeza", (0, 0.078, 0.008), (0.026, 0.025, 0.025), oro)
    partes.append(cab)
    for s in (-1, 1):
        pts = [(s * 0.01, 0.09, 0.02), (s * 0.03, 0.16, 0.06), (s * 0.055, 0.22, 0.085)]
        for k in range(10):
            a = k / 10 * math.pi * 1.6
            pts.append((s * (0.07 + 0.018 * math.cos(a + math.pi)), 0.235 + 0.018 * math.sin(a + math.pi) * -1, 0.09 + 0.004 * k))
        partes.append(tubo("Antena", pts, 0.0032, oro))
        tip = pts[-1]
        for ang in (0, 90):
            e1 = elipsoide("Estrella", (0, 0, 0), (0.014, 0.003, 0.003), oro, seg=6); e1.location = tip; e1.rotation_euler = (0, 0, math.radians(ang + 45))
            partes.append(e1)
    # corona: aro con cinco puntas y una gema al frente
    corona = torno("Corona", [(0.016, 0.0), (0.02, 0.0), (0.021, 0.012), (0.017, 0.012)], oro, seg=20)
    corona.location = (0, 0.078, 0.028)
    partes.append(corona)
    for k in range(5):
        a = 2 * math.pi * k / 5
        p = elipsoide("Punta", (0, 0, 0), (0.004, 0.004, 0.012), oro, seg=6)
        p.location = (0.019 * math.cos(a), 0.078 + 0.019 * math.sin(a), 0.044)
        partes.append(p)
    bpy.ops.object.select_all(action='DESELECT')
    for o in partes: o.select_set(True)
    bpy.context.view_layer.objects.active = cab
    bpy.ops.object.join(); cab.name = "Cabeza"
    exportar("Mariposa_Dorada")


def cartel_capullos():
    """Cartel ilustrado de la zona de capullos (T_CartelCapullos.png, 1600x560 con transparencia): píldora de vidrio
    aqua con brillo, una crisálida colgando de una rama dorada con una mariposa de cristal saliendo, hojas, burbujas,
    el título, el subtítulo y una fila de orbes con los colores de las cinco especies."""
    limpiar()
    import mathutils
    fuentes = {}
    for clave, archivo in (("r", "segoeui.ttf"), ("b", "segoeuib.ttf"), ("i", "segoeuii.ttf")):
        ruta = "C:/Windows/Fonts/" + archivo
        fuentes[clave] = bpy.data.fonts.load(ruta) if os.path.exists(ruta) else None
    sc = bpy.context.scene
    motores = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in motores else 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = 1600, 560
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    mundo = bpy.data.worlds.new("w"); sc.world = mundo; mundo.use_nodes = True
    mundo.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.9, 1.0, 1); mundo.node_tree.nodes["Background"].inputs[1].default_value = 0.9

    def emis(nombre, color, alfa=1.0):
        m = bpy.data.materials.new(nombre); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*[max(0.0, c) ** 2.2 for c in color], 1)
        o = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(e.outputs[0], o.inputs[0])
        return m

    def rrect(nombre, cx, cy, w, h, rad, z, m):
        bm = bmesh.new(); pts = []
        for (qx, qy, a0) in ((w / 2 - rad, h / 2 - rad, 0), (-w / 2 + rad, h / 2 - rad, 90), (-w / 2 + rad, -h / 2 + rad, 180), (w / 2 - rad, -h / 2 + rad, 270)):
            for k in range(12):
                a = math.radians(a0 + 90 * k / 11)
                pts.append(bm.verts.new((cx + qx + rad * math.cos(a), cy + qy + rad * math.sin(a), z)))
        bm.faces.new(pts)
        return objeto(nombre, bm, m)

    def circulo(nombre, cx, cy, rad, z, m):
        bm = bmesh.new()
        pts = [bm.verts.new((cx + rad * math.cos(2 * math.pi * k / 48), cy + rad * math.sin(2 * math.pi * k / 48), z)) for k in range(48)]
        bm.faces.new(pts)
        return objeto(nombre, bm, m)

    def texto(cuerpo, x, y, tam, fuente, color, z=0.6):
        cu = bpy.data.curves.new("t", 'FONT'); cu.body = cuerpo
        if fuentes.get(fuente): cu.font = fuentes[fuente]
        cu.size = tam; cu.align_x = 'LEFT'; cu.align_y = 'CENTER'
        ob = bpy.data.objects.new("t", cu); bpy.context.collection.objects.link(ob)
        ob.data.materials.append(emis("t", color)); ob.location = (x, y, z)
        return ob

    def brillante(nombre, color, metal=0.0, rough=0.08):
        m = bpy.data.materials.new(nombre); m.use_nodes = True; p = m.node_tree.nodes["Principled BSDF"]
        p.inputs["Base Color"].default_value = (*color, 1); p.inputs["Roughness"].default_value = rough
        p.inputs["Metallic"].default_value = metal; p.inputs["Coat Weight"].default_value = 1.0
        p.inputs["Emission Color"].default_value = (*color, 1); p.inputs["Emission Strength"].default_value = 0.15
        return m

    # píldora de vidrio aqua (16 x 5.6 unidades)
    rrect("Borde", 0, 0, 15.8, 5.4, 2.7, 0.0, emis("borde", (1, 1, 1)))
    rrect("Fondo", 0, 0, 15.4, 5.0, 2.5, 0.05, emis("fondo", (0.45, 0.8, 0.98)))
    rrect("Fondo_Bajo", 0, -0.9, 15.0, 3.0, 1.5, 0.07, emis("fondo2", (0.22, 0.6, 0.92)))
    rrect("Brillo", 0, 1.35, 14.6, 2.0, 1.0, 0.09, emis("brillo", (0.85, 0.95, 1)))
    for (bx, by, br) in ((-6.6, -1.6, 0.35), (-5.2, 1.7, 0.22), (6.9, 1.6, 0.3), (5.6, -1.8, 0.18), (-3.0, -2.0, 0.15), (2.6, 1.9, 0.14)):
        circulo("Burbuja", bx, by, br, 0.12, emis("burbuja", (0.82, 0.95, 1)))
        circulo("Burbuja_Brillo", bx - br * 0.3, by + br * 0.3, br * 0.3, 0.13, emis("bb", (1, 1, 1)))

    # ilustración: rama dorada, hojas, crisálida colgando y una mariposa de cristal saliendo
    oro = brillante("oro", (1, 0.75, 0.25), metal=0.9, rough=0.15)
    tubo("Rama", [(-7.2, 1.55, 1.0), (-5.6, 1.75, 1.0), (-3.8, 1.5, 1.0)], 0.09, oro)
    hoja = brillante("hoja", (0.25, 0.75, 0.2))
    for (hx, hy, ang, s) in ((-6.7, 1.95, 30, 1.0), (-4.3, 1.85, -25, 0.85), (-5.5, 2.05, 80, 0.7)):
        h = elipsoide("Hoja", (0, 0, 0), (0.55 * s, 0.2 * s, 0.05), hoja, seg=16); h.location = (hx, hy, 1.1); h.rotation_euler = (0, 0, math.radians(ang))
    bpy.ops.import_scene.fbx(filepath=os.path.join(DIR_MOD, "Capullo.fbx"))
    jade = brillante("jade", (0.3, 0.8, 0.45))
    cap = [o for o in bpy.context.selected_objects if o.type == 'MESH']
    raiz_c = bpy.data.objects.new("CapulloRaiz", None); bpy.context.collection.objects.link(raiz_c)
    for o in bpy.context.selected_objects:
        if o.parent is None and o != raiz_c: o.parent = raiz_c
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(jade if o.name.startswith("Capullo") else oro)
    raiz_c.scale = (22, 22, 22); raiz_c.location = (-5.9, 1.5, 1.2); raiz_c.rotation_euler = (math.radians(-90), 0, 0)
    bpy.ops.import_scene.fbx(filepath=os.path.join(DIR_MOD, "Mariposa_Cristal.fbx"))
    azul = brillante("azul", (0.03, 0.25, 1.0))
    raiz_m = bpy.data.objects.new("MariposaRaiz", None); bpy.context.collection.objects.link(raiz_m)
    for o in bpy.context.selected_objects:
        if o.parent is None and o != raiz_m: o.parent = raiz_m
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(azul)
    raiz_m.scale = (3.4, 3.4, 3.4); raiz_m.location = (-4.1, -1.0, 1.4); raiz_m.rotation_euler = (math.radians(-25), math.radians(10), math.radians(-35))

    # textos
    texto("Zona de capullos", -1.9, 0.75, 1.35, "b", (0.04, 0.17, 0.4))
    texto("Aquí nacen las mariposas del jardín", -1.85, -0.55, 0.62, "i", (0.95, 0.99, 1))
    # orbes con los colores de las especies
    for k, col in enumerate(((0.15, 0.45, 1.0), (1.0, 0.45, 0.12), (0.35, 0.9, 0.15), (1.0, 0.4, 0.68), (1.0, 0.75, 0.15))):
        x = -1.5 + k * 0.85
        circulo("Orbe", x, -1.65, 0.3, 0.12, emis("o", (1, 1, 1)))
        circulo("Orbe", x, -1.65, 0.25, 0.13, emis("o", col))
        circulo("Orbe_Brillo", x - 0.07, -1.55, 0.1, 0.14, emis("ob", (1, 1, 1)))

    sol = bpy.data.objects.new("s", bpy.data.lights.new("s", 'SUN')); sc.collection.objects.link(sol)
    sol.rotation_euler = (math.radians(35), math.radians(-25), 0); sol.data.energy = 4
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 16; cam.location = (0, 0, 20); cam.data.clip_end = 100
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(DIR_TEX, "T_CartelCapullos.png")
    bpy.ops.render.render(write_still=True)
    print("cartel capullos")


def ilustracion_capullo():
    """Ilustración suelta (fondo transparente) para el cartel de la zona de capullos: una rama dorada con hojas, una
    crisálida colgando y una mariposa de cristal que acaba de salir. T_IlustracionCapullo.png (512x512)."""
    limpiar()
    sc = bpy.context.scene
    motores = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in motores else 'BLENDER_EEVEE'
    sc.render.resolution_x = sc.render.resolution_y = 512
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    mundo = bpy.data.worlds.new("w"); sc.world = mundo; mundo.use_nodes = True
    mundo.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.9, 1.0, 1); mundo.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    def brillante(nombre, color, metal=0.0, rough=0.08, emision=0.12):
        m = bpy.data.materials.new(nombre); m.use_nodes = True; p = m.node_tree.nodes["Principled BSDF"]
        p.inputs["Base Color"].default_value = (*color, 1); p.inputs["Roughness"].default_value = rough
        p.inputs["Metallic"].default_value = metal; p.inputs["Coat Weight"].default_value = 1.0
        p.inputs["Emission Color"].default_value = (*color, 1); p.inputs["Emission Strength"].default_value = emision
        return m
    oro = brillante("oro", (1, 0.72, 0.2), metal=0.9, rough=0.15)
    tubo("Rama", [(-2.2, 1.6, 0.0), (-0.6, 1.85, 0.0), (1.4, 1.6, 0.0), (2.3, 1.75, 0.0)], 0.09, oro)
    hoja = brillante("hoja", (0.2, 0.72, 0.15), emision=0.05)
    for (hx, hy, ang, s) in ((-1.7, 2.05, 30, 1.0), (1.6, 2.0, -25, 0.9), (0.2, 2.2, 80, 0.75), (-0.9, 2.15, 120, 0.7)):
        h = elipsoide("Hoja", (0, 0, 0), (0.55 * s, 0.2 * s, 0.05), hoja, seg=16); h.location = (hx, hy, 0.1); h.rotation_euler = (0, 0, math.radians(ang))
    jade = brillante("jade", (0.25, 0.8, 0.45))
    for (cx, esc, mat_c) in ((-0.8, 20, jade), (0.9, 16, brillante("rosa", (1, 0.4, 0.68)))):
        bpy.ops.import_scene.fbx(filepath=os.path.join(DIR_MOD, "Capullo.fbx"))
        raiz_c = bpy.data.objects.new("C", None); bpy.context.collection.objects.link(raiz_c)
        for o in bpy.context.selected_objects:
            if o.parent is None and o != raiz_c: o.parent = raiz_c
            if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(mat_c if o.name.startswith("Capullo") else oro)
        raiz_c.scale = (esc, esc, esc); raiz_c.location = (cx, 1.75, 0.2); raiz_c.rotation_euler = (math.radians(-90), 0, 0)
    bpy.ops.import_scene.fbx(filepath=os.path.join(DIR_MOD, "Mariposa_Cristal.fbx"))
    azul = brillante("azul", (0.03, 0.3, 1.0))
    raiz_m = bpy.data.objects.new("M", None); bpy.context.collection.objects.link(raiz_m)
    for o in bpy.context.selected_objects:
        if o.parent is None and o != raiz_m: o.parent = raiz_m
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(azul)
    raiz_m.scale = (4.2, 4.2, 4.2); raiz_m.location = (0.4, -0.9, 0.5); raiz_m.rotation_euler = (math.radians(-25), math.radians(10), math.radians(-30))
    sol = bpy.data.objects.new("s", bpy.data.lights.new("s", 'SUN')); sc.collection.objects.link(sol)
    sol.rotation_euler = (math.radians(35), math.radians(-25), 0); sol.data.energy = 4
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 5.2; cam.location = (0, 0.2, 20); cam.data.clip_end = 100
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(DIR_TEX, "T_IlustracionCapullo.png")
    bpy.ops.render.render(write_still=True)
    print("ilustracion capullo")


def cartel_capullo_3d():
    """Cartel 3D de la zona de capullos: una crisálida grande de vidrio (la 'Placa', donde va el texto) con borde y
    capuchón de oro, colgando con dos cordones de una rama dorada en arco con hojas, sostenida por dos postes blancos
    que se apoyan en el techo de la vitrina. Origen: arriba de la crisálida; la punta queda 1.55 m más abajo."""
    limpiar()
    oro = mat("Oro", (1, 0.78, 0.3)); vidrio = mat("Vidrio", (0.45, 0.92, 0.85)); hoja = mat("Hoja", (0.2, 0.65, 0.15)); blanco = mat("Blanco", (1, 1, 1))
    mitad = [(0.0, 0.0), (0.26, -0.1), (0.46, -0.42), (0.5, -0.8), (0.4, -1.15), (0.2, -1.42), (0.0, -1.55)]
    cont = catmull(mitad + [(-x, y) for (x, y) in reversed(mitad[1:-1])], 8)
    placa = ala("Placa", cont, vidrio, lambda x, y, f: 0.045 * math.sqrt(max(0.0, 1 - f * f)), anillos=10)
    modificar(placa, solid=0.06, sub=1)
    placa.rotation_euler = (math.radians(90), 0, 0)
    borde = tubo("Borde", [(x, 0.0, y) for (x, y) in cont] + [(cont[0][0], 0.0, cont[0][1])], 0.024, oro)
    elipsoide("Capuchon", (0, 0, 0.02), (0.14, 0.07, 0.07), oro, seg=20)
    # puntitos dorados de crisálida
    for (px, pz, r) in ((-0.16, -1.2, 0.03), (0.0, -1.27, 0.035), (0.16, -1.2, 0.03)):
        elipsoide("Punto", (px, -0.08, pz), (r, r * 0.6, r), oro, seg=12)
    # rama dorada en arco con hojas y los cordones
    rama = [(-1.1, 0, 0.0), (-0.75, 0, 0.3), (0.0, 0, 0.44), (0.75, 0, 0.3), (1.1, 0, 0.0)]
    tubo("Rama", rama, 0.034, oro, radio_fin=0.024)
    for s in (-1, 1):
        tubo("Cordon", [(s * 0.1, 0, 0.04), (s * 0.18, 0, 0.25), (s * 0.24, 0, 0.42)], 0.008, oro)
        tubo("Poste", [(s * 1.1, 0, -1.68), (s * 1.1, 0, 0.0)], 0.03, blanco)
        torno("Pie", [(0.0, 0.0), (0.07, 0.0), (0.07, 0.025), (0.0, 0.03)], blanco, seg=20).location = (s * 1.1, 0, -1.7)
    import random as _r
    rnd = _r.Random(4)
    for k in range(9):
        t = k / 8
        x = -0.95 + 1.9 * t + rnd.uniform(-0.05, 0.05)
        z = 0.44 * (1 - (x / 1.1) ** 2) ** 0.9 + 0.02
        h = elipsoide("Hoja", (0, 0, 0), (0.12, 0.045, 0.012), hoja, seg=12)
        h.location = (x, rnd.uniform(-0.04, 0.04), z + 0.03)
        h.rotation_euler = (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.4, 0.4), rnd.uniform(0, math.pi))
    exportar("Cartel_Capullo")


# ======================= PORTAL DE ENTRADA =======================
def pilon():
    """Pilón blanco de la entrada (7.2 m): se afina hacia arriba, con franjas de luz en las 4 caras y un orbe arriba."""
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); luz = mat("Luz", (0.3, 1, 0.95)); vidrio = mat("Orbe", (0.6, 1, 0.95)); cromo = mat("Cromo", (0.9, 0.9, 0.95))
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        arriba = v.co.z > 0
        s = 0.34 if arriba else 0.5
        v.co.x *= s * 2 * 0.9; v.co.y *= s * 2 * 0.9; v.co.z = 6.9 if arriba else 0.25
    ob = objeto("Pilar", bm, blanco)
    modificar(ob, bevel=0.12, sub=2)
    torno("Base", [(0.0, 0.0), (0.75, 0.0), (0.78, 0.08), (0.7, 0.25), (0.0, 0.27)], cromo, seg=48)
    torno("Remate", [(0.0, 6.85), (0.36, 6.85), (0.42, 6.95), (0.3, 7.05), (0.0, 7.05)], cromo, seg=48)
    elipsoide("Orbe", (0, 0, 7.3), (0.28, 0.28, 0.28), vidrio, seg=32)
    for (dx, dy) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            t = (v.co.z + 0.5)                                   # 0 abajo, 1 arriba
            z = 0.6 + t * 5.9
            ancho = 0.07
            off = 0.9 * (0.5 + (0.34 - 0.5) * (z - 0.25) / 6.65) + 0.005
            if dx: v.co.x = dx * off + v.co.x * 0.03; v.co.y *= ancho
            else: v.co.y = dy * off + v.co.y * 0.03; v.co.x *= ancho
            v.co.z = z
        objeto("Luz", bm, luz)
    exportar("Pilon_Mariposario")


def letrero():
    """Letrero de la entrada: marco blanco redondeado con pantalla LED por delante y por detrás (la de atrás con la UV
    espejada para leerse bien desde adentro), filo de luz y emblema redondo a la derecha para la mariposa."""
    limpiar()
    blanco = mat("Blanco", (1, 1, 1)); luz = mat("Luz", (0.3, 1, 0.95)); pant = mat("Pantalla", (0.1, 0.4, 0.9)); cara = mat("Emblema_Cara", (0.5, 0.95, 1))
    caja_redonda("Marco", (0, 0, 0), (6.9, 0.34, 1.9), blanco, bevel=0.12)
    # aletas que salen por arriba hacia atrás (toque futurista)
    for s in (-1, 1):
        tubo("Aleta", [(s * 2.6, 0.0, 0.9), (s * 2.9, 0.1, 1.35), (s * 3.4, 0.35, 1.55)], 0.06, blanco, radio_fin=0.02)
    for lado, y in (("Pantalla", -0.172), ("Pantalla_Atras", 0.172)):
        bm = bmesh.new(); uv = bm.loops.layers.uv.new()
        W, H = 6.3, 1.45
        vs = [bm.verts.new((x, y, z)) for (x, z) in ((-W / 2, -H / 2), (W / 2, -H / 2), (W / 2, H / 2), (-W / 2, H / 2))]
        f = bm.faces.new(vs if y < 0 else list(reversed(vs)))
        for l in f.loops:
            u = (l.vert.co.x + W / 2) / W
            if y > 0: u = 1 - u                                   # desde adentro se lee igual
            l[uv].uv = (u, (l.vert.co.z + H / 2) / H)
        objeto(lado, bm, pant)
    # filo de luz alrededor de la pantalla (adelante y atrás)
    for y in (-0.175, 0.175):
        pts = []
        for i in range(41):
            a = 2 * math.pi * i / 40
            cx, cz = math.cos(a), math.sin(a)
            x = math.copysign(abs(cx) ** 0.25, cx) * 3.25; z = math.copysign(abs(cz) ** 0.25, cz) * 0.8
            pts.append((x, y, z))
        tubo("Luz", pts, 0.025, luz)
    # emblema redondo (sobresale por la derecha)
    em = torno("Emblema", [(0.0, -0.22), (0.95, -0.22), (1.12, -0.14), (1.15, 0.0), (1.12, 0.14), (0.95, 0.22), (0.0, 0.22)], blanco, seg=64)
    em.rotation_euler = (math.radians(90), 0, 0); em.location = (3.75, 0, 0.1)
    for y, nombre in ((-0.235, "Emblema_Cara"), (0.235, "Emblema_Cara_Atras")):
        d = torno(nombre, [(0.0, 0.0), (0.88, 0.0)], cara, seg=64)
        d.rotation_euler = (math.radians(90 if y < 0 else -90), 0, 0); d.location = (3.75, y, 0.1)
    for y in (-0.24, 0.24):
        r = torno("Luz", [(0.9, -0.02), (0.93, 0.0), (0.9, 0.02)], luz, seg=64)
        r.rotation_euler = (math.radians(90), 0, 0); r.location = (3.75, y, 0.1)
    exportar("Letrero_Mariposario")


def tira_texto():
    """Tira de texto para la pantalla LED (blanco sobre transparente, se repite sin cortes a lo largo).
    Tipografía Segoe UI Semibold (de la familia humanista de Frutiger, la del look Frutiger Aero de Windows)."""
    limpiar()
    fuente = None
    for ruta in ("C:/Windows/Fonts/seguisb.ttf", "C:/Windows/Fonts/segoeui.ttf"):
        if os.path.exists(ruta): fuente = bpy.data.fonts.load(ruta); break
    frases = ["BIENVENIDOS AL MARIPOSARIO", "JARDÍN DE MARIPOSAS DE CRISTAL", "GLOSSY HORIZONS"]
    blanco = mat("Blanco", (1, 1, 1))
    x, sep, H = 0.0, 1.4, 2.0
    piezas = []
    def mariposa_icono(x0):
        bpy.ops.import_scene.fbx(filepath=os.path.join(DIR_MOD, "Mariposa_Cristal.fbx"))
        obs = [o for o in bpy.context.selected_objects if o.type == 'MESH']
        for o in obs:
            o.data.materials.clear(); o.data.materials.append(blanco)
        bpy.context.view_layer.update()
        import mathutils
        mn = mathutils.Vector((1e9,) * 3); mx = -mn
        for o in obs:
            for c in o.bound_box:
                w = o.matrix_world @ mathutils.Vector(c)
                mn = mathutils.Vector(map(min, mn, w)); mx = mathutils.Vector(map(max, mx, w))
        tam = mx - mn
        # el modelo viene en ejes de Unity (Y arriba): se mira desde arriba en Blender = plano XY si Z es la normal
        esc = 1.25 / max(tam.x, tam.y if tam.y > tam.z else tam.z)
        raiz = bpy.data.objects.new("Icono", None); bpy.context.collection.objects.link(raiz)
        for o in obs:
            if o.parent is None: o.parent = raiz
        raiz.scale = (esc, esc, esc)
        bpy.context.view_layer.update()
        # que las alas queden de frente a la cámara (cámara mirando hacia -Z)
        if tam.z > tam.y:
            raiz.rotation_euler = (math.radians(-90), 0, 0)
        raiz.rotation_euler.z += math.radians(0)
        bpy.context.view_layer.update()
        mn = mathutils.Vector((1e9,) * 3); mx = -mn
        for o in obs:
            for c in o.bound_box:
                w = o.matrix_world @ mathutils.Vector(c)
                mn = mathutils.Vector(map(min, mn, w)); mx = mathutils.Vector(map(max, mx, w))
        raiz.location.x += x0 - mn.x; raiz.location.y += -(mn.y + mx.y) / 2 + H / 2
        bpy.context.view_layer.update()
        return mx.x - mn.x
    for i, fr in enumerate(frases):
        cu = bpy.data.curves.new("t%d" % i, 'FONT'); cu.body = fr
        if fuente: cu.font = fuente
        cu.size = 1.0; cu.align_x = 'LEFT'; cu.align_y = 'CENTER'; cu.space_character = 1.08
        ob = bpy.data.objects.new("t%d" % i, cu); bpy.context.collection.objects.link(ob)
        ob.data.materials.append(blanco)
        ob.location = (x + sep / 2, H / 2, 0)
        bpy.context.view_layer.update()
        x += sep + ob.dimensions.x
        x += mariposa_icono(x) + sep * 0.2
    L = x + sep / 2
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'SINGLE'; sc.display.shading.single_color = (1, 1, 1)
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = 4096; sc.render.resolution_y = int(round(4096 * H / L))
    sc.render.image_settings.color_mode = 'RGBA'
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = L
    cam.location = (L / 2, H / 2, 10); cam.rotation_euler = (0, 0, 0)
    sc.render.filepath = os.path.join(DIR_TEX, "T_TextoMariposario.png")
    bpy.ops.render.render(write_still=True)
    print("textura texto", L, H)


solo = sys.argv[sys.argv.index("--solo") + 1].split(",") if "--solo" in sys.argv else None
TODO = [mariposa, banca, jardinera, farol, placa, arco, nenufar, loto, pilon, letrero, tira_texto,
        mariposa_prisma, mariposa_mensajera, mariposa_cuarzo, deck, suelo, fondo_agua, textura_nenufar, fichas, placa_grande,
        flor_hibisco, flor_tulipan, flor_racimo, flor_margarita, planta_heliconia,
        banano, monstera, bebedero, vitrina_capullos, capullo, nebulizador, mariposa_dorada, cartel_capullos, ilustracion_capullo, cartel_capullo_3d]
for paso in TODO:
    if solo is None or paso.__name__ in solo: paso()
print("LISTO")

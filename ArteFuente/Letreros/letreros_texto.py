# Tiras de texto para las pantallas LED de los letreros de la piscina, el mirador y el parque (como la del mariposario:
# blanco sobre transparente, se repite sin cortes a lo largo). Tipografía Segoe UI Semibold, la humanista tipo Frutiger
# del look Frutiger Aero de Windows; entre frase y frase una estrellita (Segoe UI Symbol).
# Uso: blender -b --factory-startup --python ArteFuente/Letreros/letreros_texto.py
import bpy, os

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DIR_TEX = os.path.join(RAIZ, "Assets", "_Project", "Shared", "Textures", "Letreros")
os.makedirs(DIR_TEX, exist_ok=True)

LETREROS = {
    "Piscina": ["BIENVENIDOS A LA PISCINA AQUA", "AGUA CRISTALINA BAJO EL SOL", "GLOSSY HORIZONS"],
    "Mirador": ["BIENVENIDOS AL MIRADOR", "DELFINES Y OCÉANO CRISTALINO", "GLOSSY HORIZONS"],
    "Parque": ["BIENVENIDOS AL PARQUE", "LA FUENTE DEL PLANETA AZUL", "GLOSSY HORIZONS"],
}


def fuente(*rutas):
    for r in rutas:
        if os.path.exists(r): return bpy.data.fonts.load(r)
    return None


def tira(nombre, frases):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    f_texto = fuente("C:/Windows/Fonts/seguisb.ttf", "C:/Windows/Fonts/segoeui.ttf")
    f_simbolo = fuente("C:/Windows/Fonts/seguisym.ttf")
    blanco = bpy.data.materials.new("Blanco")
    x, sep, H = 0.0, 1.4, 2.0

    def poner(cuerpo, fnt, tam):
        nonlocal x
        cu = bpy.data.curves.new("t", 'FONT'); cu.body = cuerpo
        if fnt: cu.font = fnt
        cu.size = tam; cu.align_x = 'LEFT'; cu.align_y = 'CENTER'; cu.space_character = 1.08
        ob = bpy.data.objects.new("t", cu); bpy.context.collection.objects.link(ob)
        ob.data.materials.append(blanco)
        ob.location = (x, H / 2, 0)
        bpy.context.view_layer.update()
        x += ob.dimensions.x

    for fr in frases:
        x += sep / 2
        poner(fr, f_texto, 1.0)
        x += sep / 2
        poner("✦", f_simbolo or f_texto, 0.8)
    x += sep / 2
    L = x
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'SINGLE'; sc.display.shading.single_color = (1, 1, 1)
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = 4096; sc.render.resolution_y = int(round(4096 * H / L))
    sc.render.image_settings.color_mode = 'RGBA'
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = L
    cam.location = (L / 2, H / 2, 10)
    sc.render.filepath = os.path.join(DIR_TEX, "T_Texto%s.png" % nombre)
    bpy.ops.render.render(write_still=True)
    print("letrero", nombre, round(L, 2), sc.render.resolution_y)


for n, fr in LETREROS.items():
    tira(n, fr)

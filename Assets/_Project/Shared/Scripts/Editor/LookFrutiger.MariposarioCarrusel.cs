// Mariposario (parte 9): carrusel de imágenes, como el anillo de pantallas que gira en los centros de las ciudades de
// los juegos: un anillo de 10 pantallas curvas colgado en lo alto, sobre el estanque, que gira despacio hacia la
// derecha mostrando fondos de mariposas estilo Frutiger (Shared/Textures/Mariposario/Carrusel/Carrusel_01..10).
//   - Cada pantalla es un pedazo de cilindro con su imagen por fuera (recortada al centro para llenarla) y blanco
//     por dentro; arriba y abajo, aros blancos con una línea de luz aqua; cuatro cables cromados hasta la cúpula.
//   - Gira con GirarLento (está en EscenografiaEstatica.Moviles: no se marca estática).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;

public static partial class LookFrutiger
{
    const string CarpetaCarrusel = "Assets/_Project/Shared/Textures/Mariposario/Carrusel";

    static int CarruselImagenes(Transform g, Transform raiz)
    {
        var rutas = AssetDatabase.FindAssets("t:Texture2D", new[] { CarpetaCarrusel }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(r => r).ToArray();
        if (rutas.Length == 0) { Debug.LogWarning("[Mariposario] No hay imágenes en " + CarpetaCarrusel); return 0; }

        const float Radio = 5.6f, Alto = 2.7f, Y = 6.3f, Hueco = 0f;   // grande, bajo (se ve fácil) y con las imágenes pegadas
        int n = rutas.Length;
        float paso = 360f / n, arco = paso - Hueco;
        float largoArco = 2f * Mathf.PI * Radio * arco / 360f;
        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);

        var c = HP.Group("Carrusel_Imagenes", raiz, new Vector3(0f, Y, 0f));
        var gira = c.gameObject.AddComponent<GirarLento>();
        gira.gradosPorSegundo = -6f;                      // negativo: vista desde afuera, las imágenes pasan hacia la derecha

        for (int i = 0; i < n; i++)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutas[i]);
            var imp = AssetImporter.GetAtPath(rutas[i]) as TextureImporter;
            if (imp != null && (imp.wrapMode != TextureWrapMode.Clamp || imp.maxTextureSize < 2048))
            {
                imp.wrapMode = TextureWrapMode.Clamp; imp.maxTextureSize = 2048; imp.mipmapEnabled = true; imp.anisoLevel = 4;
                imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutas[i]);
            }
            // material propio de cada imagen, recortada al centro para llenar la pantalla (sin franjas)
            var m = MaterialNuevo($"{CarpetaMatsMariposario}/Carrusel_{i + 1:00}.mat", "Universal Render Pipeline/Unlit");
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
            float aspPantalla = largoArco / Alto, aspImagen = tex != null ? tex.width / (float)tex.height : aspPantalla;
            if (aspImagen > aspPantalla) { m.SetTextureScale("_BaseMap", new Vector2(aspPantalla / aspImagen, 1f)); m.SetTextureOffset("_BaseMap", new Vector2((1f - aspPantalla / aspImagen) * 0.5f, 0f)); }
            else { m.SetTextureScale("_BaseMap", new Vector2(1f, aspImagen / aspPantalla)); m.SetTextureOffset("_BaseMap", new Vector2(0f, (1f - aspImagen / aspPantalla) * 0.5f)); }
            EditorUtility.SetDirty(m);

            float a0 = i * paso + Hueco * 0.5f;
            Banda(c, $"Pantalla_{i + 1:00}", Radio, a0, arco, 0f, Alto, m, true);
            Banda(c, $"Reverso_{i + 1:00}", Radio - 0.03f, a0, arco, 0f, Alto, blanco, false);
        }
        // aros blancos arriba y abajo, con una línea de luz aqua
        foreach (var (y0, y1, mat, r) in new (float, float, Material, float)[]
                 {
                     (-0.16f, 0f, blanco, Radio + 0.02f), (Alto, Alto + 0.16f, blanco, Radio + 0.02f),
                     (-0.07f, -0.03f, HP.mAqua, Radio + 0.05f), (Alto + 0.03f, Alto + 0.07f, HP.mAqua, Radio + 0.05f),
                 })
        {
            Banda(c, "Aro", r, 0f, 360f, y0, y1, mat, true);
            Banda(c, "Aro_Dentro", r - 0.06f, 0f, 360f, y0, y1, mat, false);
        }
        // cables hasta la cúpula
        float techo = Mathf.Sqrt(RadioMariposario * RadioMariposario - Radio * Radio) - 0.3f;
        float largo = techo - (Y + Alto + 0.16f);
        for (int k = 0; k < 4; k++)
        {
            var p = HP.Ring(45f + 90f * k, Radio);
            HP.Prim(PrimitiveType.Cylinder, "Cable", c, new Vector3(p.x, Alto + 0.16f + largo * 0.5f, p.z), new Vector3(0.025f, largo * 0.5f, 0.025f), HP.mChrome, null, false);
        }
        foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return n;
    }

    /// <summary>Pedazo de cilindro (de "desde" grados, "arco" grados de largo) entre las alturas y0 y y1. "afuera" =
    /// la cara mira hacia afuera (U crece con el ángulo: se lee bien desde afuera); si no, mira hacia adentro.</summary>
    static void Banda(Transform padre, string nombre, float radio, float desde, float arco, float y0, float y1, Material mat, bool afuera)
    {
        int pasos = Mathf.Max(6, Mathf.CeilToInt(arco / 3f));
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= pasos; i++)
        {
            float a = desde + arco * i / pasos;
            var p = HP.Ring(a, radio);
            v.Add(new Vector3(p.x, y0, p.z)); v.Add(new Vector3(p.x, y1, p.z));
            float u = i / (float)pasos;
            uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, 1f));
            if (i < pasos) { int b = i * 2; t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 }); }
        }
        // que la cara mire hacia donde se pidió
        var n0 = Vector3.Cross(v[1] - v[0], v[2] - v[0]);
        var radial = new Vector3(v[0].x, 0f, v[0].z);
        if ((Vector3.Dot(n0, radial) > 0f) != afuera) t.Reverse();
        var malla = new Mesh { name = nombre };
        malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(t, 0);
        malla.RecalculateNormals(); malla.RecalculateBounds();
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }
}

public static partial class LookFrutiger
{
    /// <summary>Huella de todo lo que arma el mariposario: la versión más la fecha del archivo más reciente entre sus
    /// scripts de editor, sus modelos, sus texturas y su shader. Si algo cambia, al dar Play se rehace solo.</summary>
    static string HuellaMariposario()
    {
        long ultimo = 0;
        void Mirar(string carpeta, string patron, bool sub)
        {
            if (!System.IO.Directory.Exists(carpeta)) return;
            foreach (var a in System.IO.Directory.GetFiles(carpeta, patron, sub ? System.IO.SearchOption.AllDirectories : System.IO.SearchOption.TopDirectoryOnly))
                if (!a.EndsWith(".meta")) ultimo = System.Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        }
        Mirar("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Mariposario*.cs", false);
        Mirar("Assets/_Project/Shared/Models/Mariposario", "*", false);
        Mirar("Assets/_Project/Shared/Textures/Mariposario", "*", true);
        Mirar("Assets/_Project/Shared/Textures", "T_*Mariposario*", false);
        return VersionMariposario + "_" + (ultimo / System.TimeSpan.TicksPerSecond).ToString("x");
    }
}

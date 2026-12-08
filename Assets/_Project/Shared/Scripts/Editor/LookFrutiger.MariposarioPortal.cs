// Mariposario (parte 4): portal de la entrada. Lo llama LookFrutiger.Mariposario.
//   - Las columnas cromadas se cambian por dos pilones blancos con franjas de luz y un orbe arriba (Pilon_Mariposario.fbx).
//   - El rectángulo aqua se cambia por un letrero (Letrero_Mariposario.fbx): marco blanco con aletas, pantalla LED por
//     los dos lados con el texto que se desplaza a la izquierda (shader Glossy/LetreroLED + T_TextoMariposario, en
//     Segoe UI, la tipografía humanista tipo Frutiger del look Frutiger Aero) y un emblema redondo a la derecha
//     con una mariposa de cristal posada que abre y cierra las alas.
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    static Vector3 DomoMariposario(float phiDeg, float elDeg, float r)
    {
        float p = phiDeg * Mathf.Deg2Rad, e = elDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(e) * Mathf.Cos(p), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(p)) * r;
    }

    static Renderer PiezaExacta(GameObject go, string nombre)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.name == nombre) return r;
        return null;
    }

    static bool PortalEntrada(Transform g, Transform raiz)
    {
        var mPilon = ModeloMariposario("Pilon_Mariposario");
        var mLetrero = ModeloMariposario("Letrero_Mariposario");
        var mMariposa = ModeloMariposario("Mariposa_Cristal");
        if (mPilon == null || mLetrero == null) return false;

        var inv = g.Find("Invernadero");
        if (inv != null)
            foreach (Transform t in inv)
                if (t.name == "Letrero" || t.name == "Columna_Entrada") t.gameObject.SetActive(false);

        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);
        var orbe = Cristal("Mariposario_Farol", new Color(0.55f, 1f, 0.95f), 0.6f, 1.4f);
        var cara = Cristal("Mariposario_Emblema", new Color(0.45f, 0.9f, 1f), 0.45f, 0.6f);
        var led = MaterialLetrero();
        var p = HP.Group("Portal_Entrada", raiz, Vector3.zero);

        // pilones
        foreach (var s in new[] { -1f, 1f })
        {
            var pos = DomoMariposario(s * 15f, 0f, RadioMariposario + 0.2f);
            var pl = HP.Group("Pilon", p, pos);
            pl.localRotation = Quaternion.LookRotation(new Vector3(pos.x, 0f, pos.z).normalized, Vector3.up);
            Instanciar(mPilon, pl, Vector3.zero, 0f, 1f, n => n.StartsWith("Luz") ? HP.mAqua : n.StartsWith("Orbe") ? orbe : n.StartsWith("Base") || n.StartsWith("Remate") ? HP.mChrome : blanco);
            var col = pl.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 3.5f, 0f); col.radius = 0.55f; col.height = 7f;
        }

        // letrero (mira hacia afuera, +X), en el lugar del rectángulo anterior
        float giro = GiroFrente(mLetrero, go =>
        {
            var a = PiezaExacta(go, "Pantalla"); var b = PiezaExacta(go, "Pantalla_Atras");
            return a != null && b != null ? a.bounds.center - b.bounds.center : Vector3.zero;
        });
        var lt = HP.Group("Letrero", p, DomoMariposario(0f, 24f, RadioMariposario - 0.2f) + Vector3.up * 1.4f);
        lt.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
        var inst = Instanciar(mLetrero, lt, Vector3.zero, giro, 1f, n =>
            n.StartsWith("Pantalla") ? led : n.StartsWith("Emblema_Cara") ? cara : n.StartsWith("Luz") ? HP.mAqua : blanco);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // mariposa posada en el emblema (una por cada cara)
        var emblema = PiezaExacta(inst, "Emblema");
        if (emblema != null && mMariposa != null)
        {
            var azul = Cristal("Mariposa_Cristal_Azul", new Color(0.12f, 0.40f, 1.00f), 0.72f, 0.3f);
            float giroMariposa = GiroFrente(mMariposa, go => CentroHorizontal(go, "Cabeza") - CentroHorizontal(go, "Cuerpo"));
            var centroEmblema = lt.InverseTransformPoint(emblema.bounds.center);
            foreach (var lado in new[] { 1f, -1f })
            {
                var gm = HP.Group(lado > 0 ? "Emblema_Frente" : "Emblema_Atras", lt, centroEmblema + Vector3.forward * (0.34f * lado));
                Mariposa(gm, mMariposa, giroMariposa, "Mariposa_Emblema", Vector3.zero, 0f, 1f, _ => azul, Vector3.zero);
                var m = gm.Find("Mariposa_Emblema");
                // cuerpo vertical (cabeza arriba) y alas abiertas de cara a quien mira el letrero
                m.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward * lado);
                m.localScale = Vector3.one * 2.3f;
                var vuelo = m.GetComponent<MariposaCristal>();
                vuelo.posada = true; vuelo.aleteo = 0.3f; vuelo.amplitudAleteo = 50f;
            }
        }
        return true;
    }

    static Material MaterialLetrero()
    {
        const string rutaTex = "Assets/_Project/Shared/Textures/T_TextoMariposario.png";
        var imp = AssetImporter.GetAtPath(rutaTex) as TextureImporter;
        if (imp != null && (imp.maxTextureSize < 4096 || !imp.alphaIsTransparency || imp.wrapModeU != TextureWrapMode.Repeat))
        {
            imp.maxTextureSize = 4096; imp.alphaIsTransparency = true; imp.wrapModeU = TextureWrapMode.Repeat; imp.wrapModeV = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex);
        var m = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposario_LetreroLED.mat", "Glossy/LetreroLED");
        if (m == null) return HP.mAqua;
        m.SetTexture("_Texto", tex);
        // la pantalla mide 6.3 x 1.45 m: se ve el pedazo de la tira que tiene esa misma proporción
        float aspectoTira = tex != null ? tex.width / (float)tex.height : 17.7f;
        m.SetFloat("_Repetir", (6.3f / 1.45f) / aspectoTira);
        EditorUtility.SetDirty(m);
        return m;
    }
}

public static partial class LookFrutiger
{
    // ------------------------------------------------------------------ placas informativas
    /// <summary>Placas grandes (Placa_Info_Grande.fbx, misma forma que las chicas). Su pantalla muestra una ventanita de
    /// la Mariposapedia con la mariposa en 3D; con E se abre la Mariposapedia completa (MariposapediaPlaca).</summary>
    static int PlacasInformativas(Transform padre, System.Collections.Generic.List<(Vector2 p, float r)> ocupados, Material blanco)
    {
        var modelo = ModeloMariposario("Placa_Info_Grande");
        if (modelo == null) return 0;
        var datos = CrearDatosMariposapedia(padre.parent != null ? padre.parent : padre);
        var vidrio = Cristal("Mariposario_Pantalla", new Color(0.35f, 0.9f, 1f), 0.75f, 0.9f);
        float giro = GiroFrente(modelo, go => -AltoHorizontal(go, "Marco"));

        // dos en el anillo del estanque (mirando al agua); las de la entrada se quitaron para no amontonar
        var lugares = new (Vector3 pos, Vector3 mira)[]
        {
            (HP.Ring(100f, 9.9f), -HP.Ring(100f, 1f)), (HP.Ring(260f, 9.9f), -HP.Ring(260f, 1f)),
        };
        int n = 0;
        foreach (var (pos, mira) in lugares)
        {
            var pl = HP.Group("Placa_Info", padre, pos);
            pl.localRotation = Quaternion.LookRotation(mira, Vector3.up);
            var inst = Instanciar(modelo, pl, Vector3.zero, giro, 1f, nom => nom.StartsWith("Pantalla") ? vidrio : nom.StartsWith("Luz") ? HP.mAqua : blanco);
            var col = pl.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, 0f); col.size = new Vector3(2.05f, 2.2f, 0.7f);
            ocupados.Add((Plano(pos), 1.3f));

            // lienzo sobre la cara frontal de la pantalla
            var pantalla = PiezaExacta(inst, "Pantalla");
            if (pantalla == null) continue;
            // la pantalla es una caja delgada (redondeada): se usan sus límites reales en su propio espacio. El eje más
            // delgado es la normal; de los otros dos, el que más apunta hacia arriba es "arriba".
            var mf = pantalla.GetComponent<MeshFilter>();
            var frente = pl.forward;
            var lb = mf.sharedMesh.bounds;
            var tr = pantalla.transform;
            var ejes = new[] { tr.TransformVector(new Vector3(lb.size.x, 0f, 0f)), tr.TransformVector(new Vector3(0f, lb.size.y, 0f)), tr.TransformVector(new Vector3(0f, 0f, lb.size.z)) };
            int fino = 0; for (int i = 1; i < 3; i++) if (ejes[i].magnitude < ejes[fino].magnitude) fino = i;
            int e1 = (fino + 1) % 3, e2 = (fino + 2) % 3;
            int eArriba = Mathf.Abs(Vector3.Dot(ejes[e1].normalized, Vector3.up)) > Mathf.Abs(Vector3.Dot(ejes[e2].normalized, Vector3.up)) ? e1 : e2;
            int eAncho = eArriba == e1 ? e2 : e1;
            var mejorN = ejes[fino].normalized; if (Vector3.Dot(mejorN, frente) < 0f) mejorN = -mejorN;
            var arriba = ejes[eArriba].normalized; if (Vector3.Dot(arriba, Vector3.up) < 0f) arriba = -arriba;
            var centro = tr.TransformPoint(lb.center) + mejorN * (ejes[fino].magnitude * 0.5f);
            float ancho = ejes[eAncho].magnitude * 0.96f, alto = ejes[eArriba].magnitude * 0.94f;
            var raizPantalla = new GameObject("Pantalla_Mariposapedia").transform;
            raizPantalla.SetParent(pl, true);
            raizPantalla.SetPositionAndRotation(centro + mejorN * 0.004f, Quaternion.LookRotation(-mejorN, arriba));
            var placa = raizPantalla.gameObject.AddComponent<MariposapediaPlaca>();
            placa.datos = datos;
            placa.tamano = new Vector2(ancho * 0.97f, alto * 0.97f);
            n++;
        }
        return n;
    }
}

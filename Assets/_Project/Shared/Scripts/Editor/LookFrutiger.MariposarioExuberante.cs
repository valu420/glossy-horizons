// Mariposario (parte 7): menos plano y más bonito. Lo llama LookFrutiger.Mariposario después de la vegetación.
//   - Pasto: el mismo pasto natural de la isla (PastoDenso) crece dentro del mariposario, sobre el suelo y las
//     lomas, sin meterse en caminos, arroyos, pozas, camas ni bajo el mobiliario.
//   - Heliconias (Planta_Heliconia.fbx): matas tropicales de hojas-remo enormes con flores colgantes rojas, junto
//     al vidrio y entre las lomas. Dan altura y frondosidad sin tapar como un árbol.
//   - Orbes colgantes: esferas de vidrio (terrarios) colgadas de la cúpula con un cable cromado, con flores dentro.
//   - Arcos en flor: los arcos blancos del camino se cubren de racimos de flores (como buganvillas); en algunos se
//     posan las mariposas.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const string NombrePastoMariposario = "Pasto_Mariposario";

    static void Exuberante(Transform g, Transform raiz, Transform plantas, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        var suelo = MaterialTexturaMariposario("Mariposario_SueloHojas", "T_SueloMariposario.png", null, 0.18f, new Color(1.12f, 1.18f, 1.05f));
        int helis = Heliconias(g, plantas, ocupados, azar);
        int orbes = CarruselImagenes(g, raiz);                 // antes había orbes colgantes; ahora el carrusel de imágenes
        int arcos = ArcosEnFlor(raiz, azar);
        int celdas = PastoMariposario(g, raiz, ocupados);
        Debug.Log($"[Mariposario] {helis} heliconias, carrusel de {orbes} imágenes, {arcos} racimos en los arcos, pasto en {celdas} m².");
    }

    // ------------------------------------------------------------------ flores (materiales compartidos)
    static Material MaterialFlor(string nombre, Material a, Material b)
    {
        if (nombre.StartsWith("Petalo2")) return b;
        if (nombre.StartsWith("Petalo")) return a;
        if (nombre.StartsWith("Centro")) return HP.Candy("Flor_Centro", new Color(1f, 0.8f, 0.12f), 0.7f);
        if (nombre.StartsWith("Hoja")) return HP.Candy("Flor_Hoja", new Color(0.18f, 0.6f, 0.13f), 0.8f);
        return HP.Candy("Flor_Tallo", new Color(0.26f, 0.58f, 0.15f), 0.6f);
    }

    /// <summary>Solo la corola de una flor (sin tallo ni hojas), centrada en "pos" (local a "padre") y de "tam" de alto.</summary>
    static GameObject CabezaFlor(GameObject modelo, Transform padre, Vector3 pos, float tam, Material a, Material b, float giro)
    {
        var go = Instanciar(modelo, padre, Vector3.zero, giro, 1f, n => MaterialFlor(n, a, b));
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            if (r.name.StartsWith("Tallo") || r.name.StartsWith("Hoja")) Object.DestroyImmediate(r.gameObject);
        var bnd = Limites(go);
        if (bnd.size.y > 1e-3f) go.transform.localScale *= tam / Mathf.Max(bnd.size.y, Mathf.Max(bnd.size.x, bnd.size.z));
        bnd = Limites(go);
        go.transform.position += padre.TransformPoint(pos) - bnd.center;
        return go;
    }

    // ------------------------------------------------------------------ heliconias
    static int Heliconias(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        var modelo = ModeloMariposario("Planta_Heliconia");
        if (modelo == null) return 0;
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var hoja = HP.Candy("Heliconia_Hoja", new Color(0.09f, 0.48f, 0.12f), 0.9f);
        var tallo = HP.Candy("Flor_Tallo", new Color(0.26f, 0.58f, 0.15f), 0.6f);
        var bractea = HP.Candy("Heliconia_Bractea", new Color(1f, 0.16f, 0.1f), 0.92f);
        var punta = HP.Candy("Heliconia_Punta", new Color(1f, 0.85f, 0.15f), 0.9f);
        var cauces = new List<List<Vector2>>();
        foreach (var c in CaucesArroyos) { var l = CurvaSuave(c, 10); l.Add(c[c.Length - 1]); cauces.Add(l); }
        bool Libre(Vector2 p)
        {
            float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(ang, 0f)) < 18f || Mathf.Abs(Mathf.DeltaAngle(ang, 180f)) < 24f) return false;   // entrada y cascada
            foreach (var cauce in cauces) if (DistanciaALinea(p, cauce) < AnchoArroyo * 0.5f + 1.2f) return false;
            foreach (var (q, rq) in ocupados) if ((q - p).magnitude < rq * 0.7f + 1.0f) return false;
            return true;
        }
        int n = 0;
        var lugares = new List<Vector2>();
        for (float a = 8f; a < 360f; a += 24f) { var r = HP.Ring(a + Az(-6f, 6f), Az(19.4f, 20.4f)); lugares.Add(new Vector2(r.x, r.z)); }
        for (int i = 0; i < 30; i++) { var r = HP.Ring(Az(0f, 360f), Az(12.5f, 18f)); lugares.Add(new Vector2(r.x, r.z)); }
        int extra = 0;
        foreach (var p in lugares)
        {
            bool interior = p.magnitude < 19f;
            if (interior && extra >= 6) continue;
            if (!Libre(p)) continue;
            var go = Instanciar(modelo, padre, new Vector3(p.x, 0.03f + AlturaLomas(p), p.y), Az(0f, 360f), 1f, nom =>
                nom.StartsWith("Hoja") ? hoja : nom.StartsWith("Bractea") ? bractea : nom.StartsWith("Punta") ? punta : tallo);
            AjustarAltura(go, interior ? Az(1.8f, 2.2f) : Az(2.1f, 2.7f));
            if (!MeterEnCupula(go, g.position, RadioMariposario - 0.6f)) { Object.DestroyImmediate(go); continue; }
            ocupados.Add((p, 1.4f));
            if (interior) extra++;
            n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ orbes colgantes
    static int OrbesColgantes(Transform g, Transform raiz, System.Random azar)
    {
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var vidrio = Cristal("Mariposario_OrbeTerrario", new Color(0.78f, 0.96f, 1f), 0.2f, 0.12f);
        var tierra = HP.Candy("Mariposario_Tierra", new Color(0.22f, 0.15f, 0.10f), 0.1f);
        var flores = new[] { ModeloMariposario("Flor_Racimo"), ModeloMariposario("Flor_Margarita"), ModeloMariposario("Flor_Tulipan") };
        var colores = new[]
        {
            (HP.Candy("Flor_Petalo_Rosa", new Color(1f, 0.52f, 0.76f), 0.9f), HP.Candy("Flor_Petalo_Crema", new Color(1f, 0.95f, 0.75f), 0.9f)),
            (HP.Candy("Flor_Petalo_Naranja", new Color(1f, 0.45f, 0.08f), 0.9f), HP.Candy("Flor_Petalo_Amarillo", new Color(1f, 0.82f, 0.12f), 0.9f)),
            (HP.Candy("Flor_Petalo_Lila", new Color(0.75f, 0.55f, 1f), 0.9f), HP.Candy("Flor_Petalo_Blanco", Color.white, 0.9f)),
        };
        var gO = HP.Group("Orbes_Colgantes", raiz, Vector3.zero);
        int n = 0;
        for (int i = 0; i < 9; i++)
        {
            float ang = i * 40f + 15f + Az(-8f, 8f), r = 6.5f + (i % 3) * 3.6f + Az(-0.6f, 0.6f);
            float rad = Az(0.55f, 0.85f);
            float techo = Mathf.Sqrt(RadioMariposario * RadioMariposario - r * r);
            float h = Mathf.Min(Az(5.2f, 8.2f), techo - 2.4f);
            var o = HP.Group("Orbe", gO, HP.Ring(ang, r, h));
            var esfera = HP.Prim(PrimitiveType.Sphere, "Vidrio", o, Vector3.zero, Vector3.one * rad * 2f, vidrio, null, false);
            esfera.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            HP.Prim(PrimitiveType.Cylinder, "Aro", o, Vector3.zero, new Vector3(rad * 2.03f, 0.012f, rad * 2.03f), HP.mChrome, null, false);
            HP.Prim(PrimitiveType.Sphere, "Remate", o, Vector3.up * rad, Vector3.one * 0.12f, HP.mChrome, null, false);
            HP.Prim(PrimitiveType.Cylinder, "Tierra", o, Vector3.up * (-rad * 0.5f), new Vector3(rad * 1.6f, 0.04f, rad * 1.6f), tierra, null, false);
            // cable hasta el vidrio de la cúpula
            float largo = Mathf.Max(0.5f, techo - 0.2f - (h + rad));
            HP.Prim(PrimitiveType.Cylinder, "Cable", o, Vector3.up * (rad + largo * 0.5f), new Vector3(0.018f, largo * 0.5f, 0.018f), HP.mChrome, null, false);
            // flores dentro
            var (ca, cb) = colores[i % colores.Length];
            for (int k = 0; k < 3; k++)
            {
                var m = flores[(i + k) % flores.Length];
                if (m == null) continue;
                var f = Instanciar(m, o, Vector3.zero, Az(0f, 360f), 1f, nom => MaterialFlor(nom, ca, cb));
                AjustarAltura(f, rad * Az(0.75f, 0.95f));
                f.transform.localPosition = new Vector3(Az(-0.25f, 0.25f) * rad, -rad * 0.48f, Az(-0.25f, 0.25f) * rad);
            }
            n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ arcos en flor
    static int ArcosEnFlor(Transform raiz, System.Random azar)
    {
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var racimo = ModeloMariposario("Flor_Racimo");
        if (racimo == null) return 0;
        var paleta = new[]
        {
            (HP.Candy("Flor_Petalo_Magenta", new Color(1f, 0.2f, 0.55f), 0.9f), HP.Candy("Flor_Petalo_Rosa", new Color(1f, 0.52f, 0.76f), 0.9f)),
            (HP.Candy("Flor_Petalo_Rosa", new Color(1f, 0.52f, 0.76f), 0.9f), HP.Candy("Flor_Petalo_Blanco", Color.white, 0.9f)),
            (HP.Candy("Flor_Petalo_Lila", new Color(0.75f, 0.55f, 1f), 0.9f), HP.Candy("Flor_Petalo_Magenta", new Color(1f, 0.2f, 0.55f), 0.9f)),
        };
        var hoja = HP.Candy("Flor_Hoja", new Color(0.18f, 0.6f, 0.13f), 0.8f);
        var muebles = raiz.Find("Mobiliario");
        if (muebles == null) return 0;
        int n = 0, a = 0;
        foreach (Transform arco in muebles)
        {
            if (arco.name != "Arco" || arco.childCount == 0) continue;
            var inst = arco.GetChild(0);
            float s = inst.localScale.x;                           // ancho / 3
            var (ca, cb) = paleta[a++ % paleta.Length];
            var puntos = new List<Vector3>();
            for (float t = 0f; t <= 180.01f; t += 11f)
                puntos.Add(new Vector3(1.5f * s * Mathf.Cos(t * Mathf.Deg2Rad), 1.9f + 1.5f * Mathf.Sin(t * Mathf.Deg2Rad), 0f));
            foreach (var lado in new[] { -1f, 1f })
                for (float y = 0.5f; y < 1.9f; y += 0.42f) puntos.Add(new Vector3(lado * 1.5f * s, y, 0f));
            int k = 0;
            foreach (var p in puntos)
            {
                var desv = new Vector3(0f, Az(-0.05f, 0.05f), (k % 2 == 0 ? 1f : -1f) * Az(0.05f, 0.12f));
                var cab = CabezaFlor(racimo, arco, p + desv, Az(0.22f, 0.32f), k % 3 == 0 ? cb : ca, k % 3 == 0 ? ca : cb, Az(0f, 360f));
                foreach (var r in cab.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // hojitas entre las flores
                var h = HP.Prim(PrimitiveType.Sphere, "Hojita", arco, p - desv * 1.4f, new Vector3(0.18f, 0.035f, 0.1f), hoja, new Vector3(Az(0f, 360f), Az(0f, 360f), Az(0f, 360f)), false);
                h.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // en algunas se posan las mariposas
                if (k % 3 == 1)
                {
                    var pos = new GameObject("Posadero").transform;
                    pos.SetParent(cab.transform, false);
                    pos.position = Limites(cab).center + Vector3.up * 0.12f;
                    pos.gameObject.AddComponent<FlorPosadero>();
                }
                k++; n++;
            }
        }
        return n;
    }

    // ------------------------------------------------------------------ pasto
    static int PastoMariposario(Transform g, Transform raiz, List<(Vector2 p, float r)> ocupados)
    {
        var mata = AssetDatabase.LoadAssetAtPath<Mesh>(RutaMallaPasto);
        var mat = AssetDatabase.LoadAssetAtPath<Material>($"{CarpetaMateriales}/M_PastoNatural.mat");
        if (mata == null || mat == null) { Debug.LogWarning("[Mariposario] Falta el pasto natural de la isla (malla o material)."); return 0; }
        var cauces = new List<List<Vector2>>();
        foreach (var c in CaucesArroyos) { var l = CurvaSuave(c, 10); l.Add(c[c.Length - 1]); cauces.Add(l); }
        var finesCauces = new List<Vector2>();
        foreach (var c in CaucesArroyos) finesCauces.Add(c[c.Length - 1]);
        bool Libre(Vector2 p)
        {
            float r = p.magnitude;
            if (r < RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f + 0.45f || r > RadioMariposario - 0.6f) return false;
            if (p.x > 0f && Mathf.Abs(p.y) < AnchoEntradaMariposario * 0.5f + 0.55f) return false;
            foreach (var cauce in cauces) if (DistanciaALinea(p, cauce) < AnchoArroyo * 0.5f + 0.3f) return false;
            foreach (var f in finesCauces) if ((p - f).magnitude < RadioPoza + 0.4f) return false;
            if ((p - new Vector2(-13.4f, 0f)).magnitude < 4.4f || (p.x < -14f && Mathf.Abs(p.y) < 7.5f)) return false;   // cascada
            foreach (var (q, rq) in ocupados) if (rq >= 0.6f && (rq < 1.35f || rq >= 2.8f) && (q - p).magnitude < rq * 0.8f + (rq >= 2.8f ? 0.4f : 0f)) return false;   // mobiliario, plazas
            return true;
        }
        var v = new List<Vector3>(); var t = new List<int>();
        const float Celda = 1f;
        int celdas = 0;
        for (float x = -RadioMariposario; x < RadioMariposario; x += Celda)
            for (float z = -RadioMariposario; z < RadioMariposario; z += Celda)
            {
                var c = new Vector2(x + Celda * 0.5f, z + Celda * 0.5f);
                if (!Libre(c)) continue;
                int k = v.Count;
                foreach (var q in new[] { new Vector2(x, z), new Vector2(x + Celda, z), new Vector2(x + Celda, z + Celda), new Vector2(x, z + Celda) })
                    v.Add(g.TransformPoint(new Vector3(q.x, 0.06f + AlturaLomas(q), q.y)));
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                celdas++;
            }
        if (celdas == 0) return 0;
        var malla = new Mesh { name = "Suelo_Pasto_Mariposario", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        malla.SetVertices(v); malla.SetTriangles(t, 0); malla.RecalculateBounds();
        var go = new GameObject(NombrePastoMariposario);
        go.transform.SetParent(raiz, false);
        var pd = go.AddComponent<PastoDenso>();
        pd.suelo = malla; pd.mata = mata; pd.material = mat;
        pd.densidad = 8f; pd.escala = new Vector2(0.55f, 0.95f); pd.distancia = 60f;
        pd.Generar();
        return celdas;
    }
}

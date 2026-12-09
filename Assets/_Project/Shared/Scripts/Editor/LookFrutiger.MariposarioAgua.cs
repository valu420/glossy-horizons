// Mariposario (parte 2): colisiones, puente alrededor del árbol y cascada. Lo llama LookFrutiger.Mariposario.
//   - Colisiones: las primitivas "Cylinder" traen un CapsuleCollider; en piezas anchas y bajas (borde del estanque,
//     isla, borde del pozo) esa cápsula es en realidad una ESFERA enorme e invisible sobre la que uno se sube.
//     Se cambian por la forma real (MeshCollider). Las piezas ocultas (reemplazadas por modelos) pierden su collider.
//     Muretes invisibles sobre el borde del estanque para no caminar sobre el agua sin querer.
//   - Puente: el árbol de cristal pasa al centro del estanque y el puente lo rodea con un anillo elevado:
//     rampa desde la entrada (+X) -> anillo alrededor del árbol -> rampa hacia la cascada (-X).
//     Deck perla con costados blancos, barandas de vidrio con pasamanos cromado y filo de luz aqua.
//   - Cascada: la lámina de vidrio se cambia por agua que cae de verdad (shader Glossy/CascadaAgua sobre una
//     cortina curva que sigue la caída), con hilos de agua delante, rocío, salpicaduras, espuma y neblina.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const float AlturaAnilloPuente = 1.4f, RadioAnilloPuente = 3.6f, AnchoPuente = 2.0f, GrosorPuente = 0.22f;
    const float FinRampa = 4.2f;   // la rampa termina apenas dentro del anillo, 1 cm más abajo (sin parpadeo entre las dos superficies)

    // ------------------------------------------------------------------ colisiones
    static int ArreglarColisiones(Transform g, Transform excluir)
    {
        int n = 0;
        var centro = g.position;
        var piso = g.Find("Piso");
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
        {
            if (c == null || c.transform.IsChildOf(excluir) || (piso != null && c.transform == piso)) continue;
            var p = c.transform.position;
            if (new Vector2(p.x - centro.x, p.z - centro.z).magnitude > RadioMariposario + 1f || p.y > centro.y + 20f) continue;
            var r = c.GetComponent<Renderer>();
            // pieza oculta o apagada (fue reemplazada por un modelo): su collider ya no corresponde a nada visible
            if (r != null && (!r.enabled || !c.gameObject.activeInHierarchy))
            { Object.DestroyImmediate(c); n++; continue; }
            // cápsula de una primitiva Cylinder: se cambia por la forma real del cilindro
            if (c is CapsuleCollider && c.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Cylinder"))
            {
                var go = c.gameObject;
                Object.DestroyImmediate(c);
                go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                n++;
            }
        }
        return n;
    }

    // ------------------------------------------------------------------ puente
    static void PuenteArbol(Transform g, Transform raiz, Material deck, Material blanco)
    {
        var viejo = g.Find("Puente");
        if (viejo != null) viejo.gameObject.SetActive(false);
        var arbol = g.Find("Arbol_Cristal");
        if (arbol != null)
        {
            arbol.localPosition = new Vector3(0f, 0.45f, 0f);                      // al centro de la isla
            arbol.localScale = Vector3.one * 0.7f;                                 // más bajito: deja ver el carrusel de imágenes
            var tronco = arbol.Find("Tronco");
            if (tronco != null && tronco.GetComponent<Collider>() == null) tronco.gameObject.AddComponent<CapsuleCollider>();
        }

        var p = HP.Group("Puente_Arbol", raiz, Vector3.zero);
        var baranda = Cristal("Mariposario_Baranda", new Color(0.6f, 0.95f, 1f), 0.3f, 0.1f);

        // anillo elevado alrededor del árbol
        var anillo = new List<Vector3>();
        for (int i = 0; i < 72; i++) anillo.Add(HP.Ring(i * 5f, RadioAnilloPuente, AlturaAnilloPuente));
        Losa(p, "Anillo", anillo, true, deck, blanco);

        // rampas: suben suave sobre el camino (se puede pisar de costado) y más decidido al pasar el borde del estanque
        var perfil = new[] { new Vector2(8.9f, 0.075f), new Vector2(7.75f, 0.16f), new Vector2(6.85f, 0.27f), new Vector2(6.4f, 0.56f),
                             new Vector2(5.0f, 1.05f), new Vector2(FinRampa, AlturaAnilloPuente - 0.01f) };
        foreach (var s in new[] { 1f, -1f })
        {
            var rampa = new List<Vector3>();
            for (float x = 8.9f; x >= FinRampa - 0.001f; x -= 0.1f) rampa.Add(new Vector3(s * x, Perfil(perfil, x), 0f));
            Losa(p, s > 0 ? "Rampa_Entrada" : "Rampa_Cascada", rampa, false, deck, blanco);
            // barandas solo en la parte alta (abajo se cruza de costado desde el camino)
            float xFin = Mathf.Sqrt((RadioAnilloPuente + AnchoPuente * 0.5f) * (RadioAnilloPuente + AnchoPuente * 0.5f) - AnchoPuente * AnchoPuente * 0.25f);
            foreach (var lado in new[] { -1f, 1f })
            {
                var l = new List<Vector3>();
                for (float x = 6.6f; x >= xFin; x -= 0.25f) l.Add(new Vector3(s * x, Perfil(perfil, x), lado * (AnchoPuente * 0.5f - 0.05f)));
                l.Add(new Vector3(s * xFin, AlturaAnilloPuente, lado * (AnchoPuente * 0.5f - 0.05f)));
                Baranda(p, l, false, baranda);
                var luz = new List<Vector3>();
                for (float x = 8.9f; x >= xFin; x -= 0.25f) luz.Add(new Vector3(s * x, Perfil(perfil, x), lado * (AnchoPuente * 0.5f - 0.04f)));
                Franja(p, "Luz_Rampa", luz, false, 0.05f, 0f, 0.008f, HP.mAqua);
            }
            // pilares bajo la rampa
            foreach (var x in new[] { 5.4f, 4.4f })
                foreach (var z in new[] { -0.6f, 0.6f })
                {
                    float y = Perfil(perfil, x) - GrosorPuente;
                    HP.Prim(PrimitiveType.Cylinder, "Pilar", p, new Vector3(s * x, (y + 0.5f) * 0.5f, z), new Vector3(0.22f, (y - 0.5f) * 0.5f, 0.22f), blanco, null, false);
                }
        }
        // barandas del anillo: por dentro completa (rodea el árbol) y por fuera abierta donde llegan las rampas
        var interior = new List<Vector3>();
        for (int i = 0; i < 72; i++) interior.Add(HP.Ring(i * 5f, RadioAnilloPuente - AnchoPuente * 0.5f + 0.05f, AlturaAnilloPuente));
        Baranda(p, interior, true, baranda);
        Franja(p, "Luz_Anillo", interior, true, 0.05f, 0f, 0.008f, HP.mAqua);
        float corte = Mathf.Asin(AnchoPuente * 0.5f / (RadioAnilloPuente + AnchoPuente * 0.5f)) * Mathf.Rad2Deg + 2f;
        foreach (var (desde, hasta) in new[] { (corte, 180f - corte), (180f + corte, 360f - corte) })
        {
            var ext = new List<Vector3>();
            for (float a = desde; a <= hasta + 0.01f; a += 5f) ext.Add(HP.Ring(Mathf.Min(a, hasta), RadioAnilloPuente + AnchoPuente * 0.5f - 0.05f, AlturaAnilloPuente));
            ext.Add(HP.Ring(hasta, RadioAnilloPuente + AnchoPuente * 0.5f - 0.05f, AlturaAnilloPuente));
            Baranda(p, ext, false, baranda);
            Franja(p, "Luz_Anillo", ext, false, 0.05f, 0f, 0.008f, HP.mAqua);
        }
        // pilares bajo el anillo
        for (int i = 0; i < 6; i++)
        {
            var b = HP.Ring(30f + 60f * i, RadioAnilloPuente);
            float y = AlturaAnilloPuente - GrosorPuente;
            HP.Prim(PrimitiveType.Cylinder, "Pilar", p, new Vector3(b.x, (y + 0.5f) * 0.5f, b.z), new Vector3(0.26f, (y - 0.5f) * 0.5f, 0.26f), blanco, null, false);
        }

        // muretes invisibles sobre el borde del estanque (salvo donde pasan las rampas)
        var muros = HP.Group("Muretes_Estanque", p, Vector3.zero);
        const int N = 36;
        float largo = 2f * 6.25f * Mathf.Sin(Mathf.PI / N) * 1.1f;
        for (int i = 0; i < N; i++)
        {
            float a = (i + 0.5f) * 360f / N;
            if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 14f || Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 14f) continue;
            var m = new GameObject("Murete").transform;
            m.SetParent(muros, false);
            m.localPosition = HP.Ring(a, 6.25f, 0.8f);
            m.localRotation = Quaternion.LookRotation(HP.Ring(a, 1f), Vector3.up);
            m.gameObject.AddComponent<BoxCollider>().size = new Vector3(largo, 0.6f, 0.3f);
        }
    }

    static float Perfil(Vector2[] puntos, float x)
    {
        for (int i = 0; i < puntos.Length - 1; i++)
        {
            var a = puntos[i]; var b = puntos[i + 1];
            if (x <= a.x && x >= b.x)
            {
                float t = Mathf.InverseLerp(a.x, b.x, x);
                t = t * t * (3f - 2f * t) * 0.35f + t * 0.65f;                  // suaviza un poco los quiebres
                return Mathf.Lerp(a.y, b.y, t);
            }
        }
        return x > puntos[0].x ? puntos[0].y : puntos[puntos.Length - 1].y;
    }

    /// <summary>Losa con grosor que sigue una línea (con su altura): arriba deck, costados y abajo blancos. Lleva MeshCollider.</summary>
    static void Losa(Transform padre, string nombre, List<Vector3> linea, bool cerrada, Material arriba, Material costados)
    {
        int n = linea.Count, tramos = cerrada ? n : n - 1;
        var v = new List<Vector3>(); var uv = new List<Vector2>();
        var tArriba = new List<int>(); var tLados = new List<int>();
        float recorrido = 0f;
        var lados = new Vector3[tramos + 1];
        for (int i = 0; i <= tramos; i++)
        {
            var q = linea[i % n];
            var ant = linea[cerrada ? (i - 1 + n) % n : Mathf.Max(i - 1, 0)];
            var sig = linea[cerrada ? (i + 1) % n : Mathf.Min(i + 1, n - 1)];
            var dir = sig - ant; dir.y = 0f; dir.Normalize();
            var lado = Vector3.Cross(Vector3.up, dir) * (AnchoPuente * 0.5f);
            lados[i] = lado;
            if (i > 0) recorrido += Vector3.Distance(linea[(i - 1) % n], q);
            var abajo = Vector3.down * GrosorPuente;
            v.Add(q + lado); v.Add(q - lado); v.Add(q + lado + abajo); v.Add(q - lado + abajo);
            float u = recorrido / 3.2f;
            uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, AnchoPuente / 1.6f)); uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, 0.15f));
        }
        void Cara(List<int> t, int a, int b, int c, int d, Vector3 normal)
        {
            var nr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(nr, normal) >= 0f) t.AddRange(new[] { a, b, c, a, c, d });
            else t.AddRange(new[] { a, c, b, a, d, c });
        }
        for (int i = 0; i < tramos; i++)
        {
            int a = i * 4, b = (i + 1) * 4;
            Cara(tArriba, a, b, b + 1, a + 1, Vector3.up);
            Cara(tLados, a + 2, a + 3, b + 3, b + 2, Vector3.down);
            Cara(tLados, a, a + 2, b + 2, b, lados[i]);
            Cara(tLados, a + 1, b + 1, b + 3, a + 3, -lados[i]);
        }
        if (!cerrada)
        {
            var d0 = linea[0] - linea[1]; d0.y = 0f;
            var d1 = linea[n - 1] - linea[n - 2]; d1.y = 0f;
            Cara(tLados, 0, 1, 3, 2, d0);
            int e = tramos * 4;
            Cara(tLados, e, e + 2, e + 3, e + 1, d1);
        }
        // vértices propios por triángulo: aristas marcadas (el deck no se "dobla" hacia los costados al sombrear)
        var fv = new List<Vector3>(); var fuv = new List<Vector2>(); var f0 = new List<int>(); var f1 = new List<int>();
        foreach (var (origen, destino) in new[] { (tArriba, f0), (tLados, f1) })
            foreach (int i in origen) { destino.Add(fv.Count); fv.Add(v[i]); fuv.Add(uv[i]); }
        var malla = new Mesh { name = nombre, subMeshCount = 2 };
        malla.SetVertices(fv); malla.SetUVs(0, fuv);
        malla.SetTriangles(f0, 0); malla.SetTriangles(f1, 1);
        malla.RecalculateNormals(); malla.RecalculateTangents(); malla.RecalculateBounds();
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { arriba, costados };
        go.AddComponent<MeshCollider>().sharedMesh = malla;
    }

    /// <summary>Baranda: panel de vidrio, pasamanos cromado arriba y cajas de colisión por tramo (no se cae uno del puente).</summary>
    static void Baranda(Transform padre, List<Vector3> linea, bool cerrada, Material vidrio)
    {
        var b = HP.Group("Baranda", padre, Vector3.zero);
        int n = linea.Count, tramos = cerrada ? n : n - 1;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= tramos; i++)
        {
            var q = linea[i % n];
            v.Add(q + Vector3.up * 0.08f); v.Add(q + Vector3.up * 0.95f);
            uv.Add(new Vector2(i, 0f)); uv.Add(new Vector2(i, 1f));
            if (i < tramos) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
        }
        var malla = new Mesh { name = "Panel" };
        malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(t, 0);
        malla.RecalculateNormals(); malla.RecalculateBounds();
        var panel = new GameObject("Panel");
        panel.transform.SetParent(b, false);
        panel.AddComponent<MeshFilter>().sharedMesh = malla;
        var mr = panel.AddComponent<MeshRenderer>();
        mr.sharedMaterial = vidrio;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        for (int i = 0; i < tramos; i++)
        {
            var a = linea[i % n]; var c = linea[(i + 1) % n];
            var d = c - a;
            if (d.sqrMagnitude < 1e-4f) continue;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            var mano = HP.Prim(PrimitiveType.Cylinder, "Pasamanos", b, (a + c) * 0.5f + Vector3.up * 1.0f, new Vector3(0.07f, d.magnitude * 0.5f + 0.02f, 0.07f), HP.mChrome, null, false);
            mano.transform.localRotation = rot * Quaternion.Euler(90f, 0f, 0f);
            mano.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var caja = new GameObject("Tope").transform;
            caja.SetParent(b, false);
            caja.localPosition = (a + c) * 0.5f + Vector3.up * 0.6f;
            caja.localRotation = rot;
            caja.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.12f, 1.2f, d.magnitude + 0.05f);
            if (i % 4 == 0)
                HP.Prim(PrimitiveType.Cylinder, "Poste", b, a + Vector3.up * 0.5f, new Vector3(0.06f, 0.5f, 0.06f), HP.mChrome, null, false);
        }
    }

    // ------------------------------------------------------------------ cascada
    static bool CascadaRealista(Transform g, Transform raiz)
    {
        var w = g.Find("Cascada");
        if (w == null) return false;
        foreach (Transform hijo in w)
            if (hijo.name == "Chorro" || hijo.name.StartsWith("Espuma_")) hijo.gameObject.SetActive(false);

        // dónde está el borde de las rocas: se baja un rayo desde arriba, de adelante (pozo) hacia atrás
        Physics.SyncTransforms();
        float labioX = 0.6f, labioY = 5.6f;

        for (float x = 3.0f; x >= -2.5f; x -= 0.1f)
        {
            var desde = w.TransformPoint(new Vector3(x, 16f, 0f));
            float alto = float.MinValue;
            foreach (var hit in Physics.RaycastAll(desde, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(raiz)) alto = Mathf.Max(alto, w.InverseTransformPoint(hit.point).y);
            if (alto >= 4.2f) { labioX = x - 0.15f; labioY = Mathf.Min(alto, 7.5f) - 0.15f; break; }
        }
        const float Nivel = 0.33f;                                         // superficie del pozo
        float abre = Mathf.Max(0.45f, (1.4f - labioX) / Mathf.Sqrt(Mathf.Max(labioY - Nivel, 0.5f)));   // que caiga dentro del pozo

        var c = HP.Group("Cascada_Agua", raiz, g.InverseTransformPoint(w.position));
        var matAgua = MaterialNuevo($"{CarpetaMatsMariposario}/M_CascadaAgua.mat", "Glossy/CascadaAgua");
        var matHilos = MaterialNuevo($"{CarpetaMatsMariposario}/M_CascadaHilos.mat", "Glossy/CascadaAgua");
        if (matAgua != null) { matAgua.SetFloat("_Velocidad", 1.3f); matAgua.SetFloat("_Opacidad", 0.4f); matAgua.SetFloat("_Hilos", 26f); matAgua.SetFloat("_Espuma", 0.55f); matAgua.SetFloat("_Borde", 0.35f); matAgua.SetColor("_Color", new Color(0.45f, 0.88f, 1f)); EditorUtility.SetDirty(matAgua); }
        if (matHilos != null) { matHilos.SetFloat("_Velocidad", 1.9f); matHilos.SetFloat("_Opacidad", 0.32f); matHilos.SetFloat("_Hilos", 11f); matHilos.SetFloat("_Espuma", 0.3f); matHilos.SetFloat("_Borde", 0.3f); matHilos.SetColor("_Color", new Color(0.5f, 0.9f, 1f)); EditorUtility.SetDirty(matHilos); }

        Cortina(c, "Cortina", labioX, labioY, Nivel, abre, 3.0f, 3.7f, 0f, matAgua);
        Cortina(c, "Hilos_Frente", labioX + 0.06f, labioY - 0.05f, Nivel, abre * 1.1f, 2.2f, 3.0f, 0.12f, matHilos);
        // río corto sobre las rocas que alimenta la cascada
        var rio = HP.Prim(PrimitiveType.Cube, "Rio_Arriba", c, new Vector3(labioX - 0.8f, labioY + 0.02f, 0f), new Vector3(1.7f, 0.02f, 2.9f), AguaMariposario(), null, false);
        rio.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // partículas: rocío que cae con la lámina, salpicaduras y espuma en el pozo, neblina
        var gota = MaterialNuevo($"{CarpetaMateriales}/M_ParticulaAgua.mat", "Glossy/ParticulaAgua");
        float xBase = labioX + abre * Mathf.Sqrt(labioY - Nivel);
        Particulas(c, "Rocio", new Vector3(labioX + 0.1f, labioY, 0f), new Vector3(3f, 0.05f, 0.05f), Quaternion.Euler(0f, 90f, 0f),
                   new Vector2(0.2f, 0.6f), new Vector2(1.6f, 2.2f), new Vector2(0.02f, 0.05f), 1f, 30f, 0.6f, gota, true);
        Particulas(c, "Salpicaduras", new Vector3(xBase, Nivel + 0.05f, 0f), new Vector3(0.6f, 3.4f, 0.05f), Quaternion.Euler(-90f, 0f, 0f),
                   new Vector2(1.2f, 3.2f), new Vector2(0.4f, 0.8f), new Vector2(0.04f, 0.1f), 1f, 60f, 0.55f, gota, true);
        var espuma = Particulas(c, "Espuma", new Vector3(xBase + 0.3f, Nivel + 0.03f, 0f), new Vector3(1.2f, 3.4f, 0.02f), Quaternion.Euler(-90f, 0f, 0f),
                   new Vector2(0.05f, 0.25f), new Vector2(2f, 3.5f), new Vector2(0.4f, 0.9f), 0f, 12f, 0.3f, gota, false);
        espuma.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        var neblina = Particulas(c, "Neblina", new Vector3(xBase + 0.4f, Nivel + 0.4f, 0f), new Vector3(1.5f, 4f, 0.3f), Quaternion.Euler(-90f, 0f, 0f),
                   new Vector2(0.25f, 0.6f), new Vector2(2f, 3.5f), new Vector2(0.9f, 1.8f), -0.01f, 3f, 0.05f, gota, false);
        var nm = neblina.main; nm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        return true;
    }

    /// <summary>Cortina de agua que cae desde el labio siguiendo una parábola (x = labio + abre·√caída), más ancha abajo.
    /// UV: U a lo ancho, V a lo largo de la caída (0 arriba).</summary>
    static void Cortina(Transform padre, string nombre, float x0, float y0, float nivel, float abre, float anchoArriba, float anchoAbajo, float adelante, Material mat)
    {
        const int Filas = 28, Columnas = 8;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= Filas; i++)
        {
            float s = i / (float)Filas;
            float y = Mathf.Lerp(y0, nivel, s);
            float x = x0 + adelante + abre * Mathf.Sqrt(Mathf.Max(y0 - y, 0f));
            float ancho = Mathf.Lerp(anchoArriba, anchoAbajo, s);
            for (int j = 0; j <= Columnas; j++)
            {
                float u = j / (float)Columnas;
                // un poco de ondulación para que no sea una tabla
                float z = (u - 0.5f) * ancho;
                float bulto = Mathf.Sin(u * Mathf.PI) * 0.08f + Mathf.Sin(u * 9f + s * 4f) * 0.03f;
                v.Add(new Vector3(x + bulto, y, z));
                uv.Add(new Vector2(u, s));
            }
        }
        for (int i = 0; i < Filas; i++)
            for (int j = 0; j < Columnas; j++)
            {
                int a = i * (Columnas + 1) + j, b = a + Columnas + 1;
                t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        var malla = new Mesh { name = nombre };
        malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(t, 0);
        malla.RecalculateNormals(); malla.RecalculateBounds();
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static ParticleSystem Particulas(Transform padre, string nombre, Vector3 pos, Vector3 caja, Quaternion giro, Vector2 velocidad,
                                     Vector2 vida, Vector2 tam, float gravedad, float cantidad, float alfa, Material mat, bool estirar)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = giro;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad.x, velocidad.y);
        main.startSize = new ParticleSystem.MinMaxCurve(tam.x, tam.y);
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1200;
        main.startColor = new Color(0.9f, 0.97f, 1f, alfa);
        var em = ps.emission; em.rateOverTime = cantidad;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = caja;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.95f, 1f), 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (estirar) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f; }
        return ps;
    }
}

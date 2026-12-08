// Mariposario (parte 3): ajustes finos. Lo llama LookFrutiger.Mariposario.
//   - Agua cristalina: el estanque y el pozo de la cascada tienen un fondo de piedritas (T_FondoEstanque) que se ve
//     a través de un agua más transparente y turquesa (material propio, no cambia la piscina ni la fuente del Hub).
//   - Nada atraviesa la cúpula: rocas de la cascada, arbustos y árboles que se salían del vidrio se meten hacia
//     adentro (y si hace falta se achican). Las palmeras se quitan del mariposario.
//   - Pasto: el pasto denso de la isla también había crecido sobre superficies verdes dentro del mariposario
//     (se veía flotando entre los árboles); se borra todo el que queda dentro de la cúpula.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    // ------------------------------------------------------------------ agua
    static Material AguaMariposario()
    {
        var m = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposario_AguaCristal.mat", "Glossy/AguaAnimada");
        if (m == null) return HP.mGlass;
        m.SetColor("_ColorProfundo", new Color(0.0f, 0.55f, 0.72f, 1f));
        m.SetColor("_ColorClaro", new Color(0.55f, 0.97f, 1f, 1f));
        m.SetFloat("_Opacidad", 0.34f);
        m.SetFloat("_Fuerza", 0.25f);
        m.SetFloat("_Reflejo", 0.7f);
        m.SetFloat("_Destello", 1.8f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AguaCristalina(Transform g, Transform raiz)
    {
        var agua = AguaMariposario();
        var fondo = MaterialTexturaMariposario("Mariposario_FondoEstanque", "T_FondoEstanque.png", null, 0.7f, Color.white);
        var gAgua = HP.Group("Agua_Cristalina", raiz, Vector3.zero);
        var estanque = g.Find("Estanque/Agua");
        if (estanque != null)
        {
            estanque.GetComponent<Renderer>().sharedMaterial = agua;
            Disco(gAgua, "Fondo_Estanque", 5.95f, 0.505f, 1.4f, fondo);
        }
        var cascada = g.Find("Cascada");
        var pozo = g.Find("Cascada/Pozo_Agua");
        if (pozo != null && cascada != null)
        {
            pozo.GetComponent<Renderer>().sharedMaterial = agua;
            var gp = HP.Group("Pozo", gAgua, g.InverseTransformPoint(cascada.TransformPoint(new Vector3(4.2f, 0f, 0f))));
            Disco(gp, "Fondo_Pozo", 3.4f, 0.305f, 1.4f, fondo);
        }
        foreach (var r in gAgua.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ dentro de la cúpula
    /// <summary>Mete el objeto dentro de la media esfera de la cúpula (radio "radio" desde el centro del piso):
    /// lo corre hacia adentro y, si no alcanza, lo achica. Devuelve false si no se pudo.</summary>
    static bool MeterEnCupula(GameObject go, Vector3 centro, float radio)
    {
        for (int paso = 0; paso < 30; paso++)
        {
            var b = Limites(go);
            float sobra = 0f;
            // puntos de la silueta (aproximada como algo redondeado, no como la caja completa)
            var puntos = new List<Vector3> { new Vector3(b.center.x, b.max.y, b.center.z) };
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                var d = new Vector3(Mathf.Cos(a) * b.extents.x, 0f, Mathf.Sin(a) * b.extents.z) * 0.9f;
                puntos.Add(new Vector3(b.center.x, b.max.y - b.extents.y * 0.35f, b.center.z) + d);
                puntos.Add(new Vector3(b.center.x, b.min.y + 0.2f, b.center.z) + d);
            }
            foreach (var p in puntos) sobra = Mathf.Max(sobra, (p - centro).magnitude - radio);
            if (sobra <= 0f) return true;
            if (paso < 14)
            {
                var hacia = centro - b.center; hacia.y = 0f;
                if (hacia.sqrMagnitude < 0.01f) return false;
                go.transform.position += hacia.normalized * Mathf.Min(sobra + 0.05f, 0.4f);
            }
            else
            {
                var y0 = b.min.y;
                go.transform.localScale *= 0.92f;
                var nb = Limites(go);
                go.transform.position += Vector3.up * (y0 - nb.min.y);       // sigue apoyado en el piso
            }
        }
        return false;
    }

    static int MeterTodoEnCupula(Transform g)
    {
        int n = 0;
        var centro = g.position;
        var palmeras = g.Find("Palmeras");
        if (palmeras != null) palmeras.gameObject.SetActive(false);
        var listas = new List<Transform>();
        var arbustos = GameObject.Find(NombreArbustos);
        if (arbustos != null) foreach (Transform t in arbustos.transform) listas.Add(t);
        foreach (var nombre in new[] { "Plantas_Tropicales", "Camas", "Cascada" })
        {
            var grupo = g.Find(nombre);
            if (grupo != null) foreach (Transform t in grupo) listas.Add(t);
        }
        foreach (var t in listas)
        {
            if (t == null || !t.gameObject.activeInHierarchy || t.GetComponentInChildren<Renderer>() == null) continue;
            var b = Limites(t.gameObject);
            if (new Vector2(b.center.x - centro.x, b.center.z - centro.z).magnitude > RadioMariposario + 3f) continue;
            var antes = t.position; var escala = t.localScale;
            MeterEnCupula(t.gameObject, centro, RadioMariposario - 0.5f);
            if (t.position != antes || t.localScale != escala) n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ pasto
    /// <summary>Borra del pasto denso de la isla los pedazos que caen dentro de la cúpula del mariposario.</summary>
    static int QuitarPastoEnCupula(Vector3 centro)
    {
        int quitados = 0;
        foreach (var pd in Object.FindObjectsByType<PastoDenso>(FindObjectsInactive.Include))
            if (pd.gameObject.name != NombrePastoMariposario)            // el pasto propio del mariposario se queda
        {
            var m = pd.suelo;
            if (m == null || !m.isReadable) continue;
            var v = m.vertices; var t = m.triangles;
            var nuevos = new List<int>(t.Length);
            float r2 = (RadioMariposario + MargenSinPasto) * (RadioMariposario + MargenSinPasto);
            for (int i = 0; i < t.Length; i += 3)
            {
                bool dentro = false;
                for (int k = 0; k < 3; k++)
                {
                    var p = v[t[i + k]];
                    if ((p.x - centro.x) * (p.x - centro.x) + (p.z - centro.z) * (p.z - centro.z) < r2) { dentro = true; break; }
                }
                if (dentro) { quitados++; continue; }
                nuevos.Add(t[i]); nuevos.Add(t[i + 1]); nuevos.Add(t[i + 2]);
            }
            if (nuevos.Count == t.Length) continue;
            m.SetTriangles(nuevos, 0);
            m.RecalculateBounds();
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            pd.Generar();
        }
        // los campos de pasto antiguos (GrassField) solo esquivan cajas: se les agrega una que cubre el mariposario
        var caja = new Bounds(new Vector3(centro.x, centro.y, centro.z), new Vector3(2f, 0f, 2f) * (RadioMariposario + MargenSinPasto) + Vector3.up * 200f);
        foreach (var gf in Object.FindObjectsByType<GlossyHorizons.Core.GrassField>(FindObjectsInactive.Include))
        {
            bool tiene = false;
            foreach (var e in gf.exclusions)
                if (Mathf.Abs(e.center.x - caja.center.x) < 0.5f && Mathf.Abs(e.center.z - caja.center.z) < 0.5f && e.size.x >= caja.size.x - 0.1f) { tiene = true; break; }
            if (tiene) continue;
            var lista = new List<Bounds>(gf.exclusions) { caja };
            gf.exclusions = lista.ToArray();
            EditorUtility.SetDirty(gf);
            if (gf.isActiveAndEnabled) gf.Generate();
            quitados++;
        }
        return quitados;
    }

    // el pasto alto de la isla pegado a la cúpula se veía desde adentro como una franja de pasto a la altura de los
    // troncos: se deja un anillo sin briznas alrededor (lo tapan los arbustos de afuera)
    const float MargenSinPasto = 4.5f;
}

public static partial class LookFrutiger
{
    // ------------------------------------------------------------------ agua en el aire
    /// <summary>Cambia las bolitas quietas (orbes y burbujas del jardín, orbes del árbol de cristal) por gotas
    /// de agua que flotan y ondulan por el aire (AguaFlotante + shader Glossy/AguaFlotante).</summary>
    static int AguaEnElAire(Transform g, Transform raiz)
    {
        var flotantes = g.Find("Flotantes");
        if (flotantes != null) flotantes.gameObject.SetActive(false);
        var arbol = g.Find("Arbol_Cristal");
        if (arbol != null)
            foreach (Transform t in arbol)
                if (t.name.StartsWith("Orbe_")) t.gameObject.SetActive(false);

        var agua = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposario_AguaFlotante.mat", "Glossy/AguaFlotante");
        var burbuja = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposario_BurbujaAire.mat", "Glossy/AguaFlotante");
        if (agua == null || burbuja == null) return 0;
        burbuja.SetColor("_Color", new Color(0.9f, 0.98f, 1f));
        burbuja.SetFloat("_Opacidad", 0.15f); burbuja.SetFloat("_Ondas", 0.05f); burbuja.SetFloat("_Borde", 2f);
        EditorUtility.SetDirty(burbuja);

        var gAire = HP.Group("Agua_En_El_Aire", raiz, Vector3.zero);
        var azar = new System.Random(5);
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        int n = 0;
        const float RadioVuelo = 19f;
        GameObject Gota(string nombre, float tam, float yMin, float yMax, float rMax)
        {
            float a = Az(0f, 360f), r = Az(1.5f, rMax);
            float techo = Mathf.Sqrt(Mathf.Max(RadioVuelo * RadioVuelo - r * r, 1f)) - tam;
            var p = HP.Ring(a, r, Mathf.Min(Az(yMin, yMax), techo));
            var go = HP.Prim(PrimitiveType.Sphere, nombre, gAire, p, Vector3.one * tam, agua, new Vector3(Az(0f, 360f), Az(0f, 360f), 0f), false);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var f = go.AddComponent<AguaFlotante>();
            f.centro = g.position; f.radioCupula = RadioVuelo; f.alturaMinima = 2.5f;
            f.velocidad = tam > 0.6f ? 0.3f : 0.5f;
            n++;
            return go;
        }
        // gotas grandes, con burbujitas de aire dentro
        for (int i = 0; i < 9; i++)
        {
            var go = Gota($"Gota_Grande_{i}", Az(0.9f, 2.1f), 3.5f, 10f, 13f);
            int burbujas = 2 + azar.Next(0, 4);
            for (int k = 0; k < burbujas; k++)
            {
                var b = HP.Prim(PrimitiveType.Sphere, "Burbuja_Aire", go.transform, new Vector3(Az(-0.25f, 0.25f), Az(-0.25f, 0.25f), Az(-0.25f, 0.25f)),
                                Vector3.one * Az(0.05f, 0.13f), burbuja, null, false);
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        // gotitas sueltas
        for (int i = 0; i < 24; i++) Gota($"Gotita_{i}", Az(0.15f, 0.45f), 2.5f, 11f, 15f);
        return n;
    }
}

public static partial class LookFrutiger
{
    // ------------------------------------------------------------------ nenúfares
    /// <summary>Cambia los nenúfares de primitivas (discos y bolitas) por los modelos de Blender: hojas con muesca y
    /// nervaduras (Nenufar.fbx) y flores de loto de pétalos en capas (Flor_Loto.fbx), en el estanque y en el pozo.</summary>
    static int Nenufares(Transform g, Transform raiz)
    {
        var mHoja = ModeloMariposario("Nenufar");
        var mLoto = ModeloMariposario("Flor_Loto");
        if (mHoja == null || mLoto == null) return 0;
        var hoja = MaterialTexturaMariposario("Mariposario_Nenufar", "T_Nenufar.png", null, 0.75f, Color.white);
        var petalo = MaterialTexturaMariposario("Mariposario_PetaloLoto", "T_PetaloLoto.png", null, 0.45f, Color.white);
        var centro = HP.Candy("Mariposario_CentroLoto", new Color(1f, 0.82f, 0.18f), 0.6f);
        var azar = new System.Random(19);
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        // los viejos se ocultan; sus lugares sirven de punto de partida
        var lugares = new List<Vector2>();
        var estanque = g.Find("Estanque");
        if (estanque != null)
            foreach (Transform t in estanque)
            {
                if (t.name.StartsWith("Nenufar_")) lugares.Add(new Vector2(t.localPosition.x, t.localPosition.z));
                if (t.name.StartsWith("Nenufar_") || t.name.StartsWith("Flor_Nenufar_")) t.gameObject.SetActive(false);
            }
        bool LibreEstanque(Vector2 p, float radio)
        {
            float r = p.magnitude;
            if (r < 3.0f + radio * 0.5f || r > 5.9f - radio) return false;                    // isla y borde
            if (Mathf.Abs(p.y) < 1.1f + radio * 0.5f && Mathf.Abs(p.x) > 3.6f) return false;   // bajo las rampas del puente
            foreach (var b in new[] { 30f, 90f, 150f, 210f, 270f, 330f })                       // pilares del anillo
                if ((p - Plano(HP.Ring(b, RadioAnilloPuente))).magnitude < 0.3f + radio) return false;
            return true;
        }

        var gN = HP.Group("Nenufares", raiz, Vector3.zero);
        int n = 0;
        void Poner(Transform padre, Vector2 p, float y, float tam, bool flor)
        {
            var h = Instanciar(mHoja, padre, new Vector3(p.x, y, p.y), Az(0f, 360f), tam, _ => hoja);
            h.name = "Nenufar";
            foreach (var r in h.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (flor)
            {
                var f = Instanciar(mLoto, padre, new Vector3(p.x + Az(-0.1f, 0.1f) * tam, y + 0.012f, p.y + Az(-0.1f, 0.1f) * tam),
                                   Az(0f, 360f), Az(1.2f, 1.7f), nom => nom.StartsWith("Petalo") ? petalo : centro);
                f.name = "Flor_Loto";
            }
            n++;
        }
        // estanque: un nenúfar grande donde estaba cada uno, con otros más chicos alrededor
        foreach (var l in lugares)
        {
            var p = l.normalized * Mathf.Clamp(l.magnitude, 3.6f, 5.1f);
            if (LibreEstanque(p, 0.7f)) Poner(gN, p, 0.535f, Az(1.2f, 1.6f), azar.NextDouble() < 0.6);
            for (int k = 0; k < 3; k++)
            {
                var q = p + new Vector2(Az(-1.3f, 1.3f), Az(-1.3f, 1.3f));
                float tam = Az(0.55f, 1.0f);
                if (LibreEstanque(q, tam * 0.5f)) Poner(gN, q, 0.533f, tam, azar.NextDouble() < 0.2);
            }
        }
        // pozo de la cascada: del lado de afuera, lejos de donde cae el agua
        var cascada = g.Find("Cascada");
        if (cascada != null)
        {
            var gp = HP.Group("Pozo", gN, g.InverseTransformPoint(cascada.TransformPoint(new Vector3(4.2f, 0f, 0f))));
            foreach (var a in new[] { -50f, 0f, 45f, -20f, 25f })
                Poner(gp, Plano(HP.Ring(a, Az(1.8f, 2.6f))), 0.338f, Az(0.6f, 1.1f), azar.NextDouble() < 0.5);
        }
        return n;
    }
}

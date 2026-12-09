// Mariposario (parte 8): trópico, inspirado en el mariposario del Zoológico de Cali (Valle del Cauca): caminos
// bordeados de hojas enormes, bebederos con fruta, zona de capullos y nebulizadores que dejan arcoíris en la niebla.
//   - TropicosBorde: monsteras a lo largo de los caminos y bananos al fondo (junto al vidrio y detrás de la entrada).
//   - BebederosYCapullos: bebederos junto al camino (pedestal blanco con plato de vidrio, naranjas, banano y una flor de néctar; las
//     mariposas se posan en la fruta) y la zona de capullos junto a la cascada: placita, vitrina con crisálidas del color
//     de cada especie (algunas se sacuden), cartel y dos mariposas recién nacidas.
//   - Nebulizadores: postes cromados que sueltan niebla fina, con un arcoíris suave dentro.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    static bool CercaDeCama(Transform g, Vector2 p, float distancia)
    {
        var camas = g.Find("Camas");
        if (camas == null) return false;
        foreach (Transform c in camas)
            if (c.gameObject.activeInHierarchy && (new Vector2(c.localPosition.x, c.localPosition.z) - p).magnitude < distancia) return true;
        return false;
    }

    static bool LejosDeArroyos(Vector2 p, float margen)
    {
        foreach (var c in CaucesArroyos)
        {
            var l = CurvaSuave(c, 10); l.Add(c[c.Length - 1]);
            if (DistanciaALinea(p, l) < AnchoArroyo * 0.5f + margen) return false;
            if ((p - c[c.Length - 1]).magnitude < RadioPoza + margen) return false;
        }
        return true;
    }

    static bool LibreDeOcupados(Vector2 p, List<(Vector2 p, float r)> ocupados, float radio)
    {
        foreach (var (q, rq) in ocupados) if ((q - p).magnitude < rq * 0.75f + radio) return false;
        return true;
    }

    // ------------------------------------------------------------------ bordes tropicales
    static int TropicosBorde(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var mBanano = ModeloMariposario("Planta_Banano");
        var mMonstera = ModeloMariposario("Planta_Monstera");
        if (mBanano == null || mMonstera == null) return 0;
        var tallo = HP.Candy("Banano_Tallo", new Color(0.55f, 0.72f, 0.3f), 0.5f);
        var hojaB = HP.Candy("Banano_Hoja", new Color(0.2f, 0.62f, 0.12f), 0.85f);
        var racimo = HP.Candy("Banano_Racimo", new Color(0.72f, 0.82f, 0.2f), 0.6f);
        var bellota = HP.Candy("Banano_Bellota", new Color(0.55f, 0.1f, 0.28f), 0.8f);
        var hojaM = HP.Candy("Monstera_Hoja", new Color(0.06f, 0.4f, 0.12f), 0.9f);
        var talloM = HP.Candy("Flor_Tallo", new Color(0.26f, 0.58f, 0.15f), 0.6f);
        int n = 0;
        void Poner(GameObject modelo, Vector2 p, Vector2 alto, float radio, bool banano)
        {
            if (!LibreDeOcupados(p, ocupados, radio) || !LejosDeArroyos(p, radio * 0.6f) || CercaDeCama(g, p, 1.6f)) return;
            var go = Instanciar(modelo, padre, new Vector3(p.x, 0.03f + AlturaLomas(p), p.y), Az(0f, 360f), 1f, nom => banano
                ? (nom.StartsWith("Hoja") ? hojaB : nom.StartsWith("Racimo") ? racimo : nom.StartsWith("Bellota") ? bellota : tallo)
                : (nom.StartsWith("Hoja") ? hojaM : talloM));
            AjustarAltura(go, Az(alto.x, alto.y));
            if (!MeterEnCupula(go, g.position, RadioMariposario - 0.5f)) { Object.DestroyImmediate(go); return; }
            ocupados.Add((p, radio));
            n++;
        }
        // monsteras a lo largo del camino del estanque (por fuera), sin tapar arcos, rampas ni la entrada
        var arcos = new[] { 0f, 90f, 112.5f, 180f, 247.5f, 270f };
        for (float a = 6f; a < 360f; a += 13f)
        {
            bool cerca = false;
            foreach (var x in arcos) if (Mathf.Abs(Mathf.DeltaAngle(a, x)) < 11f) cerca = true;
            if (cerca) continue;
            var p = HP.Ring(a + Az(-3f, 3f), Az(10.0f, 10.5f));
            Poner(mMonstera, new Vector2(p.x, p.z), new Vector2(1.1f, 1.5f), 0.9f, false);
        }
        // a los lados del camino de la entrada: monsteras adelante y bananos detrás
        foreach (var s in new[] { -1f, 1f })
        {
            for (float x = 10.8f; x < 20.8f; x += 2.2f)
                Poner(mMonstera, new Vector2(x + Az(-0.3f, 0.3f), s * Az(2.7f, 3.0f)), new Vector2(1.1f, 1.45f), 0.8f, false);
            for (float x = 11.5f; x < 20.5f; x += 4.2f)
                Poner(mBanano, new Vector2(x + Az(-0.4f, 0.4f), s * Az(4.1f, 4.6f)), new Vector2(3.0f, 3.6f), 1.3f, true);
        }
        // bananos al fondo, junto al vidrio (entre la cascada y la entrada no)
        for (float a = 15f; a < 360f; a += 26f)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 22f || Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 26f) continue;
            var p = HP.Ring(a + Az(-5f, 5f), Az(18.4f, 19.4f));
            Poner(mBanano, new Vector2(p.x, p.z), new Vector2(3.2f, 4.0f), 1.5f, true);
        }
        return n;
    }

    // ------------------------------------------------------------------ bebederos y capullos
    static int BebederosYCapullos(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);
        return Bebederos(g, padre, ocupados, azar, blanco) + ZonaCapullos(g, padre, ocupados, azar, blanco);
    }

    static void QuitarCamasCerca(Transform g, Vector2 p, float distancia)
    {
        var camas = g.Find("Camas");
        if (camas == null) return;
        foreach (Transform c in camas)
            if ((new Vector2(c.localPosition.x, c.localPosition.z) - p).magnitude < distancia) c.gameObject.SetActive(false);
    }

    /// <summary>Bebederos con fruta junto al camino del estanque (hasta 4, bien repartidos). Se busca lugar en todo el
    /// anillo; si una cama de flores estorba, se quita la cama.</summary>
    static int Bebederos(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar, Material blanco)
    {
        var mBeb = ModeloMariposario("Bebedero_Mariposas");
        if (mBeb == null) return 0;
        var plato = Cristal("Mariposario_Plato", new Color(0.8f, 0.97f, 1f), 0.35f, 0.1f);
        var naranja = HP.Candy("Fruta_Naranja", new Color(1f, 0.5f, 0.05f), 0.8f);
        var pulpa = HP.Candy("Fruta_Pulpa", new Color(1f, 0.72f, 0.25f), 0.6f);
        var banano = HP.Candy("Fruta_Banano", new Color(1f, 0.94f, 0.68f), 0.5f);
        var rojo = HP.Candy("Bebedero_Flor", new Color(1f, 0.15f, 0.2f), 0.9f);
        var nectar = HP.Candy("Bebedero_Nectar", new Color(1f, 0.82f, 0.35f), 0.95f);
        var evitar = new[] { 0f, 90f, 112.5f, 180f, 247.5f, 270f };      // entrada, rampas del puente y arcos
        var puestos = new List<float>();
        foreach (var radio in new[] { 10.7f, 11.5f })
            for (float ang = 20f; ang < 380f && puestos.Count < 4; ang += 7f)
            {
                float a = ang % 360f;
                bool mal = false;
                foreach (var x in evitar) if (Mathf.Abs(Mathf.DeltaAngle(a, x)) < 12f) mal = true;
                foreach (var x in puestos) if (Mathf.Abs(Mathf.DeltaAngle(a, x)) < 70f) mal = true;
                if (mal) continue;
                var p3 = HP.Ring(a, radio); var p = new Vector2(p3.x, p3.z);
                if (!LibreDeOcupados(p, ocupados, 0.7f) || !LejosDeArroyos(p, 0.7f)) continue;
                QuitarCamasCerca(g, p, 1.6f);
                var b = HP.Group("Bebedero", padre, p3);
                Instanciar(mBeb, b, Vector3.zero, (float)azar.NextDouble() * 360f, 1f, nom =>
                    nom.StartsWith("Plato") ? plato : nom.StartsWith("Naranja") ? naranja : nom.StartsWith("Pulpa") ? pulpa :
                    nom.StartsWith("Banano") ? banano : nom.StartsWith("Flor") ? rojo : nom.StartsWith("Nectar") ? nectar : blanco);
                foreach (var t in b.GetComponentsInChildren<Transform>())
                    if (t.name.StartsWith("Posadero")) t.gameObject.AddComponent<FlorPosadero>();
                var col = b.gameObject.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.45f, 0f); col.radius = 0.45f; col.height = 0.95f;
                ocupados.Add((p, 0.8f));
                puestos.Add(a);
            }
        Debug.Log($"[Mariposario] {puestos.Count} bebederos (ángulos: {string.Join(", ", puestos.ConvertAll(x => x.ToString("0")))}).");
        return puestos.Count;
    }

    /// <summary>Zona de capullos: una placita de deck junto a las rocas de la cascada (entre el arroyo norte y el
    /// vidrio), con la vitrina de crisálidas, un cartel y dos mariposas recién nacidas. Cada crisálida tiene el color
    /// de su especie y algunas se sacuden de vez en cuando (CapulloMovimiento).</summary>
    static int ZonaCapullos(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar, Material blanco)
    {
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var mVit = ModeloMariposario("Vitrina_Capullos");
        var mCap = ModeloMariposario("Capullo");
        if (mVit == null || mCap == null) return 0;
        var p = new Vector2(-14.2f, 9.6f);
        var afuera = new Vector3(p.x, 0f, p.y).normalized;
        QuitarCamasCerca(g, p, 3.4f);
        ocupados.Add((p, 3.0f));

        var z = HP.Group("Zona_Capullos", padre, new Vector3(p.x, 0f, p.y));
        var deck = MaterialTexturaMariposario("Mariposario_Deck", "T_DeckMariposario.png", "T_DeckMariposario_N.png", 0.55f, Color.white);
        Disco(z, "Plaza", 2.7f, 0.07f, 1.6f, deck);
        var aro = new List<Vector3>();
        for (int i = 0; i < 64; i++) aro.Add(HP.Ring(i * 360f / 64f, 2.72f));
        Franja(z, "Filo_Luz", aro, true, 0.08f, 0f, 0.078f, HP.mAqua);

        var vidrioV = Cristal("Mariposario_VidrioVitrina", new Color(0.85f, 0.97f, 1f), 0.15f, 0.05f);
        float giro = GiroFrente(mVit, go => CentroHorizontal(go, "Luz"));
        var v = HP.Group("Vitrina_Capullos", z, afuera * 0.9f);
        v.localRotation = Quaternion.LookRotation(-afuera, Vector3.up);                 // mira hacia el jardín
        var inst = Instanciar(mVit, v, Vector3.zero, giro, 1f, nom =>
            nom.StartsWith("Vidrio") ? vidrioV : nom.StartsWith("Luz") ? HP.mAqua : nom.StartsWith("Varilla") ? HP.mChrome : blanco);
        var col = v.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.05f, 0f); col.size = new Vector3(2.3f, 2.1f, 0.95f);

        // cartel: solo el texto, flotando sobre la vitrina y mirando al jardín (grande para leerse de lejos)
        Bounds? ramaB = null;
        var texto = new GameObject("Texto_Cartel").transform;
        texto.SetParent(v, false);
        texto.localPosition = new Vector3(0f, 2.95f, 0f);
        texto.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var cm = texto.gameObject.AddComponent<CartelMundo>();
        cm.soloTexto = true;
        cm.titulo = "Zona de capullos"; cm.subtitulo = "Aquí nacen las mariposas del jardín";
        cm.tamano = new Vector2(3.6f, 1.15f);

        // colores de cada especie (el mismo material de sus alas)
        var esp = Especies();
        Material Ala(string especie, string pieza) { foreach (var e in esp) if (e.nombre == especie) return e.material(pieza); return blanco; }
        var cristales = new[]
        {
            Cristal("Mariposa_Cristal_Azul", new Color(0.12f, 0.40f, 1.00f), 0.72f, 0.3f), Cristal("Mariposa_Cristal_Rosa", new Color(1.00f, 0.40f, 0.78f), 0.72f, 0.3f),
            Cristal("Mariposa_Cristal_Lima", new Color(0.55f, 1.00f, 0.20f), 0.72f, 0.3f), Cristal("Mariposa_Cristal_Aqua", new Color(0.15f, 0.92f, 0.88f), 0.72f, 0.3f),
            Cristal("Mariposa_Cristal_Violeta", new Color(0.60f, 0.35f, 1.00f), 0.72f, 0.3f), Cristal("Mariposa_Cristal_Naranja", new Color(1.00f, 0.58f, 0.15f), 0.72f, 0.3f),
        };
        var prisma = new[] { Ala("Prisma", "Ala_Sup_R"), Ala("Prisma", "Ala_Inf_R"), Ala("Prisma", "Ala_Sup_L"), Ala("Prisma", "Ala_Inf_L") };
        var mensajera = Ala("Mensajera", "Ala_Sup_R");
        var cuarzo = Ala("Cuarzo Rosa", "Ala_Sup_R");
        var oro = MaterialOro();
        var gancho = HP.mChrome;
        int doradas = 0, n = 0;
        Material ColorCapullo()
        {
            double r = azar.NextDouble();
            if (doradas < 1 && r < 0.06) { doradas++; return oro; }
            if (r < 0.52) return cristales[azar.Next(cristales.Length)];
            if (r < 0.66) return prisma[azar.Next(prisma.Length)];
            if (r < 0.8) return mensajera;
            return cuarzo;
        }
        var gC = HP.Group("Capullos", v, Vector3.zero);
        var lista = new List<GameObject>();
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            if (!r.name.StartsWith("Varilla")) continue;
            // extremos reales de la varilla (en su propio espacio: la vitrina está girada y la caja del mundo no sirve)
            var mfv = r.GetComponent<MeshFilter>();
            if (mfv == null || mfv.sharedMesh == null) continue;
            var lb = mfv.sharedMesh.bounds;
            int ej = lb.size.x >= lb.size.y && lb.size.x >= lb.size.z ? 0 : lb.size.y >= lb.size.z ? 1 : 2;
            var dirL = ej == 0 ? Vector3.right : ej == 1 ? Vector3.up : Vector3.forward;
            var extremo0 = r.transform.TransformPoint(lb.center - dirL * lb.size[ej] * 0.5f);
            var extremo1 = r.transform.TransformPoint(lb.center + dirL * lb.size[ej] * 0.5f);
            for (float s = -0.44f; s <= 0.441f; s += 0.1f)
            {
                if (azar.NextDouble() < 0.12) continue;
                var punto = Vector3.Lerp(extremo0, extremo1, 0.5f + s) + Vector3.down * 0.022f;   // el gancho toca la varilla
                var cuerpo = ColorCapullo();
                var c = Instanciar(mCap, gC, Vector3.zero, Az(0f, 360f), 1f, nom => nom.StartsWith("Capullo") ? cuerpo : (cuerpo == oro ? oro : gancho));
                c.transform.position = punto;
                c.transform.localScale *= Az(1.2f, 1.5f);
                if (azar.NextDouble() < 0.45) { var mov = c.AddComponent<CapulloMovimiento>(); mov.fuerza = Az(8f, 16f); }
                lista.Add(c); n++;
            }
        }
        // siempre hay una crisálida dorada (la especie vulnerable)
        if (doradas == 0 && lista.Count > 0)
            foreach (var rr in lista[lista.Count / 2].GetComponentsInChildren<Renderer>()) rr.sharedMaterial = oro;

        // dos mariposas recién nacidas descansando arriba de la vitrina
        if (prefabsEspecies.TryGetValue("Cristal", out var prefCristal) && prefCristal != null)
            for (int i = 0; i < 2; i++)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefCristal, v);
                m.name = "Mariposa_Recien_Nacida";
                m.transform.localPosition = new Vector3(i == 0 ? -0.75f : 0.6f, 2.16f, 0f);
                if (ramaB.HasValue)    // sobre la rama del cartel, a cada lado de la crisálida
                    m.transform.position = ramaB.Value.center + v.right * (i == 0 ? -0.55f : 0.6f) + Vector3.up * (ramaB.Value.extents.y - 0.06f);
                m.transform.localRotation = Quaternion.Euler(-10f, i == 0 ? 30f : 200f, 0f);
                m.transform.localScale = Vector3.one * 0.7f;
                var vuelo = m.GetComponent<MariposaCristal>();
                vuelo.posada = true; vuelo.aleteo = 0.3f; vuelo.amplitudAleteo = 55f;
                var est = m.GetComponent<EstelaMariposa>(); if (est != null) est.enabled = false;
                var e = m.transform.Find("Estela"); if (e != null) e.gameObject.SetActive(false);
            }
        Debug.Log($"[Mariposario] Zona de capullos en {p}: {n} crisálidas de colores.");
        return n;
    }

    // ------------------------------------------------------------------ nebulizadores con arcoíris
    static int Nebulizadores(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        var modelo = ModeloMariposario("Nebulizador");
        if (modelo == null) return 0;
        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);
        var niebla = MaterialNuevo($"{CarpetaMateriales}/M_ParticulaAgua.mat", "Glossy/ParticulaAgua");
        var texArco = TexturaGenerada("Assets/_Project/Shared/Textures/T_ArcoirisNiebla.png", 64, 32, (u, v) =>
        {
            var c = Color.HSVToRGB(Mathf.Lerp(0.0f, 0.78f, v), 0.75f, 1f);
            float a = Mathf.Sin(v * Mathf.PI) * Mathf.SmoothStep(0f, 0.3f, u) * Mathf.SmoothStep(1f, 0.7f, u) * 0.55f;
            return new Color(c.r, c.g, c.b, a);
        });
        var matArco = MaterialParticulaMariposario("Mariposario_ArcoirisNiebla", texArco, true);
        int n = 0;
        foreach (var (ang, r) in new[] { (58f, 13.2f), (205f, 12.6f), (300f, 13.6f), (128f, 14.2f) })
        {
            if (n >= 3) break;
            var p3 = HP.Ring(ang, r); var p = new Vector2(p3.x, p3.z);
            if (!LibreDeOcupados(p, ocupados, 0.6f) || !LejosDeArroyos(p, 0.4f)) continue;
            var neb = HP.Group("Nebulizador", padre, new Vector3(p.x, AlturaLomas(p), p.y));
            Instanciar(modelo, neb, Vector3.zero, 0f, 1f, nom => nom.StartsWith("Base") ? blanco : HP.mChrome);
            ocupados.Add((p, 0.6f));

            // niebla fina que cae despacio desde las boquillas
            var go = new GameObject("Niebla");
            go.transform.SetParent(neb, false);
            go.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.01f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            main.startColor = new Color(0.92f, 0.97f, 1f, 0.11f);
            var em = ps.emission; em.rateOverTime = 20f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 38f; sh.radius = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = niebla; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // arcoíris suave dentro de la niebla
            var arco = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            const int Pasos = 24;
            for (int i = 0; i <= Pasos; i++)
            {
                float t = Mathf.Lerp(15f, 165f, i / (float)Pasos) * Mathf.Deg2Rad;
                foreach (var (rad, vv) in new[] { (0.95f, 0f), (1.25f, 1f) })
                {
                    arco.Add(new Vector3(Mathf.Cos(t) * rad, 0.45f + Mathf.Sin(t) * rad, 0f));
                    uv.Add(new Vector2(i / (float)Pasos, vv));
                }
                if (i < Pasos) { int b = i * 2; tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
            }
            var malla = new Mesh { name = "Arcoiris" };
            malla.SetVertices(arco); malla.SetUVs(0, uv); malla.SetTriangles(tris, 0); malla.RecalculateNormals(); malla.RecalculateBounds();
            var ag = new GameObject("Arcoiris");
            ag.transform.SetParent(neb, false);
            ag.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            ag.transform.localRotation = Quaternion.Euler(0f, (float)azar.NextDouble() * 360f, 0f);
            ag.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = ag.AddComponent<MeshRenderer>(); mr.sharedMaterial = matArco; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            n++;
        }
        return n;
    }
}

public static partial class LookFrutiger
{
    /// <summary>Textura de cartel con transparencia, nítida (sin compresión fuerte) y sin repetirse en los bordes.</summary>
    static Texture2D TexturaCartel(string ruta)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp != null && (!imp.alphaIsTransparency || imp.wrapMode != TextureWrapMode.Clamp || imp.textureCompression != TextureImporterCompression.CompressedHQ))
        {
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true;
            imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }
}

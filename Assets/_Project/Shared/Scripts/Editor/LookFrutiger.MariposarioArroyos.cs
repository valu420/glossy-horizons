// Mariposario (parte 6): más parecido a un mariposario real y menos saturado. Lo llama LookFrutiger.Mariposario.
// Los mariposarios son invernaderos abiertos y luminosos: muchas flores de néctar a media altura (donde se posan las
// mariposas), pocos arbustos, nada de árboles que tapen, y agua (arroyos, pozas, cascadas).
//   - DespejarMariposario: quita los árboles y matorrales grandes que había dentro de la cúpula (los arbustos grandes
//     que reemplazaron a los montículos de las camas, las plantas tropicales y los tallos sueltos). Las rocas quedan.
//   - Arroyos: dos arroyos de agua cristalina que salen del pozo de la cascada y rodean el jardín (uno al norte y
//     otro al sur) hasta una poza redonda cerca de la entrada. Fondo de piedritas, bordes blancos y piedras perla
//     para cruzarlos. Lo que quedaba encima del cauce se quita.
//   - FloresEnCamas: cada cama de flores se replanta con un ramillete de flores de néctar y un helecho, bajitos.
using System.Collections.Generic;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;

public static partial class LookFrutiger
{
    static int DespejarMariposario(Transform g)
    {
        int n = 0;
        foreach (var nombre in new[] { "Plantas_Tropicales", "Palmeras" })
        {
            var grupo = g.Find(nombre);
            if (grupo != null && grupo.gameObject.activeSelf) { grupo.gameObject.SetActive(false); n++; }
        }
        var camas = g.Find("Camas");
        if (camas != null)
            foreach (Transform cama in camas)
                foreach (Transform hijo in cama)
                    if (hijo.name == "Tallo" || hijo.name == "Flor") hijo.gameObject.SetActive(false);
        var arbustos = GameObject.Find(NombreArbustos);
        if (arbustos != null)
        {
            var c = g.position;
            foreach (Transform t in arbustos.transform)
            {
                if (!t.gameObject.activeSelf || t.name.StartsWith("Roca")) continue;
                var r = t.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                var b = r.bounds.center;
                if (new Vector2(b.x - c.x, b.z - c.z).magnitude > RadioMariposario) continue;
                t.gameObject.SetActive(false); n++;
            }
        }
        return n;
    }

    // ------------------------------------------------------------------ arroyos
    static readonly Vector2[][] CaucesArroyos =
    {
        new[] { new Vector2(-12.6f, 2.6f), new Vector2(-11.2f, 5.4f), new Vector2(-9.6f, 7.6f), new Vector2(-6.8f, 10.0f), new Vector2(-3.0f, 12.7f),
                new Vector2(1.5f, 14.5f), new Vector2(5.8f, 15.3f), new Vector2(9.0f, 15.6f) },
        new[] { new Vector2(-12.6f, -2.6f), new Vector2(-11.2f, -5.4f), new Vector2(-9.6f, -7.6f), new Vector2(-6.8f, -10.0f), new Vector2(-3.0f, -12.7f),
                new Vector2(1.5f, -14.5f), new Vector2(5.8f, -15.3f), new Vector2(9.0f, -15.6f) },
    };
    const float AnchoArroyo = 1.25f, RadioPoza = 1.5f;

    static List<Vector2> CurvaSuave(Vector2[] ctrl, int porTramo)
    {
        var pts = new List<Vector2>();
        int m = ctrl.Length;
        for (int i = 0; i < m - 1; i++)
        {
            Vector2 p0 = ctrl[Mathf.Max(i - 1, 0)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Mathf.Min(i + 2, m - 1)];
            for (int k = 0; k < porTramo; k++)
            {
                float t = k / (float)porTramo, t2 = t * t, t3 = t2 * t;
                pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        pts.Add(ctrl[m - 1]);
        return pts;
    }

    static float DistanciaALinea(Vector2 p, List<Vector2> linea)
    {
        float mejor = float.MaxValue;
        for (int i = 0; i < linea.Count - 1; i++)
        {
            var a = linea[i]; var ab = linea[i + 1] - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            mejor = Mathf.Min(mejor, (a + ab * t - p).magnitude);
        }
        return mejor;
    }

    static int Arroyos(Transform g, Transform raiz, List<(Vector2 p, float r)> ocupados, Material blanco)
    {
        var agua = AguaMariposario();
        var fondo = MaterialTexturaMariposario("Mariposario_FondoEstanque", "T_FondoEstanque.png", null, 0.7f, Color.white);
        var perla = HP.Candy("Mariposario_Perla", new Color(1f, 0.98f, 0.96f), 0.97f);
        var gA = HP.Group("Arroyos", raiz, Vector3.zero);
        int n = 0;

        // lo que quedaba encima de los cauces (camas, arbustos) se quita
        var candidatos = new List<Transform>();
        var camas = g.Find("Camas");
        if (camas != null) foreach (Transform t in camas) candidatos.Add(t);
        var arbustos = GameObject.Find(NombreArbustos);
        if (arbustos != null) foreach (Transform t in arbustos.transform) candidatos.Add(t);

        foreach (var cauce in CaucesArroyos)
        {
            var curva = CurvaSuave(cauce, 10);
            var linea = new List<Vector3>();
            foreach (var p in curva) linea.Add(new Vector3(p.x, 0f, p.y));
            var a = HP.Group("Arroyo_" + (++n), gA, Vector3.zero);
            Franja(a, "Fondo", linea, false, AnchoArroyo, 0f, 0.056f, fondo);
            Franja(a, "Agua", linea, false, AnchoArroyo, 0f, 0.07f, agua);
            foreach (var lado in new[] { -1f, 1f })
                Franja(a, "Borde", linea, false, 0.14f, lado * (AnchoArroyo * 0.5f + 0.05f), 0.075f, blanco);

            // poza redonda al final
            var fin = cauce[cauce.Length - 1];
            var poza = HP.Group("Poza", a, new Vector3(fin.x, 0f, fin.y));
            Disco(poza, "Fondo", RadioPoza, 0.056f, 1.4f, fondo);
            Disco(poza, "Agua", RadioPoza + 0.02f, 0.07f, 1.4f, agua);
            var aro = new List<Vector3>();
            for (int i = 0; i < 48; i++) aro.Add(HP.Ring(i * 7.5f, RadioPoza + 0.1f));
            Franja(poza, "Borde", aro, true, 0.2f, 0f, 0.076f, blanco);

            // piedras perla para cruzar (dos pasos)
            foreach (float f in new[] { 0.4f, 0.72f })
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(f * (curva.Count - 1)), 1, curva.Count - 2);
                var dir = (curva[i + 1] - curva[i - 1]).normalized;
                var lado = new Vector2(-dir.y, dir.x);
                for (int k = -1; k <= 1; k++)
                {
                    var q = curva[i] + lado * (k * 0.42f);
                    HP.Prim(PrimitiveType.Cylinder, "Piedra_Perla", a, new Vector3(q.x, 0.085f, q.y), new Vector3(0.46f, 0.02f, 0.4f), perla, new Vector3(0f, Random.Range(0f, 360f), 0f), false);
                }
            }
            foreach (var r in a.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // las plantas que se pongan después lo esquivan
            for (int i = 0; i < curva.Count; i += 2) ocupados.Add((curva[i], AnchoArroyo * 0.75f));
            ocupados.Add((fin, RadioPoza + 0.6f));
            var curvaConPoza = new List<Vector2>(curva) { fin };
            foreach (var t in candidatos)
            {
                if (t == null || !t.gameObject.activeSelf) continue;
                var rend = t.GetComponentInChildren<Renderer>();
                if (rend == null) continue;
                var b = rend.bounds;
                var local = g.InverseTransformPoint(b.center);
                var p = new Vector2(local.x, local.z);
                float radio = Mathf.Min(Mathf.Max(b.extents.x, b.extents.z), 1.5f);
                bool encima = DistanciaALinea(p, curvaConPoza) < AnchoArroyo * 0.5f + radio * 0.6f || (p - fin).magnitude < RadioPoza + radio * 0.6f;
                if (encima) t.gameObject.SetActive(false);
            }
        }
        return n;
    }

    // ------------------------------------------------------------------ flores de néctar en las camas
    static int FloresEnCamas(Transform g, Transform padre, GameObject[] flores, GameObject[] helechos,
                             Dictionary<string, Material> mats, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var camas = g.Find("Camas");
        if (camas == null) return 0;
        int n = 0;
        foreach (Transform cama in camas)
        {
            if (!cama.gameObject.activeInHierarchy) continue;
            var c = new Vector2(cama.localPosition.x, cama.localPosition.z);
            var h = helechos[azar.Next(helechos.Length)];
            if (h != null)
            {
                var go = Colocar(padre, h, g.TransformPoint(new Vector3(c.x, 0.05f, c.y)), 1f, Az(0f, 360f), mats, false);
                AjustarAltura(go, Az(0.6f, 0.85f)); n++;
            }
            int cuantas = 7 + azar.Next(0, 4);
            for (int k = 0; k < cuantas; k++)
            {
                float a = Az(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Az(0.1f, 1f)) * 1.2f;
                var p = c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                var f = flores[azar.Next(flores.Length)];
                if (f == null) continue;
                var go = Colocar(padre, f, g.TransformPoint(new Vector3(p.x, 0.05f, p.y)), 1f, Az(0f, 360f), mats, false);
                AjustarAltura(go, Az(0.4f, 0.7f)); n++;
            }
            ocupados.Add((c, 1.5f));
        }
        return n;
    }
}

public static partial class LookFrutiger
{
    // ------------------------------------------------------------------ relieve: lomas
    // Lomas suaves cubiertas de hojitas: le quitan lo plano al jardín y levantan los macizos de flores.
    static readonly List<(Vector2 c, float r, float h)> lomas = new List<(Vector2, float, float)>();

    static float AlturaLomas(Vector2 p)
    {
        float y = 0f;
        foreach (var (c, r, h) in lomas)
        {
            float d = (p - c).magnitude / r;
            if (d < 1.7f) y += h * Mathf.Exp(-d * d * 2.2f);
        }
        return y;
    }

    static int Lomas(Transform g, Transform raiz, List<(Vector2 p, float r)> ocupados)
    {
        lomas.Clear();
        var suelo = MaterialTexturaMariposario("Mariposario_SueloHojas", "T_SueloMariposario.png", null, 0.18f, Color.white);
        var cauces = new List<List<Vector2>>();
        foreach (var c in CaucesArroyos) { var l = CurvaSuave(c, 10); l.Add(c[c.Length - 1]); cauces.Add(l); }
        var candidatas = new (float r, float ang, float radio, float alto)[]
        {
            (15f, 32f, 3.6f, 1.0f), (15f, -32f, 3.6f, 1.0f), (19.2f, 100f, 2.8f, 0.85f), (19.2f, -100f, 2.8f, 0.85f),
            (18.6f, 132f, 3.0f, 0.9f), (18.6f, -132f, 3.0f, 0.9f), (11.4f, 22f, 2.2f, 0.6f), (11.4f, -22f, 2.2f, 0.6f),
            (19.5f, 62f, 2.4f, 0.7f), (19.5f, -62f, 2.4f, 0.7f),
        };
        var gL = HP.Group("Lomas", raiz, Vector3.zero);
        foreach (var (rr, ang, radio, alto) in candidatas)
        {
            var c3 = HP.Ring(ang, rr); var c = new Vector2(c3.x, c3.z);
            bool libre = c.x < 0f || Mathf.Abs(c.y) > AnchoEntradaMariposario * 0.5f + radio * 0.8f + 0.6f;
            foreach (var cauce in cauces) if (DistanciaALinea(c, cauce) < radio * 0.8f + 0.9f) libre = false;
            foreach (var (q, rq) in ocupados) if ((q - c).magnitude < radio * 0.7f + rq) { libre = false; break; }
            if (c.magnitude + radio * 0.9f > RadioMariposario - 0.6f) libre = false;
            if (!libre) continue;
            lomas.Add((c, radio, alto));
            Loma(gL, c, radio, alto, suelo);
        }
        return lomas.Count;
    }

    static void Loma(Transform padre, Vector2 c, float radio, float alto, Material mat)
    {
        const int Anillos = 18, N = 48;
        float rMax = radio * 1.7f;
        var v = new List<Vector3> { new Vector3(c.x, alto + 0.05f, c.y) };
        var uv = new List<Vector2> { c / 2.6f };
        var t = new List<int>();
        for (int k = 1; k <= Anillos; k++)
            for (int i = 0; i < N; i++)
            {
                float r = rMax * k / Anillos, a = i * Mathf.PI * 2f / N;
                // borde un poco ondulado para que no sea un círculo perfecto
                r *= 1f + 0.08f * Mathf.Sin(a * 3f + c.x) * (k / (float)Anillos);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float d = r / radio;
                float y = alto * Mathf.Exp(-d * d * 2.2f) + 0.05f - (k == Anillos ? 0.06f : 0f);
                v.Add(new Vector3(p.x, y, p.y)); uv.Add(p / 2.6f);
            }
        for (int i = 0; i < N; i++) t.AddRange(new[] { 0, 1 + (i + 1) % N, 1 + i });
        for (int k = 1; k < Anillos; k++)
        {
            int a0 = 1 + (k - 1) * N, b0 = 1 + k * N;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                t.AddRange(new[] { a0 + i, a0 + j, b0 + i, b0 + i, a0 + j, b0 + j });
            }
        }
        CrearMalla(padre, "Loma", v, uv, t, mat);
        var go = padre.GetChild(padre.childCount - 1).gameObject;
        go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
    }

    // ------------------------------------------------------------------ flores de néctar (modelos nuevos)
    static int FloresNectar(Transform g, Transform padre, List<(Vector2 p, float r)> ocupados, System.Random azar)
    {
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        var hoja = HP.Candy("Flor_Hoja", new Color(0.18f, 0.6f, 0.13f), 0.8f);
        var tallo = HP.Candy("Flor_Tallo", new Color(0.26f, 0.58f, 0.15f), 0.6f);
        var centro = HP.Candy("Flor_Centro", new Color(1f, 0.8f, 0.12f), 0.7f);
        Material P(string n, Color c) => HP.Candy("Flor_Petalo_" + n, c, 0.9f);
        var magenta = P("Magenta", new Color(1f, 0.2f, 0.55f)); var rojo = P("Rojo", new Color(1f, 0.18f, 0.22f));
        var coral = P("Coral", new Color(1f, 0.48f, 0.36f)); var amarillo = P("Amarillo", new Color(1f, 0.82f, 0.12f));
        var naranja = P("Naranja", new Color(1f, 0.45f, 0.08f)); var rosa = P("Rosa", new Color(1f, 0.52f, 0.76f));
        var violeta = P("Violeta", new Color(0.62f, 0.36f, 1f)); var lila = P("Lila", new Color(0.75f, 0.55f, 1f));
        var crema = P("Crema", new Color(1f, 0.95f, 0.75f)); var blancoP = P("Blanco", new Color(1f, 1f, 1f));
        var tipos = new (GameObject modelo, Vector2 alto, (Material a, Material b)[] colores)[]
        {
            (ModeloMariposario("Flor_Hibisco"), new Vector2(1.05f, 1.35f), new[] { (magenta, magenta), (rojo, rojo), (coral, coral), (amarillo, amarillo) }),
            (ModeloMariposario("Flor_Tulipan"), new Vector2(0.7f, 0.95f), new[] { (naranja, naranja), (rosa, rosa), (violeta, violeta), (rojo, rojo) }),
            (ModeloMariposario("Flor_Racimo"), new Vector2(0.75f, 1.0f), new[] { (naranja, amarillo), (rosa, crema), (lila, blancoP), (rojo, amarillo) }),
            (ModeloMariposario("Flor_Margarita"), new Vector2(0.6f, 0.8f), new[] { (blancoP, blancoP), (rosa, rosa), (amarillo, amarillo), (blancoP, blancoP) }),
        };
        int n = 0;
        void Flor(int tipo, int color, Vector2 p)
        {
            var (modelo, alto, colores) = tipos[tipo];
            if (modelo == null) return;
            var (a, b) = colores[color % colores.Length];
            var go = Instanciar(modelo, padre, Vector3.zero, Az(0f, 360f), 1f, nom =>
                nom.StartsWith("Petalo2") ? b : nom.StartsWith("Petalo") ? a : nom.StartsWith("Centro") ? centro : nom.StartsWith("Hoja") ? hoja : tallo);
            go.transform.position = g.TransformPoint(new Vector3(p.x, 0.04f + AlturaLomas(p), p.y));
            AjustarAltura(go, Az(alto.x, alto.y));
            foreach (var t in go.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("Posadero")) t.gameObject.AddComponent<FlorPosadero>();
            ocupados.Add((p, 0.35f));
            n++;
        }
        bool Libre(Vector2 p)
        {
            if (p.magnitude > RadioMariposario - 0.8f || p.magnitude < RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f + 0.4f) return false;
            if (p.x > 0f && Mathf.Abs(p.y) < AnchoEntradaMariposario * 0.5f + 0.5f) return false;
            foreach (var (q, rq) in ocupados) if ((q - p).magnitude < rq * 0.85f + 0.3f) return false;
            return true;
        }
        // macizos en las lomas (uno o dos tipos por loma, de un mismo color)
        foreach (var (c, r, h) in lomas)
        {
            int t1 = azar.Next(tipos.Length), t2 = azar.Next(tipos.Length), col = azar.Next(4);
            int cuantas = 16 + azar.Next(0, 8);
            for (int k = 0, puestas = 0; k < cuantas * 3 && puestas < cuantas; k++)
            {
                float a = Az(0f, Mathf.PI * 2f), rr = Mathf.Sqrt(Az(0f, 1f)) * r * 0.85f;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                if (!Libre(p)) continue;
                Flor(rr < r * 0.45f ? t1 : t2, col, p); puestas++;
            }
        }
        // a la orilla de los arroyos, grupitos de tres
        foreach (var cauce in CaucesArroyos)
        {
            var curva = CurvaSuave(cauce, 10);
            for (int i = 3; i < curva.Count - 2; i += 4)
            {
                var dir = (curva[i + 1] - curva[i - 1]).normalized;
                var lado = new Vector2(-dir.y, dir.x) * ((i / 4) % 2 == 0 ? 1f : -1f);
                int tipo = azar.Next(tipos.Length), col = azar.Next(4);
                for (int k = 0; k < 3; k++)
                {
                    var p = curva[i] + lado * Az(1.05f, 1.6f) + dir * Az(-0.5f, 0.5f);
                    if (Libre(p)) Flor(tipo, col, p);
                }
            }
        }
        // a lo largo del camino del estanque, entre el mobiliario
        for (int i = 0; i < 26; i++)
        {
            var p0 = HP.Ring(Az(0f, 360f), Az(10.0f, 11.2f));
            int tipo = azar.Next(tipos.Length), col = azar.Next(4);
            for (int k = 0; k < 4; k++)
            {
                var p = new Vector2(p0.x, p0.z) + new Vector2(Az(-0.5f, 0.5f), Az(-0.5f, 0.5f));
                if (Libre(p)) Flor(tipo, col, p);
            }
        }
        return n;
    }
}

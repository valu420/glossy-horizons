// Playita del mirador: desde la plataforma (lado del mar, 0° = este) sale un pasillo de tablones con barandilla
// de vidrio, una escalera que baja por el acantilado y una mini playa de arena a ras del agua para ver a los
// delfines de cerca (sin bancas). Paredes invisibles alrededor de la arena para no caerse al mar.
// Lo llama LookFrutiger.Mirador (Glossy Horizons > Hub > Mirador > Mejorar, o al dar Play).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using VB = GlossyHorizons.Core.EditorTools.HubViewpointBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const float AnchoEscalera = 2.2f;
    const float HuellaPeldano = 0.32f;
    const float RadioPlaya = 6.5f;

    /// <summary>Arma la playita. Devuelve el centro (XZ) de la arena.</summary>
    static Vector3 PlayaMirador(Transform zona, float mar, float borde)
    {
        var vieja = zona.Find("Playita");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
        var g = new GameObject("Playita").transform;
        g.SetParent(zona, false);
        g.position = Vector3.zero; g.rotation = Quaternion.identity;

        var plataforma = zona.Find("Plataforma");
        float pisoDeck = plataforma != null ? plataforma.position.y + 0.5f : mar + 4f;   // DeckH = 0.5
        float arenaY = mar + 0.35f;
        float caida = pisoDeck - arenaY;
        int peldanos = Mathf.Max(4, Mathf.CeilToInt(caida / 0.185f));
        float subida = caida / peldanos;
        float largoEsc = peldanos * HuellaPeldano;

        float xDeck = VB.DeckX + VB.DeckR - 0.6f;               // borde de la plataforma (adentro de la barandilla)
        float xEsc = Mathf.Max(borde - 0.4f, xDeck + 1.2f);     // donde empieza a bajar
        float xFin = xEsc + largoEsc;
        var centroPlaya = new Vector3(xFin + RadioPlaya * 0.55f, arenaY, 0f);

        var madera = MaterialTablones("Mirador_Tablones_Pasillo", 1.4f);
        var arena = MaterialArena();
        float mitad = AnchoEscalera * 0.5f;

        // --- abrir la barandilla de la plataforma frente al mar (los tramos que tocan 0°)
        var baranda = plataforma != null ? plataforma.Find("Barandilla") : null;
        if (baranda != null)
            foreach (var n in new[] { "Pasamanos_07", "Pasamanos_08", "Vidrio_07", "Vidrio_08", "Poste_07", "Perilla_07" })
            { var t = baranda.Find(n); if (t != null) t.gameObject.SetActive(false); }

        // --- quitar rocas/arbustos de la orilla que estorben el paso, y abrir el muro invisible de la isla
        Transform isla = null;
        foreach (var go in zona.gameObject.scene.GetRootGameObjects()) if (go.name == "Isla") isla = go.transform;
        bool EnPaso(Vector3 p) => Mathf.Abs(p.z) < mitad + 1.2f && p.x > xDeck - 1f && p.x < xFin + 2f;
        if (isla != null)
        {
            var deco = isla.Find("Borde_Decoracion");
            if (deco != null) foreach (Transform t in deco) if (EnPaso(t.position)) t.gameObject.SetActive(false);
            var espuma = isla.Find("Espuma");
            if (espuma != null) foreach (Transform t in espuma) if (EnPaso(t.position)) t.gameObject.SetActive(false);
            var muro = isla.Find("Muro_Invisible");
            if (muro != null && muro.TryGetComponent<MeshCollider>(out var mc) && mc.sharedMesh != null)
            {
                var m = mc.sharedMesh; var vs = m.vertices; var tri = m.triangles; var quedan = new List<int>();
                for (int i = 0; i < tri.Length; i += 3)
                {
                    var c = muro.TransformPoint((vs[tri[i]] + vs[tri[i + 1]] + vs[tri[i + 2]]) / 3f);
                    if (EnPaso(c)) continue;
                    quedan.Add(tri[i]); quedan.Add(tri[i + 1]); quedan.Add(tri[i + 2]);
                }
                if (quedan.Count < tri.Length)
                {
                    var nueva = new Mesh { name = "Muro_Invisible_Mesh", indexFormat = m.indexFormat };
                    nueva.SetVertices(vs); nueva.SetTriangles(quedan, 0); nueva.RecalculateBounds();
                    mc.sharedMesh = nueva;
                }
            }
        }

        // --- pasillo de tablones desde la plataforma hasta el borde del acantilado
        float largoPasillo = xEsc - xDeck;
        var pasillo = HP.Prim(PrimitiveType.Cube, "Pasillo", g, new Vector3(xDeck + largoPasillo * 0.5f, pisoDeck - 0.1f, 0f),
                              new Vector3(largoPasillo, 0.2f, AnchoEscalera), madera);
        Barandal(g, new Vector3(xDeck + 0.3f, pisoDeck, 0f), new Vector3(xEsc, pisoDeck, 0f), mitad);

        // --- escalera: peldaños de tablón, largueros blancos, rampa invisible para caminar suave
        var esc = HP.Group("Escalera", g, Vector3.zero);
        for (int i = 0; i < peldanos; i++)
        {
            float x = xEsc + (i + 0.5f) * HuellaPeldano;
            float y = pisoDeck - (i + 1) * subida;
            HP.Prim(PrimitiveType.Cube, $"Peldano_{i:00}", esc, new Vector3(x, y - 0.05f, 0f),
                    new Vector3(HuellaPeldano + 0.02f, 0.1f, AnchoEscalera), madera, collider: false);
        }
        var arriba = new Vector3(xEsc, pisoDeck, 0f);
        var abajo = new Vector3(xFin, arenaY, 0f);
        var dir = abajo - arriba;
        var rotEsc = Quaternion.LookRotation(dir.normalized, Vector3.up);
        foreach (float lado in new[] { -1f, 1f })
        {
            var larguero = HP.Prim(PrimitiveType.Cube, "Larguero", esc, (arriba + abajo) * 0.5f + new Vector3(0f, -0.2f, lado * (mitad + 0.06f)),
                                   new Vector3(0.12f, 0.4f, dir.magnitude + 0.3f), HP.mWhite, collider: false);
            larguero.transform.rotation = rotEsc;
        }
        var rampa = new GameObject("Rampa_Invisible");
        rampa.transform.SetParent(esc, false);
        rampa.transform.position = (arriba + abajo) * 0.5f - rotEsc * Vector3.up * 0.06f;
        rampa.transform.rotation = rotEsc;
        var bc = rampa.AddComponent<BoxCollider>();
        bc.size = new Vector3(AnchoEscalera, 0.12f, dir.magnitude + 0.2f);
        Barandal(g, arriba, abajo, mitad);
        // pilares blancos hasta el agua
        foreach (float u in new[] { 0.45f, 0.85f })
        {
            var p = Vector3.Lerp(arriba, abajo, u);
            float alto = p.y - (mar - 1.5f);
            foreach (float lado in new[] { -1f, 1f })
                HP.Prim(PrimitiveType.Cylinder, "Pilar", esc, new Vector3(p.x, p.y - alto * 0.5f - 0.3f, lado * mitad), new Vector3(0.22f, alto * 0.5f, 0.22f), HP.mWhite, collider: false);
        }

        // --- la playita: arena a ras del agua que se hunde suave en el mar
        var malla = MallaPlaya(RadioPlaya, mar - 0.6f - arenaY);
        var playa = new GameObject("Arena");
        playa.transform.SetParent(g, false);
        playa.transform.position = centroPlaya;
        playa.AddComponent<MeshFilter>().sharedMesh = malla;
        playa.AddComponent<MeshRenderer>().sharedMaterial = arena;
        playa.AddComponent<MeshCollider>().sharedMesh = malla;

        // paredes invisibles alrededor de la parte seca, salvo por donde llega la escalera (lado oeste)
        var muros = HP.Group("Muros_Invisibles", g, Vector3.zero);
        int nMuros = 20;
        float rMuro = RadioPlaya * 0.82f;
        for (int i = 0; i < nMuros; i++)
        {
            float a = (i + 0.5f) / nMuros * 360f;
            var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad));
            var pm = centroPlaya + d * rMuro;
            if (pm.x < xFin + 0.5f && Mathf.Abs(pm.z) < mitad + 0.6f) continue;      // la entrada de la escalera
            var w = new GameObject($"Muro_{i:00}");
            w.transform.SetParent(muros, false);
            w.transform.position = pm + Vector3.up * 1.5f;
            w.transform.rotation = Quaternion.LookRotation(d);
            w.AddComponent<BoxCollider>().size = new Vector3(2f * Mathf.PI * rMuro / nMuros + 0.3f, 3f, 0.3f);
        }

        // detalles: dos rocas y faroles de orbe
        var roca = HP.Candy("Playa_Roca", new Color(0.62f, 0.6f, 0.57f), 0.35f);
        HP.Prim(PrimitiveType.Sphere, "Roca_1", g, centroPlaya + new Vector3(1.8f, -0.1f, 3.6f), new Vector3(1.6f, 0.8f, 1.2f), roca, new Vector3(0f, 30f, 0f));
        HP.Prim(PrimitiveType.Sphere, "Roca_2", g, centroPlaya + new Vector3(3.2f, -0.2f, 2.8f), new Vector3(0.9f, 0.5f, 0.8f), roca, new Vector3(0f, 70f, 0f));
        foreach (float z in new[] { -2.4f, 2.4f })
        {
            var p = centroPlaya + new Vector3(-RadioPlaya * 0.5f, 0f, z);
            HP.Prim(PrimitiveType.Cylinder, "Farol_Poste", g, p + Vector3.up * 0.7f, new Vector3(0.1f, 0.7f, 0.1f), HP.mChrome, collider: false);
            HP.Prim(PrimitiveType.Sphere, "Farol_Orbe", g, p + Vector3.up * 1.5f, Vector3.one * 0.32f, HP.mAqua, collider: false);
        }

        Debug.Log($"[Mirador] Playita: pasillo {largoPasillo:0.0} m, escalera de {peldanos} peldaños ({caida:0.0} m), arena en x={centroPlaya.x:0.0}.");
        return centroPlaya;
    }

    /// <summary>Barandilla de cromo y vidrio a los dos lados de un tramo (con colisión: no se cae nadie).</summary>
    static void Barandal(Transform g, Vector3 desde, Vector3 hasta, float mitad)
    {
        var d = hasta - desde;
        int tramos = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 1.8f));
        foreach (float lado in new[] { -1f, 1f })
        {
            var off = new Vector3(0f, 0f, lado * (mitad + 0.05f));
            for (int i = 0; i <= tramos; i++)
            {
                var p = desde + d * ((float)i / tramos) + off;
                HP.Prim(PrimitiveType.Cylinder, "Poste", g, p + Vector3.up * 0.55f, new Vector3(0.1f, 0.55f, 0.1f), HP.mChrome, collider: false);
                HP.Prim(PrimitiveType.Sphere, "Perilla", g, p + Vector3.up * 1.15f, Vector3.one * 0.17f, HP.mAqua, collider: false);
            }
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            var mid = (desde + hasta) * 0.5f + off;
            var pasamanos = HP.Prim(PrimitiveType.Cube, "Pasamanos", g, mid + Vector3.up * 1.1f, new Vector3(0.08f, 0.07f, d.magnitude + 0.05f), HP.mChrome, collider: false);
            pasamanos.transform.rotation = rot;
            var vidrio = HP.Prim(PrimitiveType.Cube, "Vidrio", g, mid + Vector3.up * 0.6f, new Vector3(0.04f, 0.85f, d.magnitude - 0.05f), HP.mGlass, collider: false);
            vidrio.transform.rotation = rot;
            // colisión alta y recta (más fácil para el personaje que el vidrio inclinado)
            var muro = new GameObject("Baranda_Colision");
            muro.transform.SetParent(g, false);
            muro.transform.position = mid + Vector3.up * 1f;
            muro.transform.rotation = rot;
            muro.AddComponent<BoxCollider>().size = new Vector3(0.2f, 2.4f, d.magnitude);
        }
    }

    /// <summary>Disco de arena: plano en el centro y bajando suave hasta 'hundir' (negativo) en la orilla, con borde irregular.</summary>
    static Mesh MallaPlaya(float radio, float hundir)
    {
        const int anillos = 14, lados = 48;
        var vs = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { Vector2.zero }; var tri = new List<int>();
        for (int a = 1; a <= anillos; a++)
        {
            float u = (float)a / anillos;
            for (int l = 0; l < lados; l++)
            {
                float ang = (float)l / lados * Mathf.PI * 2f;
                float irregular = 1f + 0.12f * Mathf.Sin(ang * 3f + 0.7f) + 0.06f * Mathf.Sin(ang * 7f + 2f);
                float r = u * radio * irregular;
                float caida = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, u));
                float y = hundir * caida + 0.04f * Mathf.Sin(ang * 5f) * (1f - caida);
                var p = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                vs.Add(p); uv.Add(new Vector2(p.x, p.z) / 3.5f);
            }
        }
        for (int l = 0; l < lados; l++) { tri.Add(0); tri.Add(1 + (l + 1) % lados); tri.Add(1 + l); }
        for (int a = 1; a < anillos; a++)
            for (int l = 0; l < lados; l++)
            {
                int i0 = 1 + (a - 1) * lados + l, i1 = 1 + (a - 1) * lados + (l + 1) % lados;
                int j0 = i0 + lados, j1 = i1 + lados;
                tri.AddRange(new[] { i0, i1, j0, i1, j1, j0 });
            }
        var m = new Mesh { name = "Playa_Mirador" };
        m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    static Material MaterialArena()
    {
        string ruta = $"{CarpetaMatsMirador}/Mirador_Arena.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Mirador_Arena" };
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexMirador}/T_Mirador_Arena.png"));
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexMirador}/T_Mirador_Arena_Normal.png");
        if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 0.7f); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", 0.18f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }
}

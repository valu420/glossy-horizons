#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using GlossyHorizons.DarkAero;

/// <summary>
/// Crea el pez koi holografico gigante de Dark Aero: genera la malla (Models/Koi_Holograma.asset), el material
/// (Materials/DA_Holograma_Koi.mat), el prefab (Prefabs/Pez_Holograma_Gigante.prefab) y lo coloca en el cielo de la escena.
/// Se puede volver a ejecutar cuando se quiera: Glossy Horizons > Dark Aero > Crear pez holograma gigante.
/// </summary>
public static class PezHologramaBuilder
{
    const string Carpeta = "Assets/_Project/Zones/DarkAero";
    const string RutaMalla = Carpeta + "/Models/Koi_Holograma.asset";
    const string RutaMaterial = Carpeta + "/Materials/DA_Holograma_Koi.mat";
    const string RutaPrefab = Carpeta + "/Prefabs/Pez_Holograma_Gigante.prefab";
    const float Largo = 90f;      // metros que mide el pez en el mundo

    [MenuItem("Glossy Horizons/Dark Aero/Crear pez holograma gigante")]
    public static string Crear()
    {
        AssetDatabase.ImportAsset(Carpeta + "/Shaders/DA_Holograma.shader");
        var shader = Shader.Find("GlossyHorizons/DA_Holograma");
        if (shader == null) return "No se encontro el shader GlossyHorizons/DA_Holograma";

        // ---- malla ----
        var malla = ConstruirKoi();
        var existente = AssetDatabase.LoadAssetAtPath<Mesh>(RutaMalla);
        if (existente != null) { EditorUtility.CopySerialized(malla, existente); malla = existente; }
        else AssetDatabase.CreateAsset(malla, RutaMalla);

        // ---- material ----
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, RutaMaterial); }
        mat.shader = shader;
        mat.SetColor("_ColorA", new Color(1f, 0.42f, 0.06f, 1f));
        mat.SetColor("_ColorB", new Color(0.1f, 0.9f, 1f, 1f));
        mat.renderQueue = 3010;
        EditorUtility.SetDirty(mat);

        // ---- prefab ----
        var go = new GameObject("Pez_Holograma_Gigante");
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        go.transform.localScale = Vector3.one * Largo;
        go.AddComponent<PezHologramaGigante>();
        CrearPixeles(go.transform);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, RutaPrefab);
        UnityEngine.Object.DestroyImmediate(go);

        // ---- escena ----
        var escena = SceneManager.GetActiveScene();
        if (escena.name != "Zone_DarkAero") escena = EditorSceneManager.OpenScene(Carpeta + "/Scenes/Zone_DarkAero.unity", OpenSceneMode.Single);
        foreach (var raiz in escena.GetRootGameObjects()) if (raiz.name == "Cielo_Holograma") UnityEngine.Object.DestroyImmediate(raiz);
        var cielo = new GameObject("Cielo_Holograma");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cielo.transform);
        inst.name = "Pez_Holograma_Gigante";
        EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        return "OK: pez holograma creado (" + malla.vertexCount + " vertices)";
    }

    // Chispas digitales que sueltan el cuerpo y se quedan atras. Tamano en metros (no escala con el pez).
    static void CrearPixeles(Transform padre)
    {
        var go = new GameObject("Chispas_Digitales"); go.transform.SetParent(padre, false);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
        var m = ps.main; m.loop = true; m.playOnAwake = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Local; m.maxParticles = 220;
        m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
        m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f, 0.8f), new Color(0.2f, 0.95f, 1f, 0.8f));
        var em = ps.emission; em.rateOverTime = 40f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(14f, 16f, 64f);          // metros reales (ScalingMode.Local ignora la escala del pez)
        sh.position = new Vector3(0f, 0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rd = go.GetComponent<ParticleSystemRenderer>();
        rd.renderMode = ParticleSystemRenderMode.Billboard;
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rd.receiveShadows = false;
        var matP = AssetDatabase.LoadAssetAtPath<Material>(Carpeta + "/Materials/DA_Particula.mat");
        if (matP != null) rd.sharedMaterial = matP;
        go.transform.localScale = Vector3.one;
    }

    // ================= Malla del koi (largo 1, cabeza en +Z, cola en -Z) =================
    // Color de vertice: R = cuanto se mece la aleta, G = cuanto ondula (crece hacia la cola), B = 1 si es aleta.
    static Mesh ConstruirKoi()
    {
        var verts = new List<Vector3>(); var cols = new List<Color>(); var uvs = new List<Vector2>(); var tris = new List<int>();

        void Rejilla(int nu, int nv, Func<float, float, Vector3> pos, Func<float, float, Color> color)
        {
            int baseIdx = verts.Count;
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    verts.Add(pos(u, v)); cols.Add(color(u, v)); uvs.Add(new Vector2(u, v));
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    int a = baseIdx + i * (nv + 1) + j, b = a + 1, c = a + (nv + 1), d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
        }

        Func<float, float> perfil = t => t < 0.28f
            ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((0.28f - t) / 0.28f, 2f)))
            : Mathf.SmoothStep(1f, 0.1f, (t - 0.28f) / 0.72f);
        Func<float, float> sway = t => Mathf.Pow(Mathf.Clamp01(t), 1.6f);

        // cuerpo: giro completo alrededor del eje Z (v) y a lo largo (u = 0 hocico .. 1 cola)
        Rejilla(56, 24,
            (u, v) =>
            {
                float s = perfil(u), a = v * 2f * Mathf.PI;
                return new Vector3(0.15f * s * Mathf.Cos(a), 0.19f * s * Mathf.Sin(a) + 0.02f * Mathf.Sin(Mathf.PI * u) , 0.5f - u);
            },
            (u, v) => new Color(0f, sway(u), 0f, 1f));

        // aleta de la cola: abanico vertical con la punta partida
        Rejilla(10, 14,
            (u, w) =>
            {
                float v = w * 2f - 1f;
                float alto = 0.03f + 0.30f * Mathf.Pow(u, 0.75f);
                return new Vector3(0f, v * alto, -0.48f - u * 0.30f - Mathf.Pow(Mathf.Abs(v), 1.6f) * 0.14f * u);
            },
            (u, w) => new Color(Mathf.Pow(u, 1.2f), 1f, 1f, 1f));

        // aleta dorsal
        Rejilla(10, 6,
            (u, w) =>
            {
                float t = Mathf.Lerp(0.28f, 0.64f, u);
                float s = perfil(t);
                float altoMax = 0.24f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.92f + 0.04f)) * (1f - 0.35f * u);
                return new Vector3(0f, 0.19f * s + 0.01f + w * altoMax, 0.5f - t - w * 0.09f);
            },
            (u, w) => new Color(w * 0.7f, sway(Mathf.Lerp(0.28f, 0.64f, u)), 1f, 1f));

        // aletas pectorales (izquierda y derecha) y ventrales pequenas
        foreach (float lado in new[] { -1f, 1f })
        {
            Rejilla(8, 6,
                (u, w) => new Vector3(lado * (0.13f + u * 0.30f), -0.06f - u * 0.08f - w * 0.02f, 0.16f - u * 0.14f - w * 0.22f * (0.35f + 0.65f * u)),
                (u, w) => new Color(u * 0.9f, sway(0.34f), 1f, 1f));
            Rejilla(5, 4,
                (u, w) => new Vector3(lado * (0.08f + u * 0.12f), -0.17f - u * 0.05f, -0.05f - w * 0.16f * (0.4f + 0.6f * u)),
                (u, w) => new Color(u * 0.8f, sway(0.55f), 1f, 1f));
        }

        var mesh = new Mesh { name = "Koi_Holograma" };
        mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        // las ondulaciones del shader se salen un poco: agrandar el volumen para que no se corte al mirar de lado
        var b = mesh.bounds; b.Expand(new Vector3(0.4f, 0.2f, 0.2f)); mesh.bounds = b;
        return mesh;
    }
}
#endif

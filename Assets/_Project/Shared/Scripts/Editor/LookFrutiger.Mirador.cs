// Mirador al mar (Zona_Mirador, al este del Hub): mejoras sobre lo que arma HubViewpointBuilder.
//   - Colisiones: los cilindros de Unity traen una cápsula que, aplanada a 20 m, se vuelve una esfera invisible
//     de 10 m de radio (la "pared" que no dejaba entrar). Se cambian por la forma real del cilindro.
//   - Piso de tablones de madera encerada (T_Mirador_Tablones, de ArteFuente/Mirador/generar_mirador.py).
//   - Bancas de cristal lima, las mismas del mariposario (Shared/Models/Mariposario/Banca_Cristal).
//   - Sin telescopios.
//   - Delfines realistas animados (Shared/Models/Delfin, animaciones Legacy: nadar y jugar al saltar)
//     con silbidos, risas, clics y chapuzones en 3D (Shared/Audio/Delfines).
// Se aplica solo al dar Play con el Hub abierto (si falta la versión actual) o desde el menú
// Glossy Horizons > Hub > Mirador > Mejorar. Queda marcado con "Mirador_Mejoras_vN".
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionMirador = 8;
    const string PrefijoMirador = "Mirador_Mejoras_v";
    const string CarpetaDelfin = "Assets/_Project/Shared/Models/Delfin";
    const string CarpetaSonidosDelfin = "Assets/_Project/Shared/Audio/Delfines";
    const string CarpetaTexMirador = "Assets/_Project/Shared/Textures/Mirador";
    const string CarpetaMatsMirador = "Assets/_Project/Shared/Materials/Mirador";
    const float LargoDelfin = 3f;      // un nariz de botella grande: proporcional al personaje
    const float BajadaMar = 3.5f;      // el mar queda 3.5 m bajo la isla (antes 6: los delfines se veían muy abajo)

    [MenuItem("Glossy Horizons/Hub/Mirador/Mejorar")]
    static void MiradorMenu()
    {
        var zona = BuscarMirador();
        if (zona == null) { EditorUtility.DisplayDialog("Mirador", "No encontré Zona_Mirador en la escena abierta.", "OK"); return; }
        Mirador(zona);
        EditorSceneManager.MarkSceneDirty(zona.gameObject.scene);
        Debug.Log("[Mirador] Mejorado. Guarda la escena (Ctrl+S) y vuelve a hornear la navegación de la isla.");
    }

    /// <summary>Al dar Play: aplica las mejoras si el mirador todavía no tiene la versión actual.</summary>
    internal static void MiradorSiFalta()
    {
        var zona = BuscarMirador();
        if (zona == null) return;
        var hecho = zona.Find(PrefijoMirador + VersionMirador);
        if (hecho != null && hecho.Find("Huella_" + HuellaMirador()) != null) return;
        Mirador(zona);
        EditorSceneManager.MarkSceneDirty(zona.gameObject.scene);
        Debug.Log("[Mirador] Mejoras aplicadas (versión " + VersionMirador + "). Guarda la escena para conservarlas.");
    }

    static Transform BuscarMirador()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded) return null;
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == "Zona_Mirador") return go.transform;
        return null;
    }

    static string HuellaMirador()
    {
        long ultimo = 0;
        void Mirar(string carpeta, string patron, bool sub)
        {
            if (!System.IO.Directory.Exists(carpeta)) return;
            foreach (var a in System.IO.Directory.GetFiles(carpeta, patron, sub ? System.IO.SearchOption.AllDirectories : System.IO.SearchOption.TopDirectoryOnly))
                if (!a.EndsWith(".meta")) ultimo = System.Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        }
        Mirar("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Mirador*.cs", false);
        Mirar(CarpetaDelfin, "*", true);
        Mirar(CarpetaSonidosDelfin, "*", false);
        Mirar(CarpetaTexMirador, "*", false);
        return VersionMirador + "_" + (ultimo / System.TimeSpan.TicksPerSecond).ToString("x");
    }

    static void Mirador(Transform zona)
    {
        HP.LoadMaterials();
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder(CarpetaMatsMirador)) AssetDatabase.CreateFolder("Assets/_Project/Shared/Materials", "Mirador");

        // marca de versión (se reemplaza la anterior)
        for (int i = zona.childCount - 1; i >= 0; i--)
            if (zona.GetChild(i).name.StartsWith(PrefijoMirador)) Object.DestroyImmediate(zona.GetChild(i).gameObject);

        var plataforma = zona.Find("Plataforma");

        // ---------- sin telescopios
        var tele = plataforma != null ? plataforma.Find("Telescopios") : null;
        if (tele != null) Object.DestroyImmediate(tele.gameObject);

        // ---------- piso de tablones (la plataforma y el piso de la glorieta)
        var tablones = MaterialTablones("Mirador_Tablones", 7f);
        var tablonesGlorieta = MaterialTablones("Mirador_Tablones_Glorieta", 2.6f);
        var cubierta = plataforma != null ? plataforma.Find("Cubierta_Madera") : null;
        if (cubierta != null) cubierta.GetComponent<Renderer>().sharedMaterial = tablones;
        var glorieta = zona.Find("Glorieta/Piso");
        if (glorieta != null) glorieta.GetComponent<Renderer>().sharedMaterial = tablonesGlorieta;

        // ---------- bancas de cristal del mariposario
        int bancasN = 0;
        var mBanca = ModeloMariposario("Banca_Cristal");
        var bancas = plataforma != null ? plataforma.Find("Bancas") : null;
        if (bancas != null && mBanca != null)
        {
            var lima = Cristal("Mariposario_CristalLima", new Color(0.62f, 1f, 0.22f), 0.55f, 0.15f);
            float giroBanca = GiroFrente(mBanca, go => -AltoHorizontal(go, "Asiento"));
            foreach (Transform b in bancas)
            {
                for (int i = b.childCount - 1; i >= 0; i--) Object.DestroyImmediate(b.GetChild(i).gameObject);
                foreach (var c in b.GetComponents<Collider>()) Object.DestroyImmediate(c);
                Instanciar(mBanca, b, Vector3.zero, giroBanca, 1f, n => n.StartsWith("Base") ? HP.mChrome : lima);
                var col = b.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.47f, 0f); col.size = new Vector3(2.3f, 0.14f, 0.7f);
                bancasN++;
            }
        }

        // ---------- colisiones que coinciden con lo que se ve
        int colisiones = 0;
        foreach (var c in zona.GetComponentsInChildren<CapsuleCollider>(true))
        {
            if (!c.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cylinder")) continue;
            var go = c.gameObject;
            Object.DestroyImmediate(c);
            go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            colisiones++;
        }

        // ---------- delfines realistas
        float mar = SubirMar();
        if (float.IsNaN(mar)) { var dz = zona.GetComponentInChildren<GlossyHorizons.Core.DolphinSwim>(); mar = dz != null ? dz.seaY : -6f; }
        var playa = PlayaMirador(zona, mar, CostaEste(mar) - 2.5f);
        int delfines = DelfinesRealistas(zona, mar, playa);

        var marca = new GameObject(PrefijoMirador + VersionMirador).transform;
        marca.SetParent(zona, false);
        new GameObject("Huella_" + HuellaMirador()).transform.SetParent(marca, false);
        Debug.Log($"[Mirador] {colisiones} colisiones invisibles corregidas, {bancasN} bancas de cristal, telescopios quitados, " +
                  $"piso de tablones y {delfines} delfines animados con sonido.");
    }

    /// <summary>X donde termina la tierra al este del mirador: el vértice más al este de la isla (y de lo que haya
    /// encima del mar) en la franja frente a la plataforma. Se mira la malla, no colisiones (la isla puede no tener).</summary>
    static float CostaEste(float seaY)
    {
        float deckX = GlossyHorizons.Core.EditorTools.HubViewpointBuilder.DeckX, deckR = GlossyHorizons.Core.EditorTools.HubViewpointBuilder.DeckR;
        float costa = deckX + deckR;
        var escena = EditorSceneManager.GetActiveScene();
        foreach (var raiz in escena.GetRootGameObjects())
        {
            if (raiz.name != "Isla" && raiz.name != "Zona_Mirador") continue;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>())
            {
                var playita = raiz.transform.Find("Playita");   // lo que construimos nosotros no cuenta como costa
                if (mf.sharedMesh == null || mf.name == "Mar" || (playita != null && mf.transform.IsChildOf(playita)) || mf.GetComponentInParent<GlossyHorizons.Core.DolphinSwim>() != null) continue;
                var r = mf.GetComponent<Renderer>();
                if (r == null || !r.enabled || r.bounds.max.x < costa || r.bounds.size.x > 400f) continue;
                var mm = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = mm.MultiplyPoint3x4(v);
                    if (w.y > seaY + 0.3f && Mathf.Abs(w.z) < 16f && w.x > costa && w.x < deckX + 60f) costa = w.x;
                }
            }
        }
        Debug.Log($"[Mirador] Costa este en x={costa:0.0} (mirador en x={deckX}).");
        return Mathf.Min(costa, deckX + 40f) + 2.5f;
    }

/// <summary>Mide el delfín con sus vértices en el mundo: caja del cuerpo, punta de la cabeza (lado de los ojos) y punta de la cola.</summary>
    static bool MedirDelfin(GameObject m, out Bounds cuerpo, out Vector3 cabeza, out Vector3 cola)
    {
        cuerpo = default; cabeza = cola = Vector3.zero;
        var pts = new List<Vector3>(); Vector3 ojos = Vector3.zero; int nOjos = 0;
        foreach (var r in m.GetComponentsInChildren<Renderer>())
        {
            // pose de reposo: el vértice de la malla por la matriz del renderer (igual a lo que se dibuja sin animar)
            Vector3[] vs; var tr = r.transform;
            if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) vs = smr.sharedMesh.vertices;
            else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null) vs = mf.sharedMesh.vertices;
            else continue;
            Vector3 W(Vector3 v) => tr.TransformPoint(v);
            if (r.name.StartsWith("Eye")) { foreach (var v in vs) { ojos += W(v); nOjos++; } }
            else if (r.name.Contains("Dolphin")) foreach (var v in vs) pts.Add(W(v));
        }
        if (pts.Count == 0) return false;
        cuerpo = new Bounds(pts[0], Vector3.zero);
        foreach (var q in pts) cuerpo.Encapsulate(q);
        var refOjos = nOjos > 0 ? ojos / nOjos : cuerpo.center + Vector3.forward;
        // cola: el vértice más lejos de los ojos; cabeza: el más lejos de la cola
        float dmax = -1f; foreach (var q in pts) { float dd = (q - refOjos).sqrMagnitude; if (dd > dmax) { dmax = dd; cola = q; } }
        dmax = -1f; foreach (var q in pts) { float dd = (q - cola).sqrMagnitude; if (dd > dmax) { dmax = dd; cabeza = q; } }
        return true;
    }

        static Material MaterialTablones(string nombre, float repetir)
    {
        string ruta = $"{CarpetaMatsMirador}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexMirador}/T_Mirador_Tablones.png");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexMirador}/T_Mirador_Tablones_Normal.png");
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", color);
        m.SetTextureScale("_BaseMap", Vector2.one * repetir);
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", 0.42f);                  // madera encerada: brilla un poco
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MaterialDelfin(string nombre, Color color, float suavidad, string textura = null, string normal = null)
    {
        string ruta = $"{CarpetaMatsMirador}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", 0f);
        if (textura != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaDelfin}/Texturas/{textura}"));
        if (normal != null)
        {
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaDelfin}/Texturas/{normal}"));
            m.SetFloat("_BumpScale", 0.6f);          // relieve suave: piel lisa, sin grumos
            m.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Sube el mar (Isla/Mar) y la espuma de la orilla a BajadaMar bajo la isla. Devuelve el nivel del agua.</summary>
    static float SubirMar()
    {
        Transform isla = null;
        foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (go.name == "Isla") isla = go.transform;
        var mar = isla != null ? isla.Find("Mar") : null;
        if (mar == null) return float.NaN;
        float nuevo = isla.position.y - BajadaMar;
        float delta = nuevo - mar.position.y;
        if (Mathf.Abs(delta) > 1e-3f)
        {
            mar.position += Vector3.up * delta;
            var espuma = isla.Find("Espuma");
            if (espuma != null)
            {
                espuma.position += Vector3.up * delta;
                // con el agua más alta el acantilado está un poco más afuera: espuma más ancha para que llegue
                foreach (Transform e in espuma) e.localScale = new Vector3(4.4f, e.localScale.y, 4.4f);
            }
            Debug.Log($"[Mirador] Mar subido {delta:0.0} m (ahora en y={nuevo:0.0}).");
        }
        return nuevo + 0.02f;
    }

    static int DelfinesRealistas(Transform zona, float mar, Vector3 playa)
    {
        var grupo = zona.Find("Delfines");
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaDelfin}/Delfin.fbx");
        if (grupo == null) { Debug.LogWarning("[Mirador] No hay delfines: usa Glossy Horizons > Hub > Crear delfines (mirador)."); return 0; }
        if (modelo == null) { Debug.LogError($"[Mirador] Falta {CarpetaDelfin}/Delfin.fbx."); return 0; }

        // piel mojada y brillante (Frutiger): la textura del modelo con más brillo
        var piel = MaterialDelfin("Delfin_Piel", new Color(0.92f, 0.97f, 1f), 0.7f, "Delfin_Color.png", "Delfin_Normal.png");
        var ojo = MaterialDelfin("Delfin_Ojo", Color.white, 0.95f, "Delfin_Ojo.png");
        var boca = MaterialDelfin("Delfin_Boca", new Color(0.86f, 0.5f, 0.55f), 0.6f);
        var dientes = MaterialDelfin("Delfin_Dientes", new Color(0.96f, 0.95f, 0.9f), 0.7f);

        var sonidos = new List<AudioClip>();
        foreach (var ruta in System.IO.Directory.GetFiles(CarpetaSonidosDelfin, "Delfin_*.wav"))
        {
            string nom = System.IO.Path.GetFileNameWithoutExtension(ruta);
            if (nom == "Delfin_Chapuzon" || nom == "Delfin_Ambiente") continue;
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{CarpetaSonidosDelfin}/{nom}.wav");
            if (c != null) sonidos.Add(c);
        }
        var ambiente = AssetDatabase.LoadAssetAtPath<AudioClip>($"{CarpetaSonidosDelfin}/Delfin_Ambiente.wav");
        var chapuzon = AssetDatabase.LoadAssetAtPath<AudioClip>($"{CarpetaSonidosDelfin}/Delfin_Chapuzon.wav");

        // los círculos de nado: en el agua justo frente al mirador (antes quedaban lejos o debajo de la isla)

        int n2 = 0;
        foreach (Transform d in grupo)
        {
            var nado = d.GetComponent<GlossyHorizons.Core.DolphinSwim>();
            if (nado == null) continue;
            for (int i = d.childCount - 1; i >= 0; i--) Object.DestroyImmediate(d.GetChild(i).gameObject);
            foreach (var r in d.GetComponents<Renderer>()) Object.DestroyImmediate(r);
            foreach (var f in d.GetComponents<MeshFilter>()) Object.DestroyImmediate(f);

            // se mide sin el giro del delfín: la cabeza (donde están los ojos) hacia +Z y el largo justo
            var rot = d.rotation;
            d.rotation = Quaternion.identity;
            var m = (GameObject)PrefabUtility.InstantiatePrefab(modelo, d);
            m.name = "Modelo";
            m.transform.localPosition = Vector3.zero;
            // se mide con la malla real (los límites de un SkinnedMeshRenderer sin animar no son fiables)
            if (MedirDelfin(m, out var cuerpoB, out var cabeza, out var cola))
            {
                var dir = cabeza - cola;
                var horiz = new Vector3(dir.x, 0f, dir.z);
                var giro = Mathf.Abs(dir.y) > horiz.magnitude
                    ? Quaternion.FromToRotation(dir, Vector3.forward)
                    : Quaternion.Euler(0f, Vector3.SignedAngle(horiz, Vector3.forward, Vector3.up), 0f);
                m.transform.rotation = giro * m.transform.rotation;
                MedirDelfin(m, out cuerpoB, out cabeza, out cola);
                float largo = (cabeza - cola).magnitude;
                if (largo > 1e-4f) m.transform.localScale *= LargoDelfin / largo;
                MedirDelfin(m, out cuerpoB, out cabeza, out cola);
                m.transform.position += d.position - cuerpoB.center;      // el centro del cuerpo en el pivote
                Debug.Log($"[Mirador] {d.name}: largo {(cabeza - cola).magnitude:0.0} m.");
            }
            else Debug.LogWarning($"[Mirador] {d.name}: no pude medir el modelo del delfín.");
            d.rotation = rot;

            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name : "";
                    if (r.name.StartsWith("Eye")) mats[i] = mn.Contains("Cornea") ? HP.mGlass : ojo;
                    else if (r.name.StartsWith("Teeth")) mats[i] = dientes;
                    else if (r.name.StartsWith("Gums") || r.name.StartsWith("Tongue")) mats[i] = boca;
                    else mats[i] = piel;
                }
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;   // escalado y animado: que no desaparezca por los límites
            }
            var anim = m.GetComponent<Animation>();
            if (anim != null) anim.playAutomatically = false;

            var voz = d.GetComponent<AudioSource>();
            if (voz == null) voz = d.gameObject.AddComponent<AudioSource>();
            voz.playOnAwake = false; voz.spatialBlend = 1f; voz.dopplerLevel = 0f;
            voz.rolloffMode = AudioRolloffMode.Linear; voz.minDistance = 10f; voz.maxDistance = 50f; voz.volume = 1f;   // se oyen al acercarse
            // manada: la misma ruta ovalada frente al mirador, uno detrás del otro, saltos encadenados
            // frente a la playita: pasan a pocos metros de la arena
            nado.center = new Vector3(playa.x + RadioPlaya + 6f, 0f, playa.z);
            nado.radius = 4.5f; nado.radioZ = 9f; nado.clockwise = false;
            nado.indice = n2;
            nado.separacion = 3.8f;
            nado.retrasoSalto = 0.5f;
            nado.lateral = n2 % 2 == 0 ? 0f : 0.9f;      // el del medio un poco corrido: no van en fila rígida
            nado.speed = 3.8f;
            nado.dive = 0.5f;
            nado.jumpHeight = 1.6f;
            nado.jumpFraction = 0.3f;
            nado.period = 6.5f;
            nado.phase = 0f;
            nado.pausaSonidos = new Vector2(0.6f, 2.2f);
            nado.seaY = mar;
            d.position = new Vector3(nado.center.x + nado.radius, nado.seaY, nado.center.z);
            nado.sonidos = sonidos.ToArray();
            nado.chapuzon = chapuzon;
            nado.ambiente = null;              // sin charla de fondo: era una mezcla de varios a la vez; ahora hablan por turnos
            nado.escalaAgua = 0.7f;
            EditorUtility.SetDirty(nado);
            n2++;
        }
        return n2;
    }
}

[InitializeOnLoad]
static class MiradorAlDarPlay
{
    static MiradorAlDarPlay()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.ExitingEditMode) return;
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.IsValid() && escena.isLoaded && escena.name == "Hub") LookFrutiger.MiradorSiFalta();
        };
    }
}

/// <summary>El delfín se importa con animaciones Legacy en bucle; los mapas de normales como normales.</summary>
public class ImportarDelfinMirador : AssetPostprocessor
{
    const string Delfin = "Assets/_Project/Shared/Models/Delfin/";
    const string Mirador = "Assets/_Project/Shared/Textures/Mirador/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Delfin)) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.Legacy;
        mi.importAnimation = true;
        mi.importCameras = false; mi.importLights = false;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Delfin)) return;
        var mi = (ModelImporter)assetImporter;
        if (mi.clipAnimations != null && mi.clipAnimations.Length > 0) return;
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips) { c.loopTime = true; c.wrapMode = WrapMode.Loop; }
        mi.clipAnimations = clips;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Delfin) && !assetPath.StartsWith(Mirador)) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("Normal")) ti.textureType = TextureImporterType.NormalMap;
        ti.maxTextureSize = assetPath.StartsWith(Delfin) ? 2048 : 1024;   // el delfín se ve de cerca: 2k nítido
        ti.anisoLevel = 8;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}

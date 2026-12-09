// Frutiger Evil: el terminal de la historia (Terminal_Historia) pasa a ser el mismo kiosco del lobby del Hub
// (Kiosco_Aeropedia de Lobby_Cupula.fbx), pero en rojo:
//   - copia el kiosco y lo planta donde estaba el terminal viejo, con la pantalla mirando hacia el mismo lado;
//   - cada material del kiosco se duplica en Zones/Evil/Materials/Kiosco con sus colores virados a rojo;
//   - pone sobre la pantalla el mismo visor de los kioscos del Hub (PantallaGaleria) en rojo, con las imágenes de
//     Textures/Historia (sin la de Dark Aero); cada imagen vista queda registrada en la sección Frutiger Evil;
//   - apaga las piezas del terminal viejo (deja su luz).
// Se aplica solo al abrir Zone_Evil o al dar Play con ella abierta (si falta la versión actual), o desde el menú
// Glossy Horizons > Evil > Kiosco de la historia. Guarda la escena para conservarlo.
using System;
using System.Collections.Generic;
using System.Linq;
using GlossyHorizons.Evil;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionKioscoEvil = 3;
    const string PrefijoKioscoEvil = "Kiosco_Evil_v";
    const string CarpetaMatsKioscoEvil = "Assets/_Project/Zones/Evil/Materials/Kiosco";
    const string CarpetaHistoriaEvil = "Assets/_Project/Zones/Evil/Textures/Historia";
    const string ModeloLobby = "Assets/_Project/Core/Models/Lobby_Cupula.fbx";

    [MenuItem("Glossy Horizons/Evil/Kiosco de la historia")]
    static void KioscoEvilMenu()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (KioscoEvil(escena)) { EditorSceneManager.MarkSceneDirty(escena); Debug.Log("[Evil] Kiosco listo. Guarda la escena (Ctrl+S)."); }
    }

    internal const string RutaZonaEvil = "Assets/_Project/Zones/Evil/Scenes/Zone_Evil.unity";
    internal static string MarcaKioscoEvil => "Huella_" + HuellaKioscoEvil();

    /// <summary>Arma el kiosco si a la escena le falta la versión actual. Devuelve true si cambió algo.</summary>
    internal static bool KioscoEvilSiFalta(UnityEngine.SceneManagement.Scene escena)
    {
        var terminal = BuscarEnEscena(escena, "Terminal_Historia");
        if (terminal == null) return false;
        var marca = terminal.Find(PrefijoKioscoEvil + VersionKioscoEvil);
        if (marca != null && marca.Find(MarcaKioscoEvil) != null) return false;
        return KioscoEvil(escena);
    }

    /// <summary>
    /// Aplica un ajuste a una escena de zona aunque no esté abierta: a esas zonas se entra por los portales jugando,
    /// así que casi nunca están abiertas en el editor. Si está abierta, la deja marcada para guardar; si no, la abre
    /// por detrás, la arregla, la guarda y la cierra. "marca" es un texto que la escena ya trae si está al día.
    /// </summary>
    internal static void AjustarZona(string ruta, string marca, Func<UnityEngine.SceneManagement.Scene, bool> ajustar, string etiqueta)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!System.IO.File.Exists(ruta)) return;
        try
        {
            var abierta = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ruta);
            if (abierta.IsValid() && abierta.isLoaded)
            {
                if (ajustar(abierta)) { EditorSceneManager.MarkSceneDirty(abierta); Debug.Log(etiqueta + " Listo. Guarda la escena (Ctrl+S)."); }
                return;
            }
            if (System.IO.File.ReadAllText(ruta).Contains(marca)) return;
            var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
            bool cambio = ajustar(escena);
            if (cambio) EditorSceneManager.SaveScene(escena);
            EditorSceneManager.CloseScene(escena, true);
            if (cambio) Debug.Log(etiqueta + " Escena " + System.IO.Path.GetFileNameWithoutExtension(ruta) + " actualizada y guardada.");
        }
        catch (Exception e) { Debug.LogError(etiqueta + " No se pudo actualizar " + ruta + ": " + e); }
    }

    static string HuellaKioscoEvil()
    {
        long ultimo = 0;
        foreach (var a in System.IO.Directory.GetFiles("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Evil*.cs"))
            ultimo = Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        return VersionKioscoEvil + "_" + (ultimo / TimeSpan.TicksPerSecond).ToString("x");
    }

    static Transform BuscarEnEscena(UnityEngine.SceneManagement.Scene escena, string nombre)
    {
        if (!escena.IsValid() || !escena.isLoaded) return null;
        foreach (var go in escena.GetRootGameObjects())
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
        return null;
    }

    static bool KioscoEvil(UnityEngine.SceneManagement.Scene escena)
    {
        var terminal = BuscarEnEscena(escena, "Terminal_Historia");
        if (terminal == null) { Debug.LogWarning("[Evil] No está Terminal_Historia en la escena (¿es Zone_Evil?)."); return false; }
        var historia = terminal.GetComponent<PantallaHistoria>();
        if (historia == null) { Debug.LogWarning("[Evil] Terminal_Historia no tiene PantallaHistoria."); return false; }
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModeloLobby);
        if (fbx == null) { Debug.LogWarning("[Evil] No encontré " + ModeloLobby); return false; }

        // hacia dónde mira el terminal: la pantalla vieja (si era un quad) o -forward
        var frente = -terminal.forward;
        var pantallaVieja = terminal.Find("Pantalla");
        if (pantallaVieja != null)
        {
            var mf = pantallaVieja.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Quad")) frente = -pantallaVieja.forward;
        }
        frente.y = 0f; if (frente.sqrMagnitude < 1e-4f) frente = Vector3.back; frente.Normalize();

        // limpiar versiones anteriores
        for (int i = terminal.childCount - 1; i >= 0; i--)
            if (terminal.GetChild(i).name.StartsWith(PrefijoKioscoEvil)) Object.DestroyImmediate(terminal.GetChild(i).gameObject);

        // --- copia del kiosco, sacada del lobby en el origen
        var tmp = Object.Instantiate(fbx);
        tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var kiosco = tmp.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Kiosco_Aeropedia");
        if (kiosco == null) { Object.DestroyImmediate(tmp); Debug.LogWarning("[Evil] Lobby_Cupula.fbx no tiene Kiosco_Aeropedia."); return false; }
        var pantallaMalla = kiosco.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name.StartsWith("Kiosco_Aeropedia_Pantalla"));
        var rends = kiosco.GetComponentsInChildren<Renderer>(true);
        var caja = rends[0].bounds; foreach (var r in rends) caja.Encapsulate(r.bounds);
        if (pantallaMalla == null || !CaraPantalla(pantallaMalla, out var centro, out var normal, out var arriba, out var tam))
        { Object.DestroyImmediate(tmp); Debug.LogWarning("[Evil] No encontré la cara de la pantalla del kiosco."); return false; }

        var raiz = new GameObject(PrefijoKioscoEvil + VersionKioscoEvil);
        var nPlano = new Vector3(normal.x, 0f, normal.z).normalized;
        raiz.transform.SetPositionAndRotation(new Vector3(caja.center.x, caja.min.y, caja.center.z), Quaternion.LookRotation(-nPlano));
        kiosco.SetParent(raiz.transform, true);

        // lienzo sobre la cara de la pantalla (la imagen mira hacia -forward del quad)
        var lienzo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        lienzo.name = "Lienzo_Historia";
        Object.DestroyImmediate(lienzo.GetComponent<Collider>());
        lienzo.transform.SetPositionAndRotation(centro + normal * 0.006f, Quaternion.LookRotation(-normal, arriba));
        lienzo.transform.localScale = new Vector3(tam.x * 0.995f, tam.y * 0.995f, 1f);
        lienzo.transform.SetParent(raiz.transform, true);
        Object.DestroyImmediate(tmp);

        // plantar el kiosco donde estaba el terminal, con la pantalla hacia el mismo lado
        SceneManagerMover(raiz, escena);
        raiz.transform.SetPositionAndRotation(terminal.position, Quaternion.LookRotation(-frente));
        raiz.transform.SetParent(terminal, true);

        // materiales en rojo + colisión
        Carpeta(CarpetaMatsKioscoEvil);
        var hechos = new Dictionary<Material, Material>();
        foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.gameObject == lienzo) continue;
            r.sharedMaterials = r.sharedMaterials.Select(m => MaterialRojo(m, hechos)).ToArray();
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        var rendLienzo = lienzo.GetComponent<MeshRenderer>();
        var matLienzo = MaterialNuevo("Assets/_Project/Zones/Evil/Materials/EV_PantallaKiosco.mat", "Universal Render Pipeline/Unlit");
        rendLienzo.sharedMaterial = matLienzo;
        rendLienzo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendLienzo.receiveShadows = false;

        // apagar el terminal viejo (su luz se queda)
        foreach (Transform hijo in terminal)
            if (hijo != raiz.transform && hijo.GetComponent<Light>() == null) hijo.gameObject.SetActive(false);

        // imágenes (sin Dark Aero) y sprites del HUD
        var imagenes = AssetDatabase.FindAssets("t:Texture2D", new[] { CarpetaHistoriaEvil })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(r => r)
            .Where(r => !System.IO.Path.GetFileNameWithoutExtension(r).Contains("DarkAero"))
            .Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Where(t => t != null).ToArray();
        if (imagenes.Length > 0) { matLienzo.SetTexture("_BaseMap", imagenes[0]); matLienzo.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(matLienzo); }

        // el visor es el mismo de los kioscos del Hub (PantallaGaleria), en rojo; el terminal viejo queda apagado
        var pantalla = new GameObject("Pantalla_Historia");
        pantalla.transform.SetParent(raiz.transform, false);
        pantalla.transform.SetPositionAndRotation(lienzo.transform.position, lienzo.transform.rotation);
        var tamCara = new Vector2(lienzo.transform.localScale.x, lienzo.transform.localScale.y);
        lienzo.transform.SetParent(pantalla.transform, false);
        lienzo.transform.localPosition = Vector3.zero; lienzo.transform.localRotation = Quaternion.identity;
        var galeria = pantalla.AddComponent<PantallaGaleria>();
        galeria.imagenes = imagenes;
        galeria.lienzo = rendLienzo;
        galeria.tamanoPantalla = tamCara;
        galeria.segundosPorImagen = 7f;
        galeria.orbe = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesHUD + "T_BotonColor.png");
        galeria.brillo = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesHUD + "T_BotonOrbeBrillo.png");
        galeria.cerrar = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesHUD + "T_VistaCerrar.png");
        galeria.tinte = new Color(1f, 0.36f, 0.40f);
        galeria.contorno = new Color(0.32f, 0.02f, 0.06f);
        galeria.zona = "Evil";
        galeria.prefijoRegistro = "evil_";      // evil_Hist_1_Aero...: las entradas de la Aeropedia de Frutiger Evil
        galeria.mostrarFicha = true;            // pantalla a la izquierda y el texto de la página a la derecha
        lienzo.transform.localScale = new Vector3(tamCara.x, tamCara.y, 1f);
        historia.enabled = false;
        EditorUtility.SetDirty(historia);

        var limpieza = Object.FindAnyObjectByType<LimpiezaSistema>();
        if (limpieza != null)
        {
            limpieza.imagenLogro = imagenes.FirstOrDefault(t => t.name.Contains("Mision"));
            EditorUtility.SetDirty(limpieza);
        }

        var huella = new GameObject("Huella_" + HuellaKioscoEvil());
        huella.transform.SetParent(raiz.transform, false);
        huella.SetActive(false);
        Debug.Log($"[Evil] Kiosco del Hub en rojo en {terminal.position:F1}; pantalla {tam.x:0.00} x {tam.y:0.00} m, {imagenes.Length} imágenes.");
        return true;
    }

    static void SceneManagerMover(GameObject go, UnityEngine.SceneManagement.Scene escena)
    {
        if (go.scene != escena) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, escena);
    }

    // cara frontal de la pantalla: la de más área que mira hacia el centro del lobby (igual que en LookFrutiger.Pantallas)
    static bool CaraPantalla(MeshFilter mf, out Vector3 centro, out Vector3 normal, out Vector3 arriba, out Vector2 tam)
    {
        centro = normal = arriba = Vector3.zero; tam = Vector2.zero;
        var t = mf.transform;
        var v = mf.sharedMesh.vertices.Select(p => t.TransformPoint(p)).ToArray();
        var tris = mf.sharedMesh.triangles;
        var c0 = mf.GetComponent<Renderer>().bounds.center;
        var haciaLobby = new Vector3(-c0.x, 0f, -c0.z).normalized;
        var caras = new Dictionary<Vector3Int, (Vector3 n, float area, List<Vector3> puntos)>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 a = v[tris[i]], b = v[tris[i + 1]], c = v[tris[i + 2]];
            var cr = Vector3.Cross(b - a, c - a);
            if (cr.sqrMagnitude < 1e-10f) continue;
            var n = cr.normalized;
            var clave = Vector3Int.RoundToInt(n * 20f);
            if (!caras.TryGetValue(clave, out var cara)) cara = (n, 0f, new List<Vector3>());
            cara.area += cr.magnitude * 0.5f; cara.puntos.Add(a); cara.puntos.Add(b); cara.puntos.Add(c);
            caras[clave] = cara;
        }
        var frontal = caras.Values.Where(x => Vector3.Dot(x.n, haciaLobby) > 0.2f).OrderByDescending(x => x.area).FirstOrDefault();
        if (frontal.puntos == null) return false;
        normal = frontal.n;
        arriba = (Vector3.up - Vector3.Dot(Vector3.up, normal) * normal).normalized;
        var derecha = Vector3.Cross(arriba, normal);
        foreach (var p in frontal.puntos) centro += p;
        centro /= frontal.puntos.Count;
        foreach (var p in frontal.puntos)
        {
            tam.x = Mathf.Max(tam.x, Mathf.Abs(Vector3.Dot(p - centro, derecha)) * 2f);
            tam.y = Mathf.Max(tam.y, Mathf.Abs(Vector3.Dot(p - centro, arriba)) * 2f);
        }
        return true;
    }

    // copia del material con todos sus colores virados a rojo (los neutros, como el cromo, apenas se entibian)
    static Material MaterialRojo(Material fuente, Dictionary<Material, Material> hechos)
    {
        if (fuente == null) return null;
        if (hechos.TryGetValue(fuente, out var listo)) return listo;
        string ruta = CarpetaMatsKioscoEvil + "/EV_Kiosco_" + fuente.name.Replace(" ", "_") + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null) { mat = new Material(fuente); AssetDatabase.CreateAsset(mat, ruta); }
        else { mat.shader = fuente.shader; mat.CopyPropertiesFromMaterial(fuente); }
        mat.name = System.IO.Path.GetFileNameWithoutExtension(ruta);
        var sh = mat.shader;
        for (int i = 0; i < sh.GetPropertyCount(); i++)
        {
            if (sh.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Color) continue;
            string p = sh.GetPropertyName(i);
            mat.SetColor(p, Rojizo(mat.GetColor(p)));
        }
        EditorUtility.SetDirty(mat);
        hechos[fuente] = mat;
        return mat;
    }

    static Color Rojizo(Color c)
    {
        float a = c.a;
        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        float escala = max > 1f ? max : 1f;                     // colores HDR (emisión)
        Color.RGBToHSV(c / escala, out float h, out float s, out float v);
        Color r = s > 0.08f
            ? Color.HSVToRGB(0.985f, Mathf.Max(s, 0.55f), v)    // aqua, azul, lima... -> rojo frambuesa
            : new Color(c.r / escala, c.g / escala * 0.9f, c.b / escala * 0.92f);
        r *= escala; r.a = a;
        return r;
    }
}

[InitializeOnLoad]
static class KioscoEvilAlAbrir
{
    // al abrir Unity, al recompilar y al abrir cualquier escena (Zone_Evil se arregla aunque no esté abierta)
    static KioscoEvilAlAbrir()
    {
        EditorApplication.delayCall += Aplicar;
        EditorSceneManager.sceneOpened += (escena, modo) => EditorApplication.delayCall += Aplicar;
    }

    static void Aplicar() =>
        LookFrutiger.AjustarZona(LookFrutiger.RutaZonaEvil, LookFrutiger.MarcaKioscoEvil, LookFrutiger.KioscoEvilSiFalta, "[Evil]");
}

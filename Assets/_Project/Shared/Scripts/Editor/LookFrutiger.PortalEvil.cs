// Hub: el portal de Frutiger Evil en rojo (venía verde del modelo del lobby).
// Cambia en la escena los materiales de Portal_FrutigerEvil* por copias rojas (el neón M_NeonVerde puede usarse en
// otras partes, por eso no se toca el original) y pone roja la luz Luz_FrutigerEvil.
// Se aplica solo al abrir Unity o cualquier escena (el Hub se arregla aunque no esté abierto), o desde
// Glossy Horizons > Portales > Portal de Evil en rojo.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class LookFrutiger
{
    internal const string RutaHubPortal = "Assets/_Project/Core/Scenes/Hub.unity";
    const string CarpetaPortalRojo = "Assets/_Project/Core/Materials/Portales";
    internal const string MarcaPortalRojo = "Huella_PortalEvilRojo_v1";
    static readonly Color RojoNeon = new Color(1f, 0.16f, 0.2f);

    [MenuItem("Glossy Horizons/Portales/Portal de Evil en rojo")]
    static void PortalEvilRojoMenu()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (PortalEvilRojo(escena)) { EditorSceneManager.MarkSceneDirty(escena); Debug.Log("[Portales] Portal de Evil en rojo. Guarda la escena (Ctrl+S)."); }
    }

    /// <summary>Devuelve true si cambió algo.</summary>
    internal static bool PortalEvilRojo(UnityEngine.SceneManagement.Scene escena)
    {
        var portal = BuscarEnEscena(escena, "Portal_FrutigerEvil");
        if (portal == null) return false;
        var raiz = portal.parent != null ? portal.parent : portal;
        bool cambio = false;

        var neon = MaterialRojo("M_NeonRojo_Evil", "M_NeonVerde", RojoNeon, RojoNeon * 2.5f);
        var fondo = MaterialRojo("M_Portal_EvilRojo", "M_Portal_Evil", new Color(0.16f, 0.015f, 0.03f), new Color(0.22f, 0.01f, 0.03f));
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.StartsWith("Portal_FrutigerEvil")) continue;
            var mats = r.sharedMaterials; bool otro = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (mats[i].name == "M_NeonVerde" && neon != null) { mats[i] = neon; otro = true; }
                else if (mats[i].name == "M_Portal_Evil" && fondo != null) { mats[i] = fondo; otro = true; }
            }
            if (otro) { Undo.RecordObject(r, "Portal rojo"); r.sharedMaterials = mats; cambio = true; }
        }

        var luz = BuscarEnEscena(escena, "Luz_FrutigerEvil");
        var l = luz != null ? luz.GetComponent<Light>() : null;
        if (l != null && l.color != RojoNeon) { Undo.RecordObject(l, "Portal rojo"); l.color = RojoNeon; cambio = true; }

        // huella: la escena guardada queda marcada como al día
        if (portal.Find(MarcaPortalRojo) == null)
        {
            var h = new GameObject(MarcaPortalRojo); h.SetActive(false);
            h.transform.SetParent(portal, false);
            cambio = true;
        }
        if (cambio) Debug.Log("[Portales] Portal de Frutiger Evil en rojo.");
        return cambio;
    }

    /// <summary>Copia roja de un material del lobby (se crea una vez en Core/Materials/Portales).</summary>
    static Material MaterialRojo(string nombre, string original, Color baseColor, Color emision)
    {
        string ruta = CarpetaPortalRojo + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        var guids = AssetDatabase.FindAssets(original + " t:Material", new[] { "Assets/_Project/Core/Materials" });
        Material src = null;
        foreach (var g in guids)
        {
            var x = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (x != null && x.name == original) { src = x; break; }
        }
        if (src == null) return null;
        m = new Material(src) { name = nombre };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(baseColor.r, baseColor.g, baseColor.b, src.GetColor("_BaseColor").a));
        if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, src.GetColor("_Color").a));
        if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", emision); }
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }
}

[InitializeOnLoad]
static class PortalEvilRojoAlAbrir
{
    static PortalEvilRojoAlAbrir()
    {
        EditorApplication.delayCall += Aplicar;
        EditorSceneManager.sceneOpened += (escena, modo) => EditorApplication.delayCall += Aplicar;
    }

    static void Aplicar() =>
        LookFrutiger.AjustarZona(LookFrutiger.RutaHubPortal, LookFrutiger.MarcaPortalRojo, LookFrutiger.PortalEvilRojo, "[Portales]");
}

using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GlossyHorizons.Core.EditorTools
{
    /// <summary>
    /// Rendimiento: marca como "Batching Static" la escenografía que nunca se mueve (edificios, rocas, plantas, bancas,
    /// lobby, recepción...). Unity la agrupa y la dibuja con muchas menos llamadas, sin cambiar cómo se ve.
    /// No marca lo que se mueve por código: jugador, habitantes, HelperBot, burbujas, dirigible, globos, delfines,
    /// lo que gira, las hojas de las puertas automáticas (Puerta_*), pantallas/kioscos e interfaces.
    /// Menú: Glossy Horizons > Rendimiento > Marcar escenografía estática (escena abierta; luego guarda con Ctrl+S).
    /// También se aplica solo al dar Play con el Hub abierto.
    /// </summary>
    [InitializeOnLoad]
    public static class EscenografiaEstatica
    {
        // scripts y componentes que mueven su objeto o sus hijos: nada debajo de ellos se marca
        static readonly Type[] Moviles =
        {
            typeof(Rigidbody), typeof(Animator), typeof(Animation), typeof(UnityEngine.AI.NavMeshAgent), typeof(Canvas),
            typeof(ControladorJugador), typeof(HabitanteGel), typeof(AnimacionGel), typeof(HelperBot),
            typeof(BurbujasAmbiente), typeof(DirigibleVuelo), typeof(GirarLento), typeof(GloboAerostatico),
            typeof(DolphinSwim), typeof(PantallaGaleria), typeof(MariposaCristal), typeof(AguaFlotante), typeof(CapulloMovimiento),
        };

        static EscenografiaEstatica()
        {
            EditorApplication.playModeStateChanged += estado =>
            {
                if (estado != PlayModeStateChange.ExitingEditMode) return;
                var escena = EditorSceneManager.GetActiveScene();
                if (escena.IsValid() && escena.isLoaded && escena.name == "Hub") Marcar(escena, false);
            };
        }

        [MenuItem("Glossy Horizons/Rendimiento/Marcar escenografía estática")]
        static void Menu()
        {
            var escena = EditorSceneManager.GetActiveScene();
            int n = Marcar(escena, true);
            EditorSceneManager.MarkSceneDirty(escena);
            Debug.Log($"[Rendimiento] {n} objetos de escenografía marcados como estáticos en {escena.name}. Guarda la escena (Ctrl+S).");
        }

        /// <summary>Marca la escenografía de toda la escena. Devuelve cuántos objetos quedaron marcados.</summary>
        public static int Marcar(UnityEngine.SceneManagement.Scene escena, bool registrar)
        {
            int n = 0;
            foreach (var raiz in escena.GetRootGameObjects()) n += MarcarDebajo(raiz.transform);
            if (registrar) Debug.Log($"[Rendimiento] Escenografía estática: {n} objetos.");
            return n;
        }

        /// <summary>Marca los objetos con malla debajo de "raiz" que no se mueven.</summary>
        public static int MarcarDebajo(Transform raiz)
        {
            int n = 0;
            foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                var go = mr.gameObject;
                if (EsMovil(go.transform)) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0) { n++; continue; }
                GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.BatchingStatic);
                n++;
            }
            return n;
        }

        static bool EsMovil(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                if (p.name.StartsWith("Puerta_")) return true;               // hojas de las puertas automáticas
                foreach (var tipo in Moviles)
                    if (p.GetComponent(tipo) != null) return true;
            }
            return false;
        }
    }
}

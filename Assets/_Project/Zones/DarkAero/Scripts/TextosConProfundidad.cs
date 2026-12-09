using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    // Los TextMesh usan un shader que ignora la profundidad (se ven a traves de paredes y espejados).
    // Esto les asigna un material con prueba de profundidad.
    public class TextosConProfundidad : MonoBehaviour
    {
        public Shader shaderTexto;
        TextMesh[] textos;
        Material[] mats;

        void Start()
        {
            if (shaderTexto == null) return;
            textos = FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            mats = new Material[textos.Length];
            for (int i = 0; i < textos.Length; i++)
            {
                var r = textos[i].GetComponent<MeshRenderer>();
                if (r == null) continue;
                mats[i] = new Material(shaderTexto);
                r.sharedMaterial = mats[i];
            }
        }

        void LateUpdate()
        {
            if (mats == null) return;
            for (int i = 0; i < textos.Length; i++)
            {
                if (textos[i] == null || mats[i] == null || textos[i].font == null) continue;
                mats[i].mainTexture = textos[i].font.material.mainTexture;
            }
        }
    }
}

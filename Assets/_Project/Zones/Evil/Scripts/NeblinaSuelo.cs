using System.Collections.Generic;
using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Neblina baja de color borgoña. Al empezar crea una nube suave y lenta en cada sala (una por cada celda de 8 m donde
    /// hay luces de oficina), a ras de piso, para que los pasillos se vean cargados y humeantes.
    /// </summary>
    public class NeblinaSuelo : MonoBehaviour
    {
        public Material material;
        public float altura = 0.8f, celda = 8f, opacidad = 0.20f;
        public int maximo = 90;

        void Start()
        {
            var celdas = new HashSet<Vector2Int>();
            foreach (var l in FindObjectsByType<LuzParpadeante>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var p = l.transform.position;
                celdas.Add(new Vector2Int(Mathf.FloorToInt(p.x / celda), Mathf.FloorToInt(p.z / celda)));
            }
            int n = 0;
            foreach (var c in celdas)
            {
                if (n++ >= maximo) break;
                Crear(new Vector3((c.x + 0.5f) * celda, altura, (c.y + 0.5f) * celda));
            }
        }

        void Crear(Vector3 pos)
        {
            var go = new GameObject("Neblina_Suelo"); go.transform.SetParent(transform, false); go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var m = ps.main; m.loop = true; m.prewarm = true; m.playOnAwake = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 14; m.startLifetime = new ParticleSystem.MinMaxCurve(16f, 24f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
            m.startSize = new ParticleSystem.MinMaxCurve(5f, 8.5f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.startColor = new Color(1f, 1f, 1f, opacidad);
            var em = ps.emission; em.rateOverTime = 0.75f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(celda - 0.5f, 0.6f, celda - 0.5f); sh.randomDirectionAmount = 1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.22f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.14f, 0.14f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.8f), new Keyframe(1, 1.25f)));
            var rd = go.GetComponent<ParticleSystemRenderer>(); rd.renderMode = ParticleSystemRenderMode.Billboard;
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rd.receiveShadows = false;
            if (material != null) rd.sharedMaterial = material;
            ps.Play();
        }
    }
}

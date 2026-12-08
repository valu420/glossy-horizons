using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Ambiente de Frutiger Evil (oficinas Backrooms quemadas): niebla, luz ambiente y sol en rojo oscuro.
    /// El ambiente NO se aclara al avanzar el minijuego; solo la aberracion cromatica (glitch) baja un poco.
    /// </summary>
    public class AmbienteEvil : MonoBehaviour
    {
        public Light solDireccional;
        public Volume volumen;
        // valores fijos (no dependen de lo guardado en la escena)
        static readonly Color niebla = new Color(0.21f, 0.02f, 0.055f);
        static readonly Color ambiente = new Color(0.33f, 0.045f, 0.09f);
        const float densidadNiebla = 0.024f;

        ChromaticAberration aberracion;

        void Start()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = niebla;
            RenderSettings.fogDensity = densidadNiebla;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambiente;
            if (solDireccional != null) { solDireccional.color = new Color(0.9f, 0.1f, 0.2f); solDireccional.intensity = 0.26f; }
            if (volumen != null && volumen.profile != null)
            {
                volumen.profile.TryGet(out aberracion);
                if (volumen.profile.TryGet(out Vignette v)) v.intensity.value = 0.36f;
            }
        }

        void Update()
        {
            if (aberracion != null) aberracion.intensity.value = 0.20f + 0.30f * LimpiezaSistema.Corrupcion;
        }
    }
}

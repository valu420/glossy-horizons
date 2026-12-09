using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Fuente-planeta del parque: el agua del chorro corre (su textura se desplaza a lo largo), el agua de la
    /// pileta y la de dentro del globo ondulan, y donde cae el chorro hay salpicadura, neblina y ondas que se
    /// abren; del labio de la abertura caen gotitas. Suena el agua en 3D (más fuerte al acercarse).
    /// Todo se crea al dar Play (no se guarda en la escena).
    /// </summary>
    public class FuentePlaneta : MonoBehaviour
    {
        public Renderer chorro, aguaDentro, aguaPileta;
        public Transform caida, labio;
        public AudioClip sonido;
        public float velocidadChorro = 2.4f;
        public float escala = 1f;

        MaterialPropertyBlock mpb;
        Vector4 stChorro = new Vector4(1, 1, 0, 0), stPileta = new Vector4(1, 1, 0, 0), stDentro = new Vector4(1, 1, 0, 0);
        float siguienteOnda;
        static Material matGota, matNiebla;

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            stChorro = Escala(chorro); stPileta = Escala(aguaPileta); stDentro = Escala(aguaDentro);
            if (caida != null)
            {
                Particulas("Salpicadura", caida.position, Vector3.up, 38f, 90f, new Vector2(1.2f, 2.8f), new Vector2(0.04f, 0.13f), new Vector2(0.4f, 0.8f), 1.2f, false);
                Particulas("Neblina", caida.position + Vector3.up * 0.2f, Vector3.up, 60f, 9f, new Vector2(0.2f, 0.6f), new Vector2(0.6f, 1.3f), new Vector2(1.2f, 2.2f), -0.02f, true);
            }
            if (labio != null)
                Particulas("Gotas_Labio", labio.position, Vector3.down, 30f, 22f, new Vector2(0.2f, 0.8f), new Vector2(0.03f, 0.08f), new Vector2(0.5f, 0.9f), 1f, false);
            if (sonido != null)
            {
                var a = gameObject.AddComponent<AudioSource>();
                a.clip = sonido; a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.dopplerLevel = 0f;
                a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4f; a.maxDistance = 28f; a.volume = 0.6f;
                a.time = Random.Range(0f, sonido.length * 0.9f);
                a.Play();
            }
        }

        static Vector4 Escala(Renderer r)
        {
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_BaseMap")) return new Vector4(1, 1, 0, 0);
            var s = r.sharedMaterial.GetTextureScale("_BaseMap");
            return new Vector4(s.x, s.y, 0, 0);
        }

        void Desplazar(Renderer r, Vector4 st, Vector2 off)
        {
            if (r == null) return;
            r.GetPropertyBlock(mpb);
            mpb.SetVector("_BaseMap_ST", new Vector4(st.x, st.y, off.x, off.y));
            r.SetPropertyBlock(mpb);
        }

        void Update()
        {
            float t = Time.time;
            Desplazar(chorro, stChorro, new Vector2(0.05f * Mathf.Sin(t * 1.3f), -t * velocidadChorro));
            Desplazar(aguaPileta, stPileta, new Vector2(t * 0.015f, t * 0.01f));
            Desplazar(aguaDentro, stDentro, new Vector2(-t * 0.01f, t * 0.012f));
            if (caida != null && Time.time >= siguienteOnda)
            {
                siguienteOnda = Time.time + 0.35f;
                var p = caida.position + new Vector3(Random.Range(-0.2f, 0.2f), 0.02f, Random.Range(-0.2f, 0.2f));
                AguaDelfin.Onda(p, Random.Range(2.2f, 3.2f) * escala, 1.6f, 0f, 0.4f);
            }
        }

        static Texture2D Punto(bool suave)
        {
            const int n = 64;
            var tx = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = suave ? Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) : Mathf.Clamp01((1f - r) * 3f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            tx.SetPixels32(px); tx.Apply();
            return tx;
        }

        void Particulas(string nombre, Vector3 pos, Vector3 dir, float angulo, float porSegundo, Vector2 rapidez, Vector2 tamano, Vector2 vida, float gravedad, bool niebla)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(rapidez.x * escala, rapidez.y * escala);
            main.startSize = new ParticleSystem.MinMaxCurve(tamano.x * escala, tamano.y * escala);
            main.startColor = niebla
                ? new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.97f, 1f, 0.16f), new Color(0.8f, 0.95f, 1f, 0.08f))
                : new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.95f), new Color(0.7f, 0.92f, 1f, 0.85f));
            main.gravityModifier = gravedad;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = porSegundo;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = angulo; sh.radius = 0.25f * escala;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(niebla ? 0f : 1f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (niebla) { var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f)); }
            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (niebla) { if (matNiebla == null) matNiebla = new Material(Shader.Find("Sprites/Default")) { mainTexture = Punto(true) }; pr.sharedMaterial = matNiebla; }
            else { if (matGota == null) matGota = new Material(Shader.Find("Sprites/Default")) { mainTexture = Punto(false) }; pr.sharedMaterial = matGota; }
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
    }
}

using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Delfín decorativo de una manada: todos nadan por la misma ruta ovalada, uno detrás del otro, y saltan
    /// encadenados (primero el de adelante, luego el siguiente...), inclinándose en las curvas.
    /// Solo se mueve en Play; en el editor queda en la pose que dejó el constructor de la escena.
    /// Con el modelo animado (Shared/Models/Delfin, Legacy) aletea con "Dolphin_Swimming", más rápido al
    /// tomar impulso para saltar. Las voces van por turnos: suena uno, luego el siguiente, nunca encimados.
    /// El agua (AguaViva) se mueve con suavidad donde salen y entran, y un poco a su paso.
    /// </summary>
    public class DolphinSwim : MonoBehaviour
    {
        public Vector3 center;            // centro de la ruta (solo XZ)
        public float radius = 12f;        // radio en X de la ruta
        public float radioZ;              // radio en Z (0 = círculo)
        public float speed = 7f;          // m/s a lo largo de la ruta
        public float seaY = -6.2f;        // nivel del mar
        public float jumpHeight = 3.2f;
        public float dive = 3f;           // profundidad entre saltos
        public float period = 7f;         // segundos entre saltos
        [Range(0.1f, 0.6f)] public float jumpFraction = 0.32f;
        public float phase;               // desfase (0..1) si nada solo
        public bool clockwise;

        [Header("Manada")]
        public int indice;                // 0 = el de adelante
        public float separacion = 3.6f;   // metros detrás del anterior
        public float retrasoSalto = 0.45f;// segundos después del anterior
        public float lateral;             // corrido hacia afuera/adentro de la ruta

        [Header("Modelo animado y sonidos")]
        public AudioClip[] sonidos;                      // silbidos, risa, clics
        public AudioClip chapuzon;
        public AudioClip ambiente;                       // charla de fondo en bucle (solo el primero)
        public Vector2 pausaSonidos = new Vector2(0.6f, 2.2f);
        public float escalaAgua = 1f;                    // tamaño de salpicaduras y ondas

        // turnos de voz compartidos por toda la manada
        static float vozLibreDesde;
        static int turnoVoz, cantidad;

        Animation anim;
        AudioSource voz, fondo;
        string clipNadar;
        bool enAireAntes, started;
        float siguienteEstela, yawAntes, inclinacion;

        void OnEnable() { cantidad++; }
        void OnDisable() { cantidad = Mathf.Max(0, cantidad - 1); }

        void Start()
        {
            if (!Application.isPlaying) return;
            anim = GetComponentInChildren<Animation>();
            if (anim != null)
            {
                foreach (AnimationState s in anim)
                {
                    s.wrapMode = WrapMode.Loop;
                    if (clipNadar == null && s.name.Contains("Dolphin_Swimming")) clipNadar = s.name;
                }
                if (clipNadar != null)
                {
                    anim[clipNadar].time = indice * 0.37f * anim[clipNadar].length;     // aleteos desfasados
                    anim.Play(clipNadar);
                }
            }
            voz = GetComponent<AudioSource>();
            if (voz != null && ambiente != null && indice == 0)
            {
                fondo = gameObject.AddComponent<AudioSource>();
                fondo.clip = ambiente; fondo.loop = true; fondo.playOnAwake = false;
                fondo.spatialBlend = 1f; fondo.dopplerLevel = 0f; fondo.rolloffMode = voz.rolloffMode;
                fondo.minDistance = voz.minDistance; fondo.maxDistance = voz.maxDistance;
                fondo.volume = 0.3f;
                fondo.Play();
            }
            if (indice == 0) { vozLibreDesde = Time.time + 1f; turnoVoz = 0; }

            // agua con física de ondas donde nadan (una para toda la manada)
            if (AguaViva.Instancia == null)
            {
                float rz = radioZ > 0f ? radioZ : radius;
                AguaViva.Crear(center, seaY, Mathf.Clamp(Mathf.Max(radius, rz) * 2f + 16f, 24f, 60f));
            }
        }

        float Rz => radioZ > 0f ? radioZ : radius;

        /// <summary>Posición en el tiempo t (sin agua: solo la ruta y la altura).</summary>
        Vector3 Pos(float t, out bool enAire, out float u)
        {
            float perimetro = Mathf.PI * (radius + Rz);
            float s = (t * speed - indice * separacion) / perimetro * Mathf.PI * 2f + phase * Mathf.PI * 2f;
            if (clockwise) s = -s;
            float lat = lateral + Mathf.Sin(t * 0.37f + indice * 1.7f) * 0.5f;     // se mece un poco de lado
            var plano = new Vector2(Mathf.Cos(s) * (radius + lat), Mathf.Sin(s) * (Rz + lat));

            float ph = Mathf.Repeat((t - indice * retrasoSalto) / period, 1f);
            enAire = ph < jumpFraction;
            float y;
            if (enAire) { u = ph / jumpFraction; y = Mathf.Sin(u * Mathf.PI) * jumpHeight; }
            else
            {
                u = (ph - jumpFraction) / (1f - jumpFraction);
                // bajo el agua: se hunde suave y vuelve a subir con impulso (curva sin quiebres)
                y = -dive * Mathf.Sin(u * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(u * Mathf.PI));
            }
            return new Vector3(center.x + plano.x, seaY + y, center.z + plano.y);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float t = Time.time;
            var p = Pos(t, out bool enAire, out float u);
            var adelante = Pos(t + 0.08f, out _, out _);
            var dir = adelante - p;

            if (!started) { started = true; enAireAntes = enAire; yawAntes = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }
            if (dir.sqrMagnitude > 1e-6f)
            {
                // se inclina hacia adentro de la curva (como un delfín de verdad) y cabecea con la trayectoria
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float giro = Mathf.DeltaAngle(yawAntes, yaw) / Mathf.Max(1e-4f, Time.deltaTime);
                yawAntes = yaw;
                inclinacion = Mathf.Lerp(inclinacion, Mathf.Clamp(-giro * 0.35f, -22f, 22f), 3f * Time.deltaTime);
                var mirar = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, 0f, inclinacion);
                transform.rotation = Quaternion.Slerp(transform.rotation, mirar, 6f * Time.deltaTime);
            }
            transform.position = p;

            // aletea más fuerte al tomar impulso para saltar, más suave planeando en el aire
            if (anim != null && clipNadar != null)
            {
                float objetivo = enAire ? 0.55f : Mathf.Lerp(0.9f, 1.5f, Mathf.SmoothStep(0f, 1f, (u - 0.6f) / 0.4f));
                var st = anim[clipNadar];
                st.speed = Mathf.Lerp(st.speed, objetivo * Mathf.Clamp(speed / 4f, 0.8f, 1.4f), 4f * Time.deltaTime);
            }

            var enAgua = new Vector3(p.x, seaY, p.z);
            if (enAire != enAireAntes)
            {
                // salida y entrada: chapuzón suave, unas gotas y una onda que se abre (sin exagerar)
                if (voz != null && chapuzon != null) { voz.pitch = Random.Range(0.9f, 1.1f); voz.PlayOneShot(chapuzon, enAire ? 0.35f : 0.55f); }
                AguaDelfin.Salpicar(enAgua, dir / 0.08f, (enAire ? 0.35f : 0.55f) * escalaAgua);
                AguaViva.Instancia?.Perturbar(enAgua, (enAire ? 0.12f : 0.2f) * escalaAgua, 1.1f);
                if (!enAire) AguaDelfin.Onda(enAgua, 3.5f * escalaAgua, 1.6f, 0f, 0.25f);
                enAireAntes = enAire;
            }

            if (!enAire && p.y > seaY - 0.4f && Time.time >= siguienteEstela)
            {
                siguienteEstela = Time.time + 0.2f;
                AguaViva.Instancia?.Perturbar(enAgua, 0.015f, 0.8f);              // estela leve a su paso
            }

            // voces por turnos: solo habla el que tiene el turno, cuando el anterior terminó
            if (indice == turnoVoz % Mathf.Max(1, cantidad) && Time.time >= vozLibreDesde && sonidos != null && sonidos.Length > 0 && voz != null)
            {
                var clip = sonidos[Random.Range(0, sonidos.Length)];
                float tono = Random.Range(0.92f, 1.1f);
                voz.pitch = tono;
                voz.PlayOneShot(clip, 0.85f);
                vozLibreDesde = Time.time + clip.length / tono + Random.Range(pausaSonidos.x, pausaSonidos.y);
                turnoVoz++;
            }
        }
    }

    /// <summary>Reacción del agua: salpicaduras de gotas y ondas que se abren en la superficie (sin assets).</summary>
    public static class AguaDelfin
    {
        static Material matGota, matOnda;

        static Material Mat(ref Material m, bool anillo)
        {
            if (m == null) m = new Material(Shader.Find("Sprites/Default")) { mainTexture = Textura(anillo) };
            return m;
        }

        static Texture2D Textura(bool anillo)
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = anillo
                        ? Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.07f, 2f)) + 0.35f * Mathf.Exp(-Mathf.Pow((r - 0.62f) / 0.05f, 2f))
                        : Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * 1.6f;
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        /// <summary>Anillo que se abre y se desvanece sobre el agua.</summary>
        public static void Onda(Vector3 pos, float tamano, float duracion, float retraso = 0f, float alfa = 0.85f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Onda_Delfin";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos + Vector3.up * 0.04f;
            go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            go.transform.localScale = Vector3.zero;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat(ref matOnda, true);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<OndaVida>().Iniciar(tamano, duracion, retraso, alfa);
        }

        /// <summary>Gotas que saltan del agua (con gravedad) y caen; más fuertes al entrar.</summary>
        public static void Salpicar(Vector3 pos, Vector3 velocidad, float fuerza)
        {
            var go = new GameObject("Salpicadura_Delfin");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f * fuerza, 7.5f * fuerza);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f * fuerza, 0.45f * fuerza);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.95f), new Color(0.75f, 0.95f, 1f, 0.8f));
            main.gravityModifier = 1.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(70 * fuerza)), new ParticleSystem.Burst(0.08f, (short)(30 * fuerza)) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 28f; sh.radius = 0.6f * fuerza;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;            // las gotas siguen un poco el movimiento del delfín
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            var h = Vector3.ClampMagnitude(new Vector3(velocidad.x, 0f, velocidad.z), 6f) * 0.35f;
            vel.x = h.x; vel.y = 0f; vel.z = h.z;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = Mat(ref matGota, false);
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        class OndaVida : MonoBehaviour
        {
            float tam, dur, ret, alfa, t0;
            MaterialPropertyBlock mpb;
            Renderer r;

            public void Iniciar(float tamano, float duracion, float retraso, float a)
            { tam = tamano; dur = duracion; ret = retraso; alfa = a; t0 = Time.time; r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock(); r.enabled = false; }

            void Update()
            {
                float u = (Time.time - t0 - ret) / dur;
                if (u < 0f) return;
                if (u >= 1f) { Destroy(gameObject); return; }
                r.enabled = true;
                float e = 1f - (1f - u) * (1f - u);
                transform.localScale = Vector3.one * Mathf.Lerp(0.3f, tam, e);
                mpb.SetColor("_Color", new Color(1f, 1f, 1f, alfa * (1f - u) * (1f - u)));
                r.SetPropertyBlock(mpb);
            }
        }
    }
}

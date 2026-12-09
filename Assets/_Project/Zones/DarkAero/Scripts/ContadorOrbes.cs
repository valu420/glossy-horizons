using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// Contador de orbes de Dark Aero: panel arriba a la derecha ("ORBES 3 / 10") y un aviso al juntar las 10.
    /// Va en un solo objeto de la escena. Se dibuja con OnGUI (no necesita Canvas).
    /// </summary>
    public class ContadorOrbes : MonoBehaviour
    {
        public int total = 10;
        public Color colorPrincipal = new Color(0.35f, 1f, 0.5f);
        public Color colorAcento = new Color(0.6f, 1f, 0.3f);
        public Material materialParticula;   // para el efecto final

        const string ClaveMejor = "DA_MejorTiempo";
        float tInicio, tFinal = -1f;
        bool nuevoRecord;
        Transform jugador;
        GUIStyle estFlecha, estPequeno;

        static ContadorOrbes instancia;
        int recogidas;
        float tAviso = -100f;
        float tUltima = -100f;
        GUIStyle estTitulo, estNumero, estAviso;

        public static int Recogidas => instancia != null ? instancia.recogidas : 0;
        public static int Total => instancia != null ? instancia.total : 10;

        static readonly string[] frases =
        {
            "Dark Aero es la versi\u00f3n oscura del Frutiger Aero: el mismo brillo y cristal, pero de noche.",
            "Windows Longhorn, la beta de Vista, es su primera aparici\u00f3n documentada.",
            "Fue el fondo de escritorio por defecto de Windows 10 (2015).",
            "Sony lo us\u00f3 en los fondos de los tel\u00e9fonos Xperia (2011-2014).",
            "Apple lo mostr\u00f3 en el Coverflow de iOS (2007-2012).",
            "La Nintendo 3DS negra: metal y acabado perlado bajo pl\u00e1stico transl\u00facido.",
            "En el cine: Cars (2006) y TRON: Legacy (2010).",
            "En los videojuegos: Need for Speed: Carbon (2006) y Blur (2010).",
            "En la m\u00fasica: deadmau5 y TheFatRat, ligados a la electr\u00f3nica de la \u00e9poca.",
            "Frutiger Aero une tecnolog\u00eda y naturaleza: peces tropicales, delfines y mariposas.",
            "En Dark Aero esos animales brillan de noche: es una licencia art\u00edstica nuestra.",
            "\u00a1La ciudad Dark Aero est\u00e1 completa y brilla entera!"
        };
        int combo; float tCombo = -100f, tFrase = -100f; string fraseActual = "";

        void Awake() { instancia = this; recogidas = 0; tInicio = Time.time; }
        void Start()
        {
            var cj = FindFirstObjectByType<ControladorJugador>();
            if (cj != null) jugador = cj.transform;
        }
        void OnDestroy() { if (instancia == this) instancia = null; }

        public static void Recoger(Vector3 pos)
        {
            if (instancia == null) return;
            var c = instancia;
            c.combo = (Time.time - c.tUltima < 8f && c.recogidas > 0) ? c.combo + 1 : 1;
            c.recogidas = Mathf.Min(c.total, c.recogidas + 1);
            c.tUltima = Time.time; c.tCombo = Time.time;
            c.fraseActual = frases[Mathf.Clamp(c.recogidas - 1, 0, frases.Length - 1)]; c.tFrase = Time.time;
            AmbienteSonoro.Orbe(c.recogidas);
            CiudadIluminada.Pulso();
            c.Pulso(pos);
            if (c.recogidas >= c.total) c.Terminar();
        }

        void Pulso(Vector3 pos)
        {
            var go = new GameObject("Efecto_Orbe"); go.transform.position = pos;
            // onda en el plano horizontal
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 0.9f; main.startSpeed = 7f; main.startSize = 0.28f; main.loop = false; main.playOnAwake = false; main.maxParticles = 200;
            main.startColor = new ParticleSystem.MinMaxGradient(colorPrincipal, colorAcento);
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f; sh.rotation = new Vector3(90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); if (materialParticula != null) r.sharedMaterial = materialParticula;
            // chispas hacia arriba
            var go2 = new GameObject("Chispas"); go2.transform.SetParent(go.transform, false);
            var p2 = go2.AddComponent<ParticleSystem>();
            var m2 = p2.main; m2.startLifetime = 1.1f; m2.startSpeed = 4f; m2.startSize = 0.2f; m2.gravityModifier = 0.3f; m2.loop = false; m2.playOnAwake = false;
            m2.startColor = new ParticleSystem.MinMaxGradient(colorPrincipal, Color.white);
            var e2 = p2.emission; e2.rateOverTime = 0; e2.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var s2 = p2.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 35f; s2.rotation = new Vector3(-90f, 0f, 0f);
            var c2 = p2.colorOverLifetime; c2.enabled = true; c2.color = g;
            var r2 = go2.GetComponent<ParticleSystemRenderer>(); if (materialParticula != null) r2.sharedMaterial = materialParticula;
            ps.Play(); p2.Play(); Destroy(go, 3f);
        }

        void Terminar()
        {
            tAviso = Time.time;
            tFinal = Time.time - tInicio;
            float mejor = PlayerPrefs.GetFloat(ClaveMejor, float.MaxValue);
            nuevoRecord = tFinal < mejor;
            if (nuevoRecord) { PlayerPrefs.SetFloat(ClaveMejor, tFinal); PlayerPrefs.Save(); }
            AmbienteSonoro.Final();
            Explosion();
            // Aeropedia: logro de la zona (con la lámina de la ciudad de la pantalla, si está)
            Texture img = null;
            var pantalla = FindAnyObjectByType<PantallaGaleria>();
            if (pantalla != null && pantalla.imagenes != null)
                foreach (var t in pantalla.imagenes) if (t != null && t.name.Contains("Ciudad")) { img = t; break; }
            CatalogoAeropedia.RegistrarEn("DarkAero", "darkaero_orbes", "La ciudad encendida",
                "Encontraste los " + total + " orbes verdes de Dark Aero.", img);
        }

        void Explosion()
        {
            if (jugador == null) return;
            var go = new GameObject("Efecto_Final"); go.transform.position = jugador.position + Vector3.up * 1f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2.2f; main.startSpeed = 9f; main.startSize = 0.35f; main.gravityModifier = 0.25f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 1f, 0.5f, 1f), new Color(0.7f, 1f, 0.3f, 1f));
            main.loop = false; main.playOnAwake = false; main.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 300) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); if (materialParticula != null) r.sharedMaterial = materialParticula;
            ps.Play(); Destroy(go, 4f);
        }

        static string Formato(float t) { int m = (int)(t / 60f); float s2 = t - m * 60f; return m + ":" + s2.ToString("00.0"); }

        void DibujarGuia(float k)
        {
            if (jugador == null || Camera.main == null || recogidas >= total) return;
            if (Time.time - Mathf.Max(tUltima, tInicio) < 15f) return;
            OrbeDarkAero mejor = null; float dmin = float.MaxValue;
            foreach (var o in OrbeDarkAero.activas)
            {
                if (o == null || o.Tomada) continue;
                float d = (o.transform.position - jugador.position).sqrMagnitude;
                if (d < dmin) { dmin = d; mejor = o; }
            }
            if (mejor == null) return;
            Vector3 a = mejor.transform.position - jugador.position; a.y = 0;
            float yawCam = Camera.main.transform.eulerAngles.y;
            float ang = Vector3.SignedAngle(Quaternion.Euler(0, yawCam, 0) * Vector3.forward, a, Vector3.up);
            if (estFlecha == null) { estFlecha = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; estPequeno = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow }; }
            float cx = Screen.width - 150f * k - 28f * k + 150f * k * 0.0f, cy = 28f * k + 84f * k + 96f * k;
            cx = Screen.width - 28f * k - 150f * k;
            estFlecha.fontSize = Mathf.RoundToInt(46 * k); estFlecha.normal.textColor = colorPrincipal;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, new Vector2(cx, cy));
            GUI.Label(new Rect(cx - 30f * k, cy - 30f * k, 60f * k, 60f * k), "\u25B2", estFlecha);
            GUI.matrix = m;
            estPequeno.fontSize = Mathf.RoundToInt(20 * k); estPequeno.normal.textColor = Color.white;
            Caja(new Rect(cx - 110f * k, cy + 34f * k, 220f * k, 36f * k), new Color(0.01f, 0.07f, 0.04f, 0.8f));
            GUI.Label(new Rect(cx - 110f * k, cy + 34f * k, 220f * k, 36f * k), "Orbe m\u00e1s cercano: " + Mathf.RoundToInt(Mathf.Sqrt(dmin)) + " m", estPequeno);
        }

        void DibujarFrase(float k)
        {
            float dtc = Time.time - tCombo;
            if (combo >= 2 && dtc < 3f)
            {
                float a = Mathf.Clamp01(Mathf.Min(dtc / 0.15f, (3f - dtc) / 0.6f));
                estAviso.fontSize = Mathf.RoundToInt(34 * k);
                estAviso.normal.textColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, a);
                GUI.Label(new Rect(Screen.width - 330f * k - 28f * k, 28f * k + 92f * k, 330f * k, 44f * k), "COMBO x" + combo, estAviso);
            }
            float dtf = Time.time - tFrase;
            if (dtf >= 0f && dtf < 6f && !string.IsNullOrEmpty(fraseActual))
            {
                float a = Mathf.Clamp01(Mathf.Min(dtf / 0.3f, (6f - dtf) / 0.8f));
                float w = Mathf.Min(Screen.width * 0.7f, 1100f * k), h = 78f * k;
                var r = new Rect((Screen.width - w) / 2f, Screen.height - h - 170f * k, w, h);
                Caja(new Rect(r.x - 2f * k, r.y - 2f * k, r.width + 4f * k, r.height + 4f * k), new Color(colorPrincipal.r, colorPrincipal.g, colorPrincipal.b, 0.8f * a));
                Caja(r, new Color(0.01f, 0.07f, 0.04f, 0.9f * a));
                var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
                st.fontSize = Mathf.RoundToInt(24 * k); st.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(r.x + 16f * k, r.y, r.width - 32f * k, r.height), fraseActual, st);
            }
        }

        void Estilos()
        {
            if (estTitulo != null) return;
            estTitulo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            estNumero = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            estAviso = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        static void Caja(Rect r, Color c) { var g = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = g; }

        void OnGUI()
        {
            Estilos();
            float k = Screen.height / 1080f;
            float ancho = 300f * k, alto = 84f * k, margen = 28f * k;
            var panel = new Rect(Screen.width - ancho - margen, margen, ancho, alto);

            // pequeño "latido" al recoger
            float pulso = Mathf.Clamp01(1f - (Time.time - tUltima) / 0.4f);
            panel.x -= pulso * 4f * k; panel.width += pulso * 8f * k; panel.height += pulso * 4f * k;

            Caja(new Rect(panel.x - 2f * k, panel.y - 2f * k, panel.width + 4f * k, panel.height + 4f * k), new Color(colorPrincipal.r, colorPrincipal.g, colorPrincipal.b, 0.85f));
            Caja(panel, new Color(0.01f, 0.07f, 0.04f, 0.88f));

            estTitulo.fontSize = Mathf.RoundToInt(22 * k); estTitulo.normal.textColor = colorPrincipal;
            estNumero.fontSize = Mathf.RoundToInt(40 * k); estNumero.normal.textColor = Color.white;
            GUI.Label(new Rect(panel.x + 18f * k, panel.y + 6f * k, 150f * k, 36f * k), "ORBES", estTitulo);
            GUI.Label(new Rect(panel.x + panel.width - 150f * k - 16f * k, panel.y + 2f * k, 150f * k, 56f * k), recogidas + " / " + total, estNumero);

            // barra de progreso
            var barra = new Rect(panel.x + 18f * k, panel.y + panel.height - 22f * k, panel.width - 36f * k, 8f * k);
            Caja(barra, new Color(1f, 1f, 1f, 0.12f));
            float p = total > 0 ? (float)recogidas / total : 0f;
            Caja(new Rect(barra.x, barra.y, barra.width * p, barra.height), Color.Lerp(colorPrincipal, colorAcento, p));

            DibujarGuia(k);
            DibujarFrase(k);

            // aviso final
            float dt = Time.time - tAviso;
            if (dt >= 0f && dt < 7f)
            {
                float a = Mathf.Clamp01(Mathf.Min(dt / 0.4f, (7f - dt) / 0.8f));
                estAviso.fontSize = Mathf.RoundToInt(54 * k);
                var r = new Rect(0, Screen.height * 0.22f, Screen.width, 90f * k);
                estAviso.normal.textColor = new Color(0f, 0f, 0f, 0.6f * a);
                GUI.Label(new Rect(r.x + 3f * k, r.y + 3f * k, r.width, r.height), "¡Ciudad Dark Aero completada!", estAviso);
                estAviso.normal.textColor = new Color(colorPrincipal.r, colorPrincipal.g, colorPrincipal.b, a);
                GUI.Label(r, "¡Ciudad Dark Aero completada!", estAviso);
            }
        }
    }
}

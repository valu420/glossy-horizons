using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Minijuego de Frutiger Evil: "Limpia el sistema". Cuenta las ventanas emergentes cerradas
    /// y expone <see cref="Corrupcion"/> (1 = sistema infectado, 0 = limpio) para que el cielo,
    /// los glitches y la musica reaccionen. Va en un solo objeto de la escena; se dibuja con OnGUI.
    /// </summary>
    public class LimpiezaSistema : MonoBehaviour
    {
        public int total = 12;
        public Color colorPrincipal = new Color(1f, 0.25f, 0.6f);
        public Texture2D imagenLogro;   // imagen del registro "Sistema limpio" en la Aeropedia

        public const string IdLogro = "evil_sistema_limpio";

        /// <summary>1 = totalmente corrupto, 0 = sistema limpio.</summary>
        public static float Corrupcion { get; private set; } = 1f;
        public static int Cerradas { get; private set; }
        public static int Total { get; private set; }
        public static bool Completo => Total > 0 && Cerradas >= Total;

        float suave = 1f;
        bool festejado;
        Texture2D fondoRedondo;
        GUIStyle estiloCaja, estiloContador, estiloBanner;

        void Awake() { Cerradas = 0; Total = total; Corrupcion = 1f; Shader.SetGlobalFloat("_EVCorrupcion", 1f); }

        void OnDestroy() { if (fondoRedondo != null) Destroy(fondoRedondo); }

        void Update()
        {
            float objetivo = 1f - (Total > 0 ? Cerradas / (float)Total : 0f);
            suave = Mathf.MoveTowards(suave, objetivo, Time.deltaTime * 0.35f);
            Corrupcion = suave;
            Shader.SetGlobalFloat("_EVCorrupcion", suave);
            if (Completo && !festejado) Festejar();
        }

        // al cerrar la ultima ventana: fanfarria y logro en la Aeropedia
        void Festejar()
        {
            festejado = true;
            SonidosEvil.Completo();
            var img = imagenLogro;
            if (img == null) { var ph = FindAnyObjectByType<PantallaHistoria>(); if (ph != null) img = ph.Imagen("Mision"); }
            CatalogoAeropedia.RegistrarEvil(IdLogro, "Sistema limpio",
                "Cerraste las " + Total + " ventanas emergentes de las oficinas de Frutiger Evil sin dejarte engañar por los premios falsos.", img);
            // la flecha del tutorial señala el portal de vuelta al lobby
            foreach (var p in FindObjectsByType<GlossyHorizons.Core.PortalZona>(FindObjectsSortMode.None))
                if (p.escenaDestino == GlossyHorizons.Core.TransicionEscenas.EscenaHub) { FlechaGuia.Mostrar(p.transform, 3f); break; }
        }

        public static void VentanaCerrada() { Cerradas = Mathf.Min(Cerradas + 1, Total); }

        void OnGUI()
        {
            if (PantallaGaleria.AlgunaAbierta) return;   // mirando la pantalla de la historia: que no tape el visor
            float k = Screen.height / 1080f;
            if (estiloCaja == null)
            {
                fondoRedondo = Redondo(64, 26);
                estiloCaja = new GUIStyle { border = new RectOffset(26, 26, 26, 26) };
                estiloCaja.normal.background = fondoRedondo;
                estiloContador = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                estiloBanner = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            estiloContador.fontSize = Mathf.RoundToInt(26 * k);
            estiloBanner.fontSize = Mathf.RoundToInt(30 * k);

            // contador: pastilla de vidrio rojo con borde claro (como los paneles del Hub, pero en rojo)
            var caja = new Rect(Screen.width - 300 * k, 24 * k, 270 * k, 64 * k);
            Pastilla(caja, k);
            Sombreado(caja, "VENTANAS   " + Cerradas + " / " + Total, estiloContador, Color.white);

            string msg = Completo ? "¡SISTEMA LIMPIO! Vuelve al Lobby por el portal."
                       : (Time.timeSinceLevelLoad < 12f ? "Cierra todas las ventanas emergentes. Cuidado con las trampas." : null);
            if (msg != null)
            {
                float w = Mathf.Min(1100 * k, Screen.width - 40 * k);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height - 170 * k, w, 76 * k);
                Pastilla(r, k);
                Sombreado(r, msg, estiloBanner, Completo ? new Color(1f, 0.92f, 0.6f) : new Color(1f, 0.88f, 0.9f));
            }
        }

        void Pastilla(Rect r, float k)
        {
            var c = GUI.color;
            GUI.color = new Color(1f, 0.42f, 0.46f, 0.95f);                                   // borde
            GUI.Box(r, GUIContent.none, estiloCaja);
            GUI.color = new Color(0.30f, 0.02f, 0.06f, 0.92f);                                // vidrio rojo oscuro
            GUI.Box(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, r.height - 6 * k), GUIContent.none, estiloCaja);
            GUI.color = new Color(1f, 1f, 1f, 0.08f);                                         // brillo de arriba
            GUI.Box(new Rect(r.x + 8 * k, r.y + 5 * k, r.width - 16 * k, r.height * 0.42f), GUIContent.none, estiloCaja);
            GUI.color = c;
        }

        static void Sombreado(Rect r, string texto, GUIStyle estilo, Color color)
        {
            var c = GUI.color;
            GUI.color = new Color(0.25f, 0f, 0.03f, 0.9f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), texto, estilo);
            GUI.color = color;
            GUI.Label(r, texto, estilo);
            GUI.color = c;
        }

        static Texture2D Redondo(int tam, int radio)
        {
            var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float dx = Mathf.Max(radio - x - 0.5f, x + 0.5f - (tam - radio), 0f);
                    float dy = Mathf.Max(radio - y - 0.5f, y + 0.5f - (tam - radio), 0f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radio - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            tex.Apply();
            return tex;
        }
    }
}

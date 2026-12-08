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

        /// <summary>1 = totalmente corrupto, 0 = sistema limpio.</summary>
        public static float Corrupcion { get; private set; } = 1f;
        public static int Cerradas { get; private set; }
        public static int Total { get; private set; }
        public static bool Completo => Total > 0 && Cerradas >= Total;

        float suave = 1f;

        void Awake() { Cerradas = 0; Total = total; Corrupcion = 1f; Shader.SetGlobalFloat("_EVCorrupcion", 1f); }

        void Update()
        {
            float objetivo = 1f - (Total > 0 ? Cerradas / (float)Total : 0f);
            suave = Mathf.MoveTowards(suave, objetivo, Time.deltaTime * 0.35f);
            Corrupcion = suave;
            Shader.SetGlobalFloat("_EVCorrupcion", suave);
        }

        public static void VentanaCerrada() { Cerradas = Mathf.Min(Cerradas + 1, Total); }

        void OnGUI()
        {
            float k = Screen.height / 1080f;
            var caja = new Rect(Screen.width - 260 * k, 20 * k, 240 * k, 70 * k);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(caja, Texture2D.whiteTexture);
            GUI.color = colorPrincipal;
            var estilo = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22 * k), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUI.Label(caja, "VENTANAS  " + Cerradas + " / " + Total, estilo);
            GUI.color = Color.white;

            var banner = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * k), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            string msg = Completo ? "SISTEMA LIMPIO. Vuelve al Lobby por el portal."
                       : (Time.timeSinceLevelLoad < 12f ? "Cierra todas las ventanas emergentes. Cuidado con las trampas." : null);
            if (msg != null)
            {
                var r = new Rect(0, Screen.height - 150 * k, Screen.width, 60 * k);
                GUI.color = new Color(0, 0, 0, 0.8f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), msg, banner);
                GUI.color = Completo ? new Color(0.5f, 1f, 0.9f) : colorPrincipal; GUI.Label(r, msg, banner);
                GUI.color = Color.white;
            }
        }
    }
}

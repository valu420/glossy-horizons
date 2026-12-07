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

        static ContadorOrbes instancia;
        int recogidas;
        float tAviso = -100f;
        float tUltima = -100f;
        GUIStyle estTitulo, estNumero, estAviso;

        public static int Recogidas => instancia != null ? instancia.recogidas : 0;

        void Awake() { instancia = this; recogidas = 0; }
        void OnDestroy() { if (instancia == this) instancia = null; }

        public static void Recoger()
        {
            if (instancia == null) return;
            instancia.recogidas = Mathf.Min(instancia.total, instancia.recogidas + 1);
            instancia.tUltima = Time.time;
            if (instancia.recogidas >= instancia.total) instancia.tAviso = Time.time;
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
            Caja(panel, new Color(0.03f, 0.05f, 0.16f, 0.88f));

            estTitulo.fontSize = Mathf.RoundToInt(22 * k); estTitulo.normal.textColor = colorPrincipal;
            estNumero.fontSize = Mathf.RoundToInt(40 * k); estNumero.normal.textColor = Color.white;
            GUI.Label(new Rect(panel.x + 18f * k, panel.y + 6f * k, 150f * k, 36f * k), "ORBES", estTitulo);
            GUI.Label(new Rect(panel.x + panel.width - 150f * k - 16f * k, panel.y + 2f * k, 150f * k, 56f * k), recogidas + " / " + total, estNumero);

            // barra de progreso
            var barra = new Rect(panel.x + 18f * k, panel.y + panel.height - 22f * k, panel.width - 36f * k, 8f * k);
            Caja(barra, new Color(1f, 1f, 1f, 0.12f));
            float p = total > 0 ? (float)recogidas / total : 0f;
            Caja(new Rect(barra.x, barra.y, barra.width * p, barra.height), Color.Lerp(colorPrincipal, colorAcento, p));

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
                estTitulo.fontSize = Mathf.RoundToInt(26 * k);
                estTitulo.alignment = TextAnchor.MiddleCenter; estTitulo.normal.textColor = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(0, r.y + 86f * k, Screen.width, 40f * k), "Las 10 orbes están contigo", estTitulo);
                estTitulo.alignment = TextAnchor.MiddleLeft;
            }
        }
    }
}

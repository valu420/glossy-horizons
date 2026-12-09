using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Piscina de agua roja: el jugador puede entrar y hundirse. Dentro del agua se mueve lento (modo charco,
    /// sin saltar), cae despacio y, si la camara queda bajo la superficie, la pantalla se tine de rojo.
    /// Se sale por la rampa. La zona se define con <see cref="zona"/> (en coordenadas de mundo).
    /// </summary>
    public class AguaRoja : MonoBehaviour
    {
        public Bounds zona = new Bounds(new Vector3(62f, -1.5f, 0f), new Vector3(24f, 3f, 18f));
        public float nivelAgua = -0.3f;
        public float gravedadEnAgua = -2.4f;
        public ParticleSystem salpicadura;

        ControladorJugador jug;
        bool dentro; float gravOriginal, tinte, densidadBase; Color nieblaBase;

        void Start() { densidadBase = RenderSettings.fogDensity; nieblaBase = RenderSettings.fogColor; }

        void Update()
        {
            if (jug == null) { jug = FindFirstObjectByType<ControladorJugador>(); if (jug == null) return; }
            bool ahora = zona.Contains(jug.transform.position + Vector3.up * 0.2f);
            if (ahora && !dentro)
            {
                dentro = true; gravOriginal = jug.gravedad;
                jug.gravedad = gravedadEnAgua; jug.ModoCharco = true;
                if (salpicadura != null) { salpicadura.transform.position = new Vector3(jug.transform.position.x, nivelAgua, jug.transform.position.z); salpicadura.Play(); }
            }
            else if (!ahora && dentro)
            {
                dentro = false; jug.gravedad = gravOriginal; jug.ModoCharco = false;
                if (salpicadura != null) { salpicadura.transform.position = new Vector3(jug.transform.position.x, nivelAgua, jug.transform.position.z); salpicadura.Play(); }
            }

            var cam = Camera.main;
            bool sumergida = cam != null && zona.Contains(cam.transform.position) && cam.transform.position.y < nivelAgua;
            float antes = tinte;
            tinte = Mathf.MoveTowards(tinte, sumergida ? 1f : 0f, Time.deltaTime * 3f);
            if (tinte > 0f || antes > 0f)
            {
                RenderSettings.fogDensity = Mathf.Lerp(densidadBase, 0.20f, tinte);
                RenderSettings.fogColor = Color.Lerp(nieblaBase, new Color(0.35f, 0.02f, 0.03f), tinte);
            }
        }

        void OnDisable() { if (dentro && jug != null) { jug.gravedad = gravOriginal; jug.ModoCharco = false; } }

        void OnGUI()
        {
            if (tinte <= 0.01f) return;
            GUI.color = new Color(0.55f, 0.02f, 0.04f, 0.5f * tinte);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}

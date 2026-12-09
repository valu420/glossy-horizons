using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Océano cristalino alrededor del Hub. Guarda el contorno de la costa (radio por grado desde el centro de
    /// la isla) para que peces y orcas naden siguiendo la orilla, y da la profundidad del fondo en cada punto.
    /// En Play: las ondulitas del agua y las cáusticas del fondo se mueven, las algas se mecen y, si existe el
    /// parche de olas de los delfines (AguaViva), le abre un hueco al mar para que el agua no se vea doble.
    /// </summary>
    public class Oceano : MonoBehaviour
    {
        public static Oceano Instancia { get; private set; }

        public Vector3 centro;
        public float nivel;                       // altura del agua (mundo)
        public float[] costa = new float[360];    // radio de la costa por grado (0° = +X, 90° = +Z)
        public MeshFilter mar;                    // superficie del mar (Isla/Mar)
        public Renderer fondo;                    // fondo marino: material 0 arena, material 1 cáusticas
        public Transform[] algas;
        public float medio = 900f;                // medio lado del cuadrado del mar
        public float uvMetros = 20f;              // metros por repetición de la textura del mar
        public Vector2 desplazarOlas = new Vector2(0.012f, 0.007f);
        public Vector2 desplazarCausticas = new Vector2(0.02f, -0.012f);

        Quaternion[] algaBase;
        float[] algaFase;
        MaterialPropertyBlock mpbMar, mpbCaus;
        Vector4 stMar = new Vector4(1, 1, 0, 0), stCaus = new Vector4(1, 1, 0, 0);
        bool hueco;
        Renderer rMar;

        // ------------------------------------------------------------------ profundidad del fondo
        /// <summary>Metros bajo el agua del fondo marino a una distancia (m) de la costa (negativo = bajo la isla).</summary>
        public static float ProfundidadFondo(float d)
        {
            if (d <= 0f) return 3f;
            return 3f + 3f * Suave(0f, 30f, d) + 6f * Suave(30f, 90f, d) + 40f * Suave(90f, 400f, d);
        }

        static float Suave(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static float RadioCosta(float[] costa, float grados)
        {
            grados = Mathf.Repeat(grados, 360f);
            int a = Mathf.FloorToInt(grados) % 360, b = (a + 1) % 360;
            return Mathf.Lerp(costa[a], costa[b], grados - Mathf.Floor(grados));
        }

        public float RadioCosta(float grados) => RadioCosta(costa, grados);

        /// <summary>Radio de la costa promediado en ±ventana grados: un contorno sin entrantes ni salientes bruscos.</summary>
        public float RadioSuave(float grados, float ventana)
        {
            float suma = 0f; int n = 0;
            for (float g = -ventana; g <= ventana; g += 2f) { suma += Mathf.Max(RadioCosta(grados + g), RadioCosta(grados)); n++; }
            return suma / n;
        }

        public static float Angulo(Vector3 centro, Vector3 p) => Mathf.Repeat(Mathf.Atan2(p.z - centro.z, p.x - centro.x) * Mathf.Rad2Deg, 360f);

        /// <summary>Punto a 'distancia' metros de la costa, mar adentro, en el ángulo dado (y = nivel del agua).</summary>
        public Vector3 Punto(float grados, float distancia)
        {
            float r = RadioCosta(grados) + distancia, a = grados * Mathf.Deg2Rad;
            return new Vector3(centro.x + Mathf.Cos(a) * r, nivel, centro.z + Mathf.Sin(a) * r);
        }

        /// <summary>Distancia (m) de un punto a la costa, medida desde el centro de la isla.</summary>
        public float DistanciaCosta(Vector3 p)
        {
            float r = new Vector2(p.x - centro.x, p.z - centro.z).magnitude;
            return r - RadioCosta(Angulo(centro, p));
        }

        public float AlturaFondo(Vector3 p) => nivel - ProfundidadFondo(DistanciaCosta(p));

        // ------------------------------------------------------------------ Play
        void Awake()
        {
            if (!Application.isPlaying) return;
            Instancia = this;
            if (mar != null) nivel = mar.transform.position.y;      // por si el mar se movió después de armar el océano
            mpbMar = new MaterialPropertyBlock(); mpbCaus = new MaterialPropertyBlock();
            if (mar != null)
            {
                rMar = mar.GetComponent<Renderer>();
                if (rMar != null && rMar.sharedMaterial != null && rMar.sharedMaterial.HasProperty("_BaseMap"))
                { var s = rMar.sharedMaterial.GetTextureScale("_BaseMap"); stMar = new Vector4(s.x, s.y, 0, 0); }
            }
            if (fondo != null && fondo.sharedMaterials.Length > 1 && fondo.sharedMaterials[1] != null)
            { var s = fondo.sharedMaterials[1].GetTextureScale("_BaseMap"); stCaus = new Vector4(s.x, s.y, 0, 0); }
            if (algas != null)
            {
                algaBase = new Quaternion[algas.Length]; algaFase = new float[algas.Length];
                for (int i = 0; i < algas.Length; i++)
                {
                    if (algas[i] == null) continue;
                    algaBase[i] = algas[i].localRotation;
                    algaFase[i] = algas[i].position.x * 0.13f + algas[i].position.z * 0.07f;
                }
            }
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Update()
        {
            if (!Application.isPlaying) return;
            float t = Time.time;
            if (rMar != null)
            {
                rMar.GetPropertyBlock(mpbMar);
                mpbMar.SetVector("_BaseMap_ST", new Vector4(stMar.x, stMar.y, t * desplazarOlas.x, t * desplazarOlas.y));
                rMar.SetPropertyBlock(mpbMar);
            }
            if (fondo != null && fondo.sharedMaterials.Length > 1)
            {
                float esc = 1f + 0.05f * Mathf.Sin(t * 0.6f);
                fondo.GetPropertyBlock(mpbCaus, 1);
                mpbCaus.SetVector("_BaseMap_ST", new Vector4(stCaus.x * esc, stCaus.y * esc,
                    t * desplazarCausticas.x + 0.06f * Mathf.Sin(t * 0.37f), t * desplazarCausticas.y + 0.06f * Mathf.Cos(t * 0.29f)));
                fondo.SetPropertyBlock(mpbCaus, 1);
            }
            if (algas != null)
                for (int i = 0; i < algas.Length; i++)
                {
                    var a = algas[i];
                    if (a == null) continue;
                    float f = algaFase[i];
                    a.localRotation = algaBase[i] * Quaternion.Euler(4.5f * Mathf.Sin(t * 0.55f + f), 0f, 3.5f * Mathf.Sin(t * 0.43f + f * 1.7f));
                }
            if (!hueco && AguaViva.Instancia != null && mar != null) AbrirHueco(AguaViva.Instancia);
        }

        /// <summary>El parche de olas usa el mismo material: el mar le deja un hueco del mismo tamaño.</summary>
        void AbrirHueco(AguaViva parche)
        {
            hueco = true;
            var c = mar.transform.InverseTransformPoint(parche.transform.position);
            float m = parche.tamano * 0.5f;
            mar.sharedMesh = Superficie(medio, uvMetros, new Rect(c.x - m, c.z - m, m * 2f, m * 2f));
        }

        /// <summary>Cuadrado plano (espacio local del mar) con un hueco rectangular opcional; UV = metros / uvMetros.</summary>
        public static Mesh Superficie(float medio, float uvMetros, Rect? hueco = null)
        {
            var rects = new System.Collections.Generic.List<Rect>();
            if (hueco == null) rects.Add(Rect.MinMaxRect(-medio, -medio, medio, medio));
            else
            {
                var h = hueco.Value;
                rects.Add(Rect.MinMaxRect(-medio, -medio, medio, h.yMin));          // sur
                rects.Add(Rect.MinMaxRect(-medio, h.yMax, medio, medio));           // norte
                rects.Add(Rect.MinMaxRect(-medio, h.yMin, h.xMin, h.yMax));         // oeste
                rects.Add(Rect.MinMaxRect(h.xMax, h.yMin, medio, h.yMax));          // este
            }
            var vs = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var tri = new System.Collections.Generic.List<int>();
            foreach (var r in rects)
            {
                if (r.width <= 0f || r.height <= 0f) continue;
                // en piezas de ~100 m: la iluminación y la niebla se ven parejas
                int nx = Mathf.Max(1, Mathf.CeilToInt(r.width / 100f)), nz = Mathf.Max(1, Mathf.CeilToInt(r.height / 100f));
                int b = vs.Count;
                for (int j = 0; j <= nz; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float x = Mathf.Lerp(r.xMin, r.xMax, i / (float)nx), z = Mathf.Lerp(r.yMin, r.yMax, j / (float)nz);
                        vs.Add(new Vector3(x, 0f, z)); uv.Add(new Vector2(x, z) / uvMetros);
                    }
                for (int j = 0; j < nz; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        int a = b + j * (nx + 1) + i;
                        tri.Add(a); tri.Add(a + nx + 1); tri.Add(a + 1);
                        tri.Add(a + 1); tri.Add(a + nx + 1); tri.Add(a + nx + 2);
                    }
            }
            var mesh = new Mesh { name = hueco == null ? "Superficie_Mar" : "Superficie_Mar_Hueco" };
            mesh.SetVertices(vs); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}

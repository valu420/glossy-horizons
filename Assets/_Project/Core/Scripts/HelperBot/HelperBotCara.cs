// HelperBot: la cara que se ve en la pantalla de su cabeza.
// Dibuja por código (sin texturas hechas a mano) una textura pequeña con fondo cian de vidrio y rasgos blancos
// brillantes: ojos, boca, cejas, rubor y adornos (corazones, estrellas, "...", gotita, zzz).
// Cada expresión es un conjunto de rasgos; al cambiar de expresión los rasgos se mezclan suave.
// Solo se redibuja cuando algo cambió (parpadeo, mirada, transición), así casi no cuesta nada.
using UnityEngine;

public enum ExpresionBot { Neutral, Feliz, Sorpresa, Guino, Pensando, Amor, Triste, Enojado, Dormido, Emocionado, Confundido }

public class HelperBotCara
{
    // ---- tipos de rasgo
    enum Ojo { Pastilla, Arco, Circulo, Linea, Corazon, Estrella, Espiral }
    enum Boca { Punto, Sonrisa, Abierta, Plana, Triste, Ondulada, Grande }

    struct Rasgos
    {
        public Ojo ojoI, ojoD;
        public Boca boca;
        public float cejas;        // -1 enojado (hacia adentro), 0 sin cejas, +1 triste/preocupado
        public bool rubor, puntos, gota, zzz, interrogacion;
        public float escalaOjos;   // 1 normal
    }

    static Rasgos De(ExpresionBot e)
    {
        var r = new Rasgos { ojoI = Ojo.Pastilla, ojoD = Ojo.Pastilla, boca = Boca.Punto, escalaOjos = 1f };
        switch (e)
        {
            case ExpresionBot.Feliz: r.ojoI = r.ojoD = Ojo.Arco; r.boca = Boca.Sonrisa; r.rubor = true; break;
            case ExpresionBot.Sorpresa: r.ojoI = r.ojoD = Ojo.Circulo; r.boca = Boca.Abierta; r.escalaOjos = 1.15f; break;
            case ExpresionBot.Guino: r.ojoI = Ojo.Arco; r.ojoD = Ojo.Pastilla; r.boca = Boca.Sonrisa; break;
            case ExpresionBot.Pensando: r.boca = Boca.Plana; r.puntos = true; break;
            case ExpresionBot.Amor: r.ojoI = r.ojoD = Ojo.Corazon; r.boca = Boca.Sonrisa; r.rubor = true; break;
            case ExpresionBot.Triste: r.boca = Boca.Triste; r.cejas = 1f; r.gota = true; break;
            case ExpresionBot.Enojado: r.boca = Boca.Plana; r.cejas = -1f; break;
            case ExpresionBot.Dormido: r.ojoI = r.ojoD = Ojo.Linea; r.boca = Boca.Punto; r.zzz = true; break;
            case ExpresionBot.Emocionado: r.ojoI = r.ojoD = Ojo.Estrella; r.boca = Boca.Grande; r.escalaOjos = 1.1f; break;
            case ExpresionBot.Confundido: r.ojoI = Ojo.Espiral; r.ojoD = Ojo.Pastilla; r.boca = Boca.Ondulada; r.interrogacion = true; break;
        }
        return r;
    }

    // ---- estado
    readonly Texture2D tex;
    readonly Color32[] px;
    readonly int W, H;
    readonly float aspecto;
    Rasgos actual, anterior;
    float mezcla = 1f;              // 0 -> se ve "anterior", 1 -> se ve "actual"
    float ultimaFirma = float.NaN;

    public Texture2D Textura => tex;
    public ExpresionBot Expresion { get; private set; }

    public HelperBotCara(int alto, float aspectoPantalla)
    {
        aspecto = Mathf.Max(0.5f, aspectoPantalla);
        H = alto; W = Mathf.RoundToInt(alto * aspecto);
        tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "HelperBot_Cara", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        px = new Color32[W * H];
        actual = anterior = De(ExpresionBot.Neutral);
    }

    public void CambiarExpresion(ExpresionBot e)
    {
        if (e == Expresion && mezcla >= 1f) return;
        anterior = actual;
        actual = De(e);
        Expresion = e;
        mezcla = 0f;
    }

    /// <param name="parpadeo">0 abierto .. 1 cerrado</param>
    /// <param name="mirada">desplazamiento de los ojos (-1..1 en x e y)</param>
    public void Actualizar(float dt, float parpadeo, Vector2 mirada, float tiempo)
    {
        mezcla = Mathf.MoveTowards(mezcla, 1f, dt * 7f);
        bool animados = actual.puntos || actual.zzz || actual.gota || actual.interrogacion || actual.ojoI == Ojo.Espiral;
        // firma: si nada visible cambió, no se redibuja
        float firma = mezcla * 1000f + Mathf.Round(parpadeo * 20f) * 7f + Mathf.Round(mirada.x * 20f) * 13f + Mathf.Round(mirada.y * 20f) * 17f
                      + (animados ? Mathf.Floor(tiempo * 12f) * 0.37f : 0f) + (int)Expresion * 100000f;
        if (firma == ultimaFirma) return;
        ultimaFirma = firma;
        Dibujar(parpadeo, mirada, tiempo);
    }

    // ================================================================== dibujo
    void Dibujar(float parpadeo, Vector2 mirada, float t)
    {
        float s = Mathf.SmoothStep(0f, 1f, mezcla);
        // durante la mezcla se "achica" lo anterior y "crece" lo nuevo (pop elástico)
        float escA = 1f - s, escB = s < 1f ? Mathf.Lerp(0.3f, 1f, s) + Mathf.Sin(s * Mathf.PI) * 0.15f : 1f;
        float pxSize = 1f / H;    // tamaño de un píxel en coordenadas de cara (alto = 1)

        var fondoArriba = new Color(0.62f, 1.00f, 1.00f);   // cian brillante, como la pantalla del diseño
        var fondoAbajo = new Color(0.30f, 0.90f, 0.98f);
        var blanco = new Color(1f, 1f, 1f);
        var rosa = new Color(1f, 0.55f, 0.75f);

        for (int y = 0; y < H; y++)
        {
            float v = (y + 0.5f) / H;                       // 0 abajo .. 1 arriba
            var fondo = Color.Lerp(fondoAbajo, fondoArriba, v);
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W;
                // coordenadas centradas: alto 1, ancho = aspecto
                var p = new Vector2((u - 0.5f) * aspecto, v - 0.5f);
                var c = fondo;
                // líneas de barrido y viñeta: le dan cara de pantalla de vidrio
                if ((y & 3) == 0) c *= 0.985f;
                float vig = Mathf.Clamp01(1f - Vector2.Scale(p, new Vector2(1f / aspecto, 1f)).sqrMagnitude * 1.6f);
                c = Color.Lerp(c * 0.88f, c, vig);
                // brillo diagonal (reflejo del vidrio)
                float diag = p.x * 0.6f + p.y;
                if (diag > 0.28f && diag < 0.36f) c = Color.Lerp(c, blanco, 0.18f);

                float aRubor = 0f, aRasgo = 0f, aBrillo = 0f;
                if (escA > 0.01f) DibujarRasgos(anterior, p, escA, parpadeo, mirada, t, pxSize, ref aRasgo, ref aRubor, ref aBrillo);
                if (escB > 0.01f) DibujarRasgos(actual, p, escB, parpadeo, mirada, t, pxSize, ref aRasgo, ref aRubor, ref aBrillo);

                c = Color.Lerp(c, rosa, aRubor * 0.6f);
                c = Color.Lerp(c, blanco, Mathf.Clamp01(aBrillo * 0.35f));   // resplandor alrededor de los rasgos
                c = Color.Lerp(c, blanco, aRasgo);
                c.a = 1f;
                px[y * W + x] = c;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false);
    }

    void DibujarRasgos(Rasgos r, Vector2 p, float esc, float parpadeo, Vector2 mirada, float t, float pxs,
                ref float aRasgo, ref float aRubor, ref float aBrillo)
    {
        // todo escala desde el centro de la cara
        var q = p / esc;
        float px = pxs / esc;
        var look = new Vector2(mirada.x * 0.06f, mirada.y * 0.04f);
        float sep = 0.2f;                                  // media distancia entre ojos
        var ojoI = new Vector2(-sep, 0.08f) + look;
        var ojoD = new Vector2(sep, 0.08f) + look;
        float d = float.MaxValue;

        d = Mathf.Min(d, DistOjo(r.ojoI, q - ojoI, r.escalaOjos, parpadeo, t, false));
        d = Mathf.Min(d, DistOjo(r.ojoD, q - ojoD, r.escalaOjos, parpadeo, t, true));
        d = Mathf.Min(d, DistBoca(r.boca, q - new Vector2(look.x * 0.5f, -0.2f), t));

        if (r.cejas != 0f)
            for (int s = -1; s <= 1; s += 2)
            {
                var c = new Vector2(s * sep, 0.26f) + look;
                float inclin = r.cejas < 0f ? -s * 0.06f : s * 0.05f;   // enojado: bajan hacia adentro; triste: suben hacia adentro
                d = Mathf.Min(d, Capsula(q, c + new Vector2(-0.07f, -inclin), c + new Vector2(0.07f, inclin), 0.017f));
            }
        if (r.puntos)       // "..." pensando, aparecen uno a uno
        {
            int n = Mathf.FloorToInt(t * 2.5f) % 4;
            for (int i = 0; i < n; i++)
                d = Mathf.Min(d, (q - new Vector2(0.18f + i * 0.08f, 0.36f)).magnitude - 0.025f);
        }
        if (r.gota)         // gotita de sudor que baja
        {
            float y = 0.3f - Mathf.Repeat(t * 0.25f, 0.25f);
            var g = q - new Vector2(0.38f, y);
            d = Mathf.Min(d, Mathf.Max(g.magnitude - 0.035f, -(g.y + 0.06f)) );
            d = Mathf.Min(d, Capsula(q, new Vector2(0.38f, y), new Vector2(0.38f, y + 0.05f), 0.012f));
        }
        if (r.zzz)
            for (int i = 0; i < 3; i++)
            {
                float ph = Mathf.Repeat(t * 0.6f + i * 0.33f, 1f);
                var c = new Vector2(0.28f + i * 0.07f + ph * 0.03f, 0.2f + i * 0.08f + ph * 0.05f);
                float sz = 0.025f + i * 0.008f;
                d = Mathf.Min(d, LetraZ(q - c, sz));
            }
        if (r.interrogacion)
        {
            var c = new Vector2(0.4f, 0.3f + Mathf.Sin(t * 3f) * 0.015f);
            d = Mathf.Min(d, Mathf.Abs((q - c).magnitude - 0.045f) - 0.012f + (q.y < c.y - 0.01f && q.x < c.x ? 1f : 0f));
            d = Mathf.Min(d, Capsula(q, c + new Vector2(0f, -0.045f), c + new Vector2(0f, -0.075f), 0.012f));
            d = Mathf.Min(d, (q - (c + new Vector2(0f, -0.11f))).magnitude - 0.014f);
        }

        float cobertura = Mathf.Clamp01(0.5f - d / px);
        aRasgo = Mathf.Max(aRasgo, cobertura);
        aBrillo = Mathf.Max(aBrillo, Mathf.Clamp01(1f - d / 0.035f));
        if (r.rubor)
            for (int s = -1; s <= 1; s += 2)
            {
                var b = q - new Vector2(s * 0.33f, -0.08f);
                float e = (b.x * b.x) / (0.07f * 0.07f) + (b.y * b.y) / (0.035f * 0.035f);
                aRubor = Mathf.Max(aRubor, Mathf.Clamp01(1.2f - e));
            }
    }

    static float DistOjo(Ojo tipo, Vector2 p, float esc, float parpadeo, float t, bool derecho)
    {
        p /= esc;
        switch (tipo)
        {
            case Ojo.Pastilla:
            {
                float h = Mathf.Lerp(0.075f, 0.002f, parpadeo);  // al parpadear se vuelve una línea
                return Capsula(p, new Vector2(0f, -h), new Vector2(0f, h), 0.034f) * esc;
            }
            case Ojo.Arco:       // ^ (feliz)
                return Arco(p - new Vector2(0f, -0.04f), 0.075f, 0.022f, true) * esc;
            case Ojo.Circulo:
            {
                float r = Mathf.Lerp(0.075f, 0.01f, parpadeo);
                return Mathf.Abs(p.magnitude - r) - 0.022f;
            }
            case Ojo.Linea:
                return Capsula(p, new Vector2(-0.055f, 0f), new Vector2(0.055f, 0f), 0.017f) * esc;
            case Ojo.Corazon:
            {
                float lat = 1f + Mathf.Sin(t * 8f) * 0.08f;     // late
                return Corazon(p / (0.1f * lat)) * 0.1f * lat * esc;
            }
            case Ojo.Estrella:
                return Estrella(p, 0.085f, t * (derecho ? 1.5f : -1.5f)) * esc;
            case Ojo.Espiral:
            {
                float ang = Mathf.Atan2(p.y, p.x) + t * 6f;
                float r = p.magnitude;
                float vuelta = (r - ang / (2f * Mathf.PI) * 0.03f);
                float dd = Mathf.Abs(Mathf.Repeat(vuelta, 0.03f) - 0.015f) - 0.006f;
                return r > 0.085f ? r - 0.085f : dd;
            }
        }
        return 1f;
    }

    static float DistBoca(Boca tipo, Vector2 p, float t)
    {
        switch (tipo)
        {
            case Boca.Punto: return p.magnitude - 0.03f;
            case Boca.Sonrisa: return Arco(p - new Vector2(0f, 0.05f), 0.09f, 0.02f, false);
            case Boca.Triste: return Arco(p - new Vector2(0f, -0.06f), 0.08f, 0.02f, true);
            case Boca.Plana: return Capsula(p, new Vector2(-0.06f, 0f), new Vector2(0.06f, 0f), 0.017f);
            case Boca.Abierta:
            {
                var e = new Vector2(p.x / 0.045f, p.y / 0.06f);
                return (e.magnitude - 1f) * 0.045f;
            }
            case Boca.Grande:      // "D" abierta y feliz
            {
                var q = p - new Vector2(0f, 0.03f);
                float semic = Mathf.Max(q.magnitude - 0.09f, q.y);
                return semic;
            }
            case Boca.Ondulada:
            {
                float y = Mathf.Sin(p.x * 70f + t * 4f) * 0.012f;
                return Mathf.Max(Mathf.Abs(p.y - y) - 0.014f, Mathf.Abs(p.x) - 0.08f);
            }
        }
        return 1f;
    }

    // ---- primitivas de distancia (negativo = adentro)
    static float Capsula(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        var pa = p - a; var ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude - r;
    }

    /// <summary>Medio anillo: arriba (^, "n") o abajo (sonrisa, "u").</summary>
    static float Arco(Vector2 p, float radio, float grosor, bool arriba)
    {
        bool lado = arriba ? p.y >= 0f : p.y <= 0f;
        if (lado) return Mathf.Abs(p.magnitude - radio) - grosor;
        // fuera del medio arco: distancia a las puntas redondeadas
        return Mathf.Min((p - new Vector2(-radio, 0f)).magnitude, (p - new Vector2(radio, 0f)).magnitude) - grosor;
    }

    static float Corazon(Vector2 p)     // corazón de tamaño ~1, centrado
    {
        p.y += 0.55f;
        p.x = Mathf.Abs(p.x);
        if (p.y + p.x > 1f) return Mathf.Sqrt((p - new Vector2(0.25f, 0.75f)).sqrMagnitude) - Mathf.Sqrt(2f) / 4f;
        float a = (p - new Vector2(0f, 1f)).sqrMagnitude;
        float m = Mathf.Max(p.x + p.y, 0f) * 0.5f;
        float b = (p - new Vector2(m, m)).sqrMagnitude;
        return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(p.x - p.y);
    }

    static float Estrella(Vector2 p, float r, float giro)
    {
        float ang = Mathf.Atan2(p.y, p.x) + giro;
        float k = Mathf.Cos(Mathf.Repeat(ang, 2f * Mathf.PI / 5f) - Mathf.PI / 5f);
        float radio = r * Mathf.Lerp(0.45f, 1f, Mathf.Pow(Mathf.Clamp01((k - 0.809f) / 0.191f), 1.5f));
        return p.magnitude - radio;
    }

    static float LetraZ(Vector2 p, float s)
    {
        float d = Capsula(p, new Vector2(-s, s), new Vector2(s, s), s * 0.25f);
        d = Mathf.Min(d, Capsula(p, new Vector2(s, s), new Vector2(-s, -s), s * 0.25f));
        d = Mathf.Min(d, Capsula(p, new Vector2(-s, -s), new Vector2(s, -s), s * 0.25f));
        return d;
    }
}

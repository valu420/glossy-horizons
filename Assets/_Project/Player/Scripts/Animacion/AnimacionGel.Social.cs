// HU-42 / HU-43: piezas de animación para la vida social de los habitantes (parte de AnimacionGel).
//   - Burbuja de diálogo: la nube de siempre con un ícono adentro (corazón, nota, "?", "!"), sin texto.
//     La usa HabitanteGel.Social al conversar (HU-42) y al alcanzarse jugando a perseguirse (HU-44).
//   - Mano tomada: una de las manos flotantes va hacia un punto del mundo (la mano del compañero) y se queda ahí,
//     mientras el resto del cuerpo sigue animándose normal (caminar, respirar...). La usa HU-43.
using UnityEngine;

public partial class AnimacionGel
{
    // ------------------------------------------------------------------ burbuja de diálogo (HU-42)
    Burbuja burbujaDialogo;
    SpriteRenderer iconoDialogo;
    Texture2D iconoActual;
    float finDialogo;

    /// <summary>Muestra sobre la cabeza una burbuja con un ícono (sin texto) durante unos segundos.</summary>
    public void MostrarBurbujaDialogo(Texture2D icono, float segundos)
    {
        if (icono == null) return;
        if (burbujaDialogo == null)
        {
            burbujaDialogo = CrearBurbuja("Burbuja_Dialogo", texturaNube);
            if (burbujaDialogo == null) return;
            var go = new GameObject("Icono");
            go.transform.SetParent(burbujaDialogo.sr.transform, false);
            float u = tamanoBurbuja / 512f;                                  // metros por píxel de la nube
            go.transform.localPosition = new Vector3(24f * u, 16f * u, -0.01f);
            iconoDialogo = go.AddComponent<SpriteRenderer>();
            iconoDialogo.sortingOrder = 1;                                   // por delante de la nube
        }
        if (icono != iconoActual)
        {
            iconoActual = icono;
            float alto = tamanoBurbuja * 0.42f;
            iconoDialogo.sprite = Sprite.Create(icono, new Rect(0, 0, icono.width, icono.height), new Vector2(0.5f, 0.5f), icono.height / alto);
            burbujaDialogo.visible = 0f;                                     // vuelve a aparecer con rebote
        }
        finDialogo = Time.time + segundos;
    }

    public void OcultarBurbujaDialogo() { finDialogo = 0f; }

    void ActualizarDialogo(float dt)
    {
        if (burbujaDialogo == null) return;
        Actualizar(burbujaDialogo, Time.time < finDialogo, dt, true);
        if (iconoDialogo != null) iconoDialogo.color = new Color(1f, 1f, 1f, burbujaDialogo.visible);
    }

    // ------------------------------------------------------------------ mano tomada (HU-43)
    int ladoManoTomada, ladoManoMostrado;     // -1 izquierda, +1 derecha, 0 ninguna
    Vector3 puntoManoTomada;
    float pesoManoTomada;

    /// <summary>Lleva la mano de ese lado (-1 izquierda, +1 derecha) hacia un punto del mundo. Llamar cada frame.</summary>
    public void TomarDeLaMano(int lado, Vector3 puntoMundo)
    {
        ladoManoTomada = lado < 0 ? -1 : 1;
        puntoManoTomada = puntoMundo;
    }

    public void SoltarMano() { ladoManoTomada = 0; }

    void ActualizarManoTomada(float dt)
    {
        pesoManoTomada = Suavizar(pesoManoTomada, ladoManoTomada != 0 ? 1f : 0f, 7f, dt);
        if (ladoManoTomada != 0) ladoManoMostrado = ladoManoTomada;
    }

    void AplicarManoTomada(Pieza m, ref Vector3 off, ref Quaternion objetivo)
    {
        if (m == null || pesoManoTomada < 0.001f || (m.lado > 0 ? 1 : -1) != ladoManoMostrado) return;
        Vector3 local = transform.InverseTransformPoint(puntoManoTomada) - Vector3.up * elevacion;
        local.y = m.basePos.y + 0.03f;                                       // a la altura de la mano, un poco adelante
        local.z = Mathf.Max(local.z, m.basePos.z + 0.04f);
        Vector3 hacia = Vector3.ClampMagnitude(local - m.basePos, 0.45f);    // sin estirarse más que el brazo
        off = Vector3.Lerp(off, hacia, pesoManoTomada);
        var dir = new Vector3(m.lado, -0.35f, 0.2f).normalized;              // la mano apunta hacia el compañero
        objetivo = Quaternion.Slerp(objetivo, Quaternion.FromToRotation(m.ejeLargo, dir), pesoManoTomada);
    }
}

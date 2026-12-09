// HU-45 (épica E11 · Cámara fotográfica): pose de "sostener la cámara" del personaje de gel.
// Parte de AnimacionGel, en un archivo aparte. Usa la misma mezcla suave que los emotes:
//   - las dos manitos suben y toman la cámara de los costados, a la altura de la cara
//   - la cabeza se inclina un poquito hacia el visor y el cuerpo respira tranquilo
// La cámara (la CamaraBot en miniatura) la pone CamaraEnManos entre las dos manos,
// así sube y baja con ellas cuando el personaje la levanta o la guarda.
// HU-46: al tomar una foto (DispararCamara) la mano derecha presiona el botón, la cámara "patea" un poquito
// hacia atrás, el personaje parpadea con el destello y luego sonríe con los ojos felices.
using UnityEngine;

public partial class AnimacionGel
{
    [Header("Cámara en manos (HU-45)")]
    [Tooltip("Ancho de la cámara que sostiene (metros): las manos la toman de los costados")]
    public float anchoCamaraEnManos = 0.42f;
    [Tooltip("Qué tan adelante de la cara la sostiene (además del radio de la cabeza)")]
    public float distanciaCamaraEnManos = 0.13f;

    bool sosteniendoCamara, poseCamaraVisible;
    float tCamara;
    Vector3 centroCamaraLocal = new Vector3(0f, 1.25f, 0.4f);
    Vector3 aplastarCamara = Vector3.one;          // aplastar/estirar actual del cuerpo (la cámara lo sigue)
    float momentoDisparo = -99f;

    public bool SosteniendoCamara => sosteniendoCamara;
    /// <summary>0..1: cuánto de la pose de cámara se ve ahora (sube al levantarla, baja al guardarla).</summary>
    public float PesoPoseCamara => poseCamaraVisible ? pesoEmote : 0f;

    /// <summary>Dónde va el centro de la cámara cuando está levantada (delante de la cara), en el mundo.</summary>
    public Vector3 PuntoCamaraMundo =>
        transform.TransformPoint(giroTodo * Vector3.Scale(centroCamaraLocal, aplastarCamara) + Vector3.up * elevacion);

    /// <summary>
    /// 0..1: golpe del disparo (sube en 40 ms y se apaga en ~0.4 s). CamaraEnManos lo usa para el retroceso.
    /// </summary>
    public float ImpulsoDisparo
    {
        get
        {
            float d = Time.time - momentoDisparo;
            if (d < 0f || d > 0.7f) return 0f;
            return d < 0.04f ? d / 0.04f : Mathf.Exp(-(d - 0.04f) * 9f);
        }
    }

    /// <summary>Animación de tomar una foto (la llama DisparoCamara, HU-46).</summary>
    public void DispararCamara()
    {
        if (!sosteniendoCamara) return;
        momentoDisparo = Time.time;
        quieto = 0f;
    }

    /// <summary>Levanta (true) o guarda (false) la cámara. La usa ModoCamaraHUD a través de CamaraEnManos.</summary>
    public void SostenerCamara(bool sostener)
    {
        if (sostener == sosteniendoCamara) return;
        sosteniendoCamara = sostener;
        if (!sostener) return;
        if (EnEmote) CancelarEmote();
        emoteMostrado = -1;
        tCamara = 0f;
        quieto = 0f;
        if (Durmiendo) Despertar();
        Rebotar(-0.08f);                                  // saltito de emoción al sacar la cámara
    }

    PoseEmote PoseCamara(float t)
    {
        var p = PoseNeutra();
        float yCabeza = cabeza != null ? cabeza.basePos.y : 1.3f;
        float rCab = cabeza != null ? MitadAncho(cabeza.t) : 0.24f;
        float respira = Mathf.Sin(t * Mathf.PI * 1.1f);

        // disparo (HU-46): retroceso de la cámara hacia la cara y el dedo que presiona el botón
        float golpe = ImpulsoDisparo;
        float desdeDisparo = Time.time - momentoDisparo;

        // centro de la cámara: delante de la cara, apenas debajo de los ojos
        var centro = new Vector3(0f, yCabeza - 0.05f + respira * 0.006f + golpe * 0.012f, rCab + distanciaCamaraEnManos - golpe * 0.035f);
        centroCamaraLocal = centro;
        float lado = anchoCamaraEnManos * 0.5f + 0.05f;
        p.manoPosD = centro + new Vector3(lado, -0.015f - golpe * 0.03f, -0.01f);
        p.manoPosI = centro + new Vector3(-lado, -0.015f, -0.01f);
        // las manos apuntan hacia adelante y hacia adentro, abrazando los costados de la cámara
        p.manoDirD = new Vector3(-0.6f, 0.3f, 0.75f);
        p.manoDirI = new Vector3(0.6f, 0.3f, 0.75f);

        // cuerpo un poquito hacia atrás (contrapeso) y cabeza asomándose al visor, con un ladeo tierno
        p.cuerpo = new Vector3(0f, -0.01f, -0.015f);
        p.giroCuerpo = Quaternion.AngleAxis(-3f, Vector3.right);
        p.cabeza = new Vector3(0f, -0.01f, 0.02f);
        p.giroCabeza = Quaternion.AngleAxis(5f, Vector3.right) * Quaternion.AngleAxis(4f + respira * 1.5f, Vector3.forward);
        p.abrirOjos = 0.9f;                               // concentrado, encuadrando

        if (desdeDisparo >= 0f && desdeDisparo < 1.4f)
        {
            p.cuerpo += new Vector3(0f, -0.012f * golpe, -0.02f * golpe);
            p.cabeza += new Vector3(0f, 0f, -0.025f * golpe);
            p.giroCabeza = Quaternion.AngleAxis(-6f * golpe, Vector3.right) * p.giroCabeza;
            if (desdeDisparo < 0.16f) p.abrirOjos = Mathf.Lerp(0.9f, 0.05f, golpe);   // parpadea con el destello
            else if (desdeDisparo < 1.2f) p.ojosFelices = true;                       // ¡salió bonita!
        }
        return p;
    }
}

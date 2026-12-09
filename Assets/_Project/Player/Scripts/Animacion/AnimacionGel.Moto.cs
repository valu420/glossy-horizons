// Moto de Dark Aero: pose del personaje de gel al subirse, conducir y bajarse.
// Parte de AnimacionGel, en un archivo aparte. Usa la misma mezcla suave que los emotes y la cámara en manos:
//   - Subir:    salta (se estira, manitos arriba), cae sobre el asiento rebotando y sonríe con los ojos felices
//   - Conducir: sentado y echado hacia adelante, las dos manos en el manubrio, los pies adelante,
//               se inclina hacia donde gira, vibra con la velocidad y entrecierra los ojos con el viento
//   - Bajar:    saltito de lado y aterrizaje de gelatina (lo mueve MotoConducible)
using UnityEngine;

public partial class AnimacionGel
{
    [Header("Moto (Dark Aero)")]
    [Tooltip("Cuánto baja el personaje al sentarse (metros)")]
    public float motoBajarAlSentarse = 0.16f;
    [Tooltip("Qué tan adelante están las manos (manubrio), además del cuerpo")]
    public float motoManubrioAdelante = 0.30f;
    public float motoManubrioAncho = 0.30f;
    public float motoManubrioAltura = -0.02f;
    [Tooltip("Cuánto se inclina hacia adelante al ir rápido (grados)")]
    public float motoInclinacionAdelante = 22f;
    [Tooltip("Cuánto se inclina hacia los lados al girar (grados)")]
    public float motoInclinacionLado = 14f;
    public float motoDuracionSubida = 0.5f;

    bool montandoMoto, motoAterrizo;
    float tMoto, motoVel, motoGiro, motoGiroSuave;

    public bool MontandoMoto => montandoMoto;

    /// <summary>Empieza (true) o termina (false) la pose de moto. Lo llama MotoConducible.</summary>
    public void MontarMoto(bool montar)
    {
        if (montar == montandoMoto) return;
        montandoMoto = montar;
        quieto = 0f;
        if (montar)
        {
            if (EnEmote) CancelarEmote();
            emoteMostrado = -1;
            tMoto = 0f; motoAterrizo = false; motoGiroSuave = 0f;
            if (Durmiendo) Despertar();
            Rebotar(-0.14f);                                   // se estira al saltar
        }
        else Rebotar(-0.12f);                                  // se estira al saltar fuera
    }

    /// <summary>Velocidad (0..1) y giro (-1 izquierda, +1 derecha) de la moto, cada frame mientras se conduce.</summary>
    public void ConducirMoto(float velocidadNormal, float giro)
    {
        motoVel = velocidadNormal; motoGiro = giro; quieto = 0f;
    }

    /// <summary>Aterrizaje de gelatina (al sentarse o al bajar).</summary>
    public void AterrizarMoto() { Rebotar(aplastamientoAlCaer * 0.8f); }

    PoseEmote PoseMoto(float t)
    {
        var p = PoseNeutra();
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        motoGiroSuave = Mathf.Lerp(motoGiroSuave, motoGiro, 1f - Mathf.Exp(-7f * dt));
        float yPanza = (cuerpo != null ? cuerpo.basePos.y : 0.75f) - 0.04f;
        float frente = MitadProfundidadCuerpo();
        float alturaCabeza = cabeza != null && cuerpo != null ? cabeza.basePos.y - cuerpo.basePos.y : 0.5f;

        // --- subida: salta, cae sobre el asiento y rebota ---
        float uS = Mathf.Clamp01(t / Mathf.Max(0.05f, motoDuracionSubida));
        float aire = t < motoDuracionSubida ? Mathf.Sin(uS * Mathf.PI) : 0f;       // 0 -> 1 -> 0 durante el salto
        if (!motoAterrizo && t >= motoDuracionSubida) { motoAterrizo = true; Rebotar(aplastamientoAlCaer); }
        float manosAgarran = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - motoDuracionSubida * 0.55f) / 0.25f));

        // --- conducción ---
        float vibra = Mathf.Sin(Time.time * 38f) * 0.004f * motoVel;               // el motor la hace temblar
        float rebota = Mathf.Sin(Time.time * (3f + 5f * motoVel)) * 0.006f;
        float inclAdelante = Mathf.Lerp(8f, motoInclinacionAdelante, motoVel);
        float inclLado = motoGiroSuave * motoInclinacionLado * Mathf.Lerp(0.5f, 1f, motoVel);

        // cuerpo: sentado (más abajo) y echado hacia adelante, se inclina hacia donde gira
        p.elevar = -motoBajarAlSentarse * (1f - aire);
        p.cuerpo = new Vector3(0f, -0.02f + vibra + rebota, 0.02f + 0.05f * motoVel);
        p.giroCuerpo = Quaternion.AngleAxis(inclAdelante * manosAgarran, Vector3.right) * Quaternion.AngleAxis(-inclLado, Vector3.forward);
        // cabeza: mira hacia adelante, acompaña la curva
        p.cabeza = new Vector3(0f, vibra * 0.5f, Mathf.Sin(inclAdelante * Mathf.Deg2Rad) * alturaCabeza * 0.6f * manosAgarran);
        p.giroCabeza = Quaternion.AngleAxis(-inclAdelante * 0.55f * manosAgarran, Vector3.right) * Quaternion.AngleAxis(-inclLado * 0.4f + motoGiroSuave * 6f, Vector3.forward);

        // manos: arriba al saltar, luego agarran el manubrio (adelante, un poco hacia adentro)
        float yManub = yPanza + motoManubrioAltura;
        float zManub = frente + motoManubrioAdelante + 0.02f * motoVel;
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector3 arriba = new Vector3(0.22f, yPanza + 0.55f, 0.05f);
            Vector3 manub = new Vector3(motoManubrioAncho, yManub + (lado > 0 ? -motoGiroSuave : motoGiroSuave) * 0.015f + vibra, zManub);
            Vector3 pos = Vector3.Lerp(arriba, manub, manosAgarran);
            Vector3 dirArriba = new Vector3(0.12f, 1f, 0f);
            Vector3 dirManub = new Vector3(-0.28f, -0.12f, 1f);
            Mano(ref p, lado, pos, Vector3.Slerp(dirArriba.normalized, dirManub.normalized, manosAgarran));
        }

        // pies: adelante y un poco abiertos (sobre los estribos); al saltar cuelgan
        float pies = Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, uS));
        p.pieI = new Vector3(-0.07f * pies, 0.10f * pies, 0.26f * pies);
        p.pieD = new Vector3(0.07f * pies, 0.10f * pies, 0.26f * pies);

        // gelatina al saltar: se estira arriba, se aplasta al caer
        p.escala = new Vector3(1f - 0.06f * aire, 1f + 0.12f * aire, 1f - 0.06f * aire);
        p.abrirOjos = Mathf.Lerp(1f, 0.72f, motoVel);                              // el viento: ojos entrecerrados
        p.ojosFelices = t < motoDuracionSubida + 0.9f;                             // ¡subió y está feliz!
        return p;
    }
}

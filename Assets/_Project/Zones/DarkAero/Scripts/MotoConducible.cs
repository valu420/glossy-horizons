using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// Moto conducible de Dark Aero. Acercarse y pulsar E para subir/bajar.
    /// W/S acelerar/frenar, A/D girar, Espacio freno de mano.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MotoConducible : MonoBehaviour
    {
        [Header("Conduccion")]
        public float velocidadMaxima = 24f;
        public float aceleracion = 12f;
        public float frenado = 26f;
        public float rozamiento = 5f;
        public float giroMaximo = 85f;
        public float gravedad = -20f;
        public float distanciaSubir = 3.2f;
        public Vector3 posAsiento = new Vector3(0f, 0.38f, -0.42f);   // donde queda sentado el personaje

        [Header("Referencias")]
        public Transform modelo;          // visual (se inclina en las curvas)
        public Transform asiento;
        public Transform jugador;
        public AudioClip clipMotor;
        AudioSource srcMotor, srcRugido, srcEfectos;
        float ultimoDerrape;

        CharacterController cc;
        MonoBehaviour controlJugador;
        CharacterController ccJugador;
        Renderer[] renderersJugador;
        CamaraJugador camara;
        AnimacionGel anim;
        bool animando;                    // saltando para subir o para bajar
        float giroInput;
        [Header("Animacion")]
        public float duracionSubida = 0.5f, duracionBajada = 0.4f, alturaSalto = 0.6f;
        System.Reflection.MethodInfo fijarYaw;
        Transform padreOriginal;
        bool montado;
        float velocidad, velVertical, inclinacion, ultimoCambio;
        GUIStyle estilo;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (clipMotor != null) srcMotor = Fuente(clipMotor, true);
            srcRugido = Fuente(SonidosMoto.Rugido, true);     // bucle grave generado: el cuerpo del motor
            srcEfectos = Fuente(null, false);                 // arranque, apagado y derrape
            // capsula baja: la camara en 3.a persona (SphereCast) no debe empezar dentro de la moto
            cc.height = 1.0f; cc.radius = 0.5f; cc.center = new Vector3(0f, 0.5f, 0f);
            if (jugador == null)
            {
                var go = GameObject.Find("Player_Gel");
                if (go != null) jugador = go.transform;
            }
            if (jugador != null)
            {
                controlJugador = jugador.GetComponent<ControladorJugador>();
                ccJugador = jugador.GetComponent<CharacterController>();
                renderersJugador = jugador.GetComponentsInChildren<Renderer>(true);
                camara = jugador.GetComponent<CamaraJugador>();
                anim = jugador.GetComponent<AnimacionGel>();
                if (camara != null) fijarYaw = typeof(CamaraJugador).GetProperty("Yaw").GetSetMethod(true);
            }
        }

        AudioSource Fuente(AudioClip clip, bool bucle)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip; s.loop = bucle; s.playOnAwake = false;
            s.spatialBlend = 0.8f; s.minDistance = 3f; s.maxDistance = 45f; s.rolloffMode = AudioRolloffMode.Linear;
            s.volume = bucle ? 0f : 0.9f;
            if (bucle && clip != null) s.Play();
            return s;
        }

        void Update()
        {
            var k = Keyboard.current; if (k == null || jugador == null) return;
            bool cerca = !montado && (jugador.position - transform.position).sqrMagnitude < distanciaSubir * distanciaSubir;
            if (k.eKey.wasPressedThisFrame && Time.time - ultimoCambio > 0.3f && !animando)
            {
                if (cerca) Subir(); else if (montado) Bajar();
            }
            if (montado)
            {
                if (!animando) { Conducir(k); if (anim != null) anim.ConducirMoto(Mathf.Clamp01(Mathf.Abs(velocidad) / velocidadMaxima), giroInput); }
                else { velocidad = Mathf.MoveTowards(velocidad, 0f, frenado * Time.deltaTime); Mover(); }
                SeguirConCamara();
            }
            else
            {
                velocidad = Mathf.MoveTowards(velocidad, 0f, frenado * Time.deltaTime);
                Mover();
            }
            Sonar(k);
            // inclinacion en curvas
            if (modelo != null)
                modelo.localRotation = Quaternion.Euler(0, modelo.localEulerAngles.y, Mathf.LerpAngle(modelo.localEulerAngles.z, inclinacion, 6f * Time.deltaTime));
        }

        // motor: en ralentí mientras vas montado, ruge más fuerte y agudo con la velocidad y al acelerar
        void Sonar(Keyboard k)
        {
            float v = Mathf.Clamp01(Mathf.Abs(velocidad) / velocidadMaxima);
            bool acelerando = montado && !animando && (k.wKey.isPressed || k.upArrowKey.isPressed);
            float carga = acelerando ? 1f : 0f;
            float dt = Time.deltaTime;
            // montado se oye casi en 2D (la cámara va detrás); desde fuera es un sonido del mundo
            float espacial = montado ? 0.25f : 0.85f;
            if (srcRugido != null)
            {
                float vol = montado ? 0.28f + 0.32f * v + 0.12f * carga : (Mathf.Abs(velocidad) > 0.5f ? 0.2f * v : 0f);
                srcRugido.volume = Mathf.Lerp(srcRugido.volume, vol, 6f * dt);
                srcRugido.pitch = Mathf.Lerp(srcRugido.pitch, 0.85f + v * 1.6f + carga * 0.15f, 4f * dt);
                srcRugido.spatialBlend = espacial;
            }
            if (srcMotor != null)
            {
                float vol = montado ? 0.12f + 0.3f * v : (Mathf.Abs(velocidad) > 0.5f ? 0.08f * v : 0f);
                srcMotor.volume = Mathf.Lerp(srcMotor.volume, vol, 6f * dt);
                srcMotor.pitch = 0.8f + v * 0.9f;
                srcMotor.spatialBlend = espacial;
            }
            // derrape al frenar fuerte con Espacio (o S a toda velocidad)
            bool frenaFuerte = montado && !animando && (k.spaceKey.isPressed || ((k.sKey.isPressed || k.downArrowKey.isPressed) && velocidad > velocidadMaxima * 0.5f));
            if (frenaFuerte && Mathf.Abs(velocidad) > velocidadMaxima * 0.3f && Time.time - ultimoDerrape > 0.65f)
            {
                ultimoDerrape = Time.time;
                srcEfectos.spatialBlend = espacial;
                srcEfectos.PlayOneShot(SonidosMoto.Derrape, 0.55f);
            }
        }

        void Conducir(Keyboard k)
        {
            float acel = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            float giro = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            giroInput = giro;
            if (acel > 0) velocidad += aceleracion * (1f - Mathf.Clamp01(velocidad / velocidadMaxima)) * Time.deltaTime * 2f;
            else if (acel < 0) velocidad -= (velocidad > 0.2f ? frenado : aceleracion * 0.6f) * Time.deltaTime;
            else velocidad = Mathf.MoveTowards(velocidad, 0f, rozamiento * Time.deltaTime);
            if (k.spaceKey.isPressed) velocidad = Mathf.MoveTowards(velocidad, 0f, frenado * 1.5f * Time.deltaTime);
            velocidad = Mathf.Clamp(velocidad, -velocidadMaxima * 0.3f, velocidadMaxima);
            float factor = Mathf.Clamp01(Mathf.Abs(velocidad) / 6f);
            transform.Rotate(0, giro * giroMaximo * factor * Mathf.Sign(velocidad == 0 ? 1 : velocidad) * Time.deltaTime, 0);
            inclinacion = -giro * 18f * Mathf.Clamp01(Mathf.Abs(velocidad) / velocidadMaxima);
            Mover();
        }

        void SeguirConCamara()
        {
            if (camara == null || fijarYaw == null) return;
            float objetivo = transform.eulerAngles.y;
            float k = Mathf.Clamp01(Mathf.Abs(velocidad) / 4f) * 2.5f * Time.deltaTime;
            fijarYaw.Invoke(camara, new object[] { Mathf.LerpAngle(camara.Yaw, objetivo, k) });
        }

        void Mover()
        {
            if (cc.isGrounded && velVertical < 0) velVertical = -2f;
            velVertical += gravedad * Time.deltaTime;
            cc.Move((transform.forward * velocidad + Vector3.up * velVertical) * Time.deltaTime);
            if (cc.velocity.sqrMagnitude < 0.04f && Mathf.Abs(velocidad) > 1f) velocidad *= 0.5f;   // choque
        }

        void Subir()
        {
            montado = true; ultimoCambio = Time.time;
            if (camara != null && fijarYaw != null) fijarYaw.Invoke(camara, new object[] { transform.eulerAngles.y });
            if (controlJugador != null) controlJugador.enabled = false;
            if (ccJugador != null) ccJugador.enabled = false;
            padreOriginal = jugador.parent;
            if (srcEfectos != null) { srcEfectos.spatialBlend = 0.25f; srcEfectos.PlayOneShot(SonidosMoto.Arranque, 0.9f); }
            if (asiento != null) asiento.localPosition = new Vector3(0f, posAsiento.y, posAsiento.z);
            StartCoroutine(SubirAnimado());
        }

        IEnumerator SubirAnimado()
        {
            animando = true;
            Transform destino = asiento != null ? asiento : transform;
            Vector3 ini = jugador.position; Quaternion rotIni = jugador.rotation;
            if (anim != null) anim.MontarMoto(true);
            for (float t = 0f; t < duracionSubida; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / duracionSubida);
                float e = 1f - (1f - u) * (1f - u);
                jugador.position = Vector3.Lerp(ini, destino.position, e) + Vector3.up * Mathf.Sin(u * Mathf.PI) * alturaSalto;
                jugador.rotation = Quaternion.Slerp(rotIni, destino.rotation, e);
                yield return null;
            }
            jugador.SetParent(destino, false);
            jugador.localPosition = Vector3.zero; jugador.localRotation = Quaternion.identity;
            animando = false;
            if (modelo != null) StartCoroutine(HundirSuspension());
        }

        IEnumerator HundirSuspension()
        {
            Vector3 p0 = modelo.localPosition;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                modelo.localPosition = p0 + Vector3.down * 0.05f * Mathf.Sin(t / 0.35f * Mathf.PI) * (1f - t / 0.35f);
                yield return null;
            }
            modelo.localPosition = p0;
        }

        void Bajar()
        {
            montado = false; ultimoCambio = Time.time;
            if (srcEfectos != null) { srcEfectos.spatialBlend = 0.25f; srcEfectos.PlayOneShot(SonidosMoto.Apagado, 0.7f); }
            StartCoroutine(BajarAnimado());
        }

        IEnumerator BajarAnimado()
        {
            animando = true;
            if (anim != null) anim.MontarMoto(false);
            jugador.SetParent(padreOriginal, true);
            Vector3 ini = jugador.position;
            Vector3 fin = transform.position + transform.right * 1.6f + Vector3.up * 0.3f;
            RaycastHit h;
            if (Physics.Raycast(fin + Vector3.up * 2f, Vector3.down, out h, 6f, ~0, QueryTriggerInteraction.Ignore)) fin = h.point + Vector3.up * 0.1f;
            Quaternion rotIni = jugador.rotation, rotFin = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            for (float t = 0f; t < duracionBajada; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / duracionBajada);
                jugador.position = Vector3.Lerp(ini, fin, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * alturaSalto * 0.7f;
                jugador.rotation = Quaternion.Slerp(rotIni, rotFin, u);
                yield return null;
            }
            jugador.position = fin; jugador.rotation = rotFin;
            if (ccJugador != null) ccJugador.enabled = true;
            if (controlJugador != null) controlJugador.enabled = true;
            if (anim != null) anim.AterrizarMoto();
            animando = false;
        }

        void OnGUI()
        {
            if (jugador == null) return;
            if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.45f, 1f, 0.55f) } };
            bool cerca = !montado && (jugador.position - transform.position).sqrMagnitude < distanciaSubir * distanciaSubir;
            string t = null;
            if (cerca) t = "E  -  subir a la moto";
            else if (montado) t = $"{Mathf.RoundToInt(Mathf.Abs(velocidad) * 3.6f)} km/h     W/S acelerar  A/D girar  Espacio freno  E bajar";
            if (t != null) GUI.Label(new Rect(0, Screen.height - 90, Screen.width, 40), t, estilo);
        }
    }
}

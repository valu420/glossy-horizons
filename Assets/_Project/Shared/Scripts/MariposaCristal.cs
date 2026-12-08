// Mariposa del mariposario: vuela sola dentro de un área (alrededor de "centro"), aleteando, y se posa.
//   - Volar: ruta suave con ruido (Perlin); cambia de rumbo poco a poco, sube y baja y a veces planea.
//   - Se posa en las flores (FlorPosadero): llega despacio, cierra las alas hacia arriba y las abre y cierra con
//     calma unos segundos; después sigue volando. Una mariposa por flor.
//   - Si el jugador se queda quieto un rato cerca, algunas (hasta 3) vienen a posarse en su cabeza y sus hombros
//     y lo acompañan; en cuanto camina, salen volando.
//   - "posada" (fija): no se mueve nunca, solo abre y cierra las alas (emblema de la entrada, visor de la
//     Mariposapedia).
// La arma LookFrutiger.Mariposario (editor) con sus alas en las bisagras "Bisagra_I" / "Bisagra_D".
using UnityEngine;

public class MariposaCristal : MonoBehaviour
{
    public Transform bisagraIzquierda, bisagraDerecha;
    public Vector3 centro;                      // centro del área (en el mundo)
    public float radio = 15f;
    public Vector2 altura = new Vector2(1.2f, 5.5f);   // sobre centro.y
    public float velocidad = 1.6f;
    public float aleteo = 9f;                   // aleteos por segundo
    public float amplitudAleteo = 65f;          // grados
    [Header("Especie (para el minijuego)")]
    public string especie = "Cristal";
    public Color color = Color.white;               // color de la especie (también el de su estela)
    [Tooltip("Posada (como en el emblema de la entrada): no vuela, solo abre y cierra las alas despacio.")]
    public bool posada;
    [Tooltip("Posada: ángulo de las alas cuando están más abiertas (0 = planas).")]
    public float alaMinima = 4f;
    [Header("Posarse")]
    public float distanciaBusqueda = 9f;        // flores (o jugador) a esta distancia
    [Range(0f, 1f)] public float ganasDePosarse = 0.4f;

    enum Estado { Volar, Acercarse, Posada, Huir }
    Estado estado = Estado.Volar;

    float semilla, fase, planeando, proximaBusqueda, finEstado, yawPosada;
    Vector3 velocidadActual;
    FlorPosadero flor;            // flor destino / donde está posada
    int asiento = -1;             // asiento en el jugador (0 cabeza, 1-2 hombros)

    // ---- jugador (compartido por todas las mariposas)
    static Transform jugador;
    static Vector3 ultimaPos;
    static float quieto;
    static int cuadroJugador = -1;
    static bool jugadorSeMovio;
    static readonly MariposaCristal[] asientos = new MariposaCristal[3];
    static Vector3[] puntosJugador;   // locales al jugador

    void Start()
    {
        semilla = Random.value * 1000f;
        fase = Random.value * 10f;
        velocidad *= Random.Range(0.8f, 1.25f);
        aleteo *= Random.Range(0.85f, 1.15f);
        proximaBusqueda = Time.time + Random.Range(2f, 8f);
    }

    void OnDisable() => Liberar();

    // ------------------------------------------------------------------ jugador
    static void ActualizarJugador()
    {
        if (cuadroJugador == Time.frameCount) return;
        cuadroJugador = Time.frameCount;
        jugadorSeMovio = false;
        if (jugador == null)
        {
            var c = FindAnyObjectByType<ControladorJugador>();
            if (c == null) return;
            jugador = c.transform; ultimaPos = jugador.position; puntosJugador = null;
        }
        if (puntosJugador == null)
        {
            // cabeza y hombros, según el tamaño real del personaje
            var rs = jugador.GetComponentsInChildren<Renderer>();
            float alto = 1.6f;
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); alto = Mathf.Max(0.5f, b.max.y - jugador.position.y); }
            puntosJugador = new[]
            {
                jugador.InverseTransformPoint(jugador.position + Vector3.up * (alto + 0.02f)),
                jugador.InverseTransformPoint(jugador.position + jugador.up * (alto * 0.66f) - jugador.right * (alto * 0.27f)),
                jugador.InverseTransformPoint(jugador.position + jugador.up * (alto * 0.66f) + jugador.right * (alto * 0.27f)),
            };
        }
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        float rapidez = new Vector2(jugador.position.x - ultimaPos.x, jugador.position.z - ultimaPos.z).magnitude / dt;
        ultimaPos = jugador.position;
        if (rapidez < 0.15f) quieto += dt;
        else { quieto = 0f; jugadorSeMovio = rapidez > 0.5f; }
    }

    Vector3 PuntoDestino()
    {
        if (asiento >= 0 && jugador != null) return jugador.TransformPoint(puntosJugador[asiento]);
        if (flor != null) return flor.transform.position;
        return transform.position;
    }

    void Liberar()
    {
        if (flor != null && flor.ocupante == this) flor.ocupante = null;
        flor = null;
        if (asiento >= 0 && asientos[asiento] == this) asientos[asiento] = null;
        asiento = -1;
    }

    bool BuscarDondePosarse()
    {
        var pos = transform.position;
        // el jugador quieto atrae a algunas
        if (jugador != null && quieto > 2.5f && (jugador.position - pos).sqrMagnitude < distanciaBusqueda * distanciaBusqueda
            && (jugador.position - centro).sqrMagnitude < (radio + 6f) * (radio + 6f) && Random.value < 0.6f)
        {
            for (int i = 0; i < asientos.Length; i++)
                if (asientos[i] == null) { asientos[i] = this; asiento = i; return true; }
        }
        if (Random.value > ganasDePosarse) return false;
        // una flor libre cerca (la más cercana de unas cuantas al azar)
        var todas = FlorPosadero.Todos;
        if (todas.Count == 0) return false;
        FlorPosadero mejor = null; float mejorD = distanciaBusqueda * distanciaBusqueda;
        for (int k = 0; k < 8; k++)
        {
            var f = todas[Random.Range(0, todas.Count)];
            if (f == null || f.ocupante != null) continue;
            float d = (f.transform.position - pos).sqrMagnitude;
            if (d < mejorD) { mejorD = d; mejor = f; }
        }
        if (mejor == null) return false;
        flor = mejor; flor.ocupante = this;
        return true;
    }

    // ------------------------------------------------------------------ ciclo
    void Update()
    {
        float dt = Time.deltaTime, t = Time.time;
        if (posada)
        {
            // abre y cierra las alas con calma, con una pausa con las alas abiertas
            float s = Mathf.Sin((t + fase) * aleteo * Mathf.PI * 2f);
            float abiertas = Mathf.SmoothStep(0f, 1f, s * 0.5f + 0.5f);
            Alas(alaMinima + abiertas * amplitudAleteo);
            return;
        }
        ActualizarJugador();

        switch (estado)
        {
            case Estado.Volar:
                Volar(dt, t);
                if (t >= proximaBusqueda)
                {
                    proximaBusqueda = t + Random.Range(3f, 7f);
                    if (BuscarDondePosarse()) { estado = Estado.Acercarse; finEstado = t + 14f; }
                }
                break;

            case Estado.Acercarse:
            {
                if ((asiento < 0 && flor == null) || t > finEstado || (asiento >= 0 && jugadorSeMovio)) { Despegar(t); break; }
                var destino = PuntoDestino();
                var dir = destino - transform.position;
                float d = dir.magnitude;
                float v = velocidad * Mathf.Clamp(d, 0.35f, 1.3f);
                velocidadActual = Vector3.Lerp(velocidadActual, dir / Mathf.Max(d, 1e-4f) * v, 1f - Mathf.Exp(-4f * dt));
                transform.position += velocidadActual * dt;
                Mirar(velocidadActual, dt);
                Alas((Mathf.Sin((t + fase) * aleteo * Mathf.PI * 2f) * 0.5f + 0.5f) * amplitudAleteo + 5f);
                if (d < 0.07f)
                {
                    estado = Estado.Posada;
                    finEstado = t + (asiento >= 0 ? Random.Range(15f, 30f) : Random.Range(5f, 12f));
                    yawPosada = Random.Range(0f, 360f);
                    velocidadActual = Vector3.zero;
                }
                break;
            }

            case Estado.Posada:
            {
                if ((asiento < 0 && flor == null) || t > finEstado) { Despegar(t); break; }
                if (asiento >= 0 && jugadorSeMovio) { Huir(t); break; }
                transform.position = PuntoDestino();
                float yawBase = asiento >= 0 && jugador != null ? jugador.eulerAngles.y : 0f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-8f, yawBase + yawPosada, 0f), 1f - Mathf.Exp(-6f * dt));
                // alas casi cerradas hacia arriba, que se abren y cierran despacio
                Alas(58f + Mathf.Sin((t + fase) * 1.4f) * 24f);
                break;
            }

            case Estado.Huir:
                velocidadActual = Vector3.Lerp(velocidadActual, (velocidadActual.normalized + Vector3.up * 0.8f).normalized * velocidad * 1.6f, 1f - Mathf.Exp(-3f * dt));
                transform.position += velocidadActual * dt;
                Mirar(velocidadActual, dt);
                Alas((Mathf.Sin((t + fase) * aleteo * 1.4f * Mathf.PI * 2f) * 0.5f + 0.5f) * amplitudAleteo + 5f);
                if (t > finEstado) estado = Estado.Volar;
                break;
        }
    }

    void Despegar(float t)
    {
        Liberar();
        estado = Estado.Volar;
        proximaBusqueda = t + Random.Range(6f, 14f);
        velocidadActual = Vector3.up * velocidad * 0.8f + transform.forward * velocidad * 0.4f;
    }

    void Huir(float t)
    {
        // sale volando lejos del jugador
        var lejos = jugador != null ? transform.position - jugador.position : transform.forward;
        lejos.y = 0f;
        Liberar();
        estado = Estado.Huir; finEstado = t + 1.6f;
        proximaBusqueda = t + Random.Range(8f, 15f);
        velocidadActual = (lejos.normalized + Vector3.up) * velocidad * 1.5f;
    }

    void Volar(float dt, float t)
    {
        // rumbo con ruido suave + atracción hacia adentro si se aleja del centro o de la franja de alturas
        float ang = (Mathf.PerlinNoise(semilla, t * 0.18f) - 0.5f) * 720f * Mathf.Deg2Rad;
        var deseado = new Vector3(Mathf.Cos(ang), (Mathf.PerlinNoise(semilla + 50f, t * 0.35f) - 0.5f) * 0.9f, Mathf.Sin(ang));
        var rel = transform.position - centro;
        var plano = new Vector3(rel.x, 0f, rel.z);
        if (plano.magnitude > radio * 0.8f) deseado += -plano.normalized * (plano.magnitude - radio * 0.8f) * 0.6f;
        float y = rel.y;
        if (y < altura.x) deseado.y += (altura.x - y) * 1.5f;
        if (y > altura.y) deseado.y -= (y - altura.y) * 1.5f;

        // a veces planea un momento
        if (planeando <= 0f && Random.value < dt * 0.15f) planeando = Random.Range(0.6f, 1.4f);
        planeando -= dt;
        bool planea = planeando > 0f;

        velocidadActual = Vector3.Lerp(velocidadActual, deseado.normalized * velocidad * (planea ? 0.8f : 1f), 1f - Mathf.Exp(-2.5f * dt));
        // pequeño rebote al aletear (las mariposas suben a saltitos)
        float rebote = planea ? -0.15f : Mathf.Sin((t + fase) * aleteo * Mathf.PI * 2f) * 0.35f;
        transform.position += (velocidadActual + Vector3.up * rebote) * dt;
        Mirar(velocidadActual, dt);

        // aleteo: las alas suben y bajan sobre su bisagra (eje = largo del cuerpo)
        Alas(planea ? 18f : (Mathf.Sin((t + fase) * aleteo * Mathf.PI * 2f) * 0.5f + 0.5f) * amplitudAleteo + 5f);
    }

    void Mirar(Vector3 vel, float dt)
    {
        var horizontal = new Vector3(vel.x, 0f, vel.z);
        if (horizontal.sqrMagnitude < 0.01f) return;
        var mirar = Quaternion.LookRotation(horizontal.normalized, Vector3.up);
        float inclinacion = Mathf.Clamp(-vel.y * 12f, -20f, 20f);
        transform.rotation = Quaternion.Slerp(transform.rotation, mirar * Quaternion.Euler(inclinacion, 0f, 0f), 1f - Mathf.Exp(-4f * dt));
    }

    void Alas(float a)
    {
        if (bisagraIzquierda != null) bisagraIzquierda.localRotation = Quaternion.Euler(0f, 0f, -a);
        if (bisagraDerecha != null) bisagraDerecha.localRotation = Quaternion.Euler(0f, 0f, a);
    }
}

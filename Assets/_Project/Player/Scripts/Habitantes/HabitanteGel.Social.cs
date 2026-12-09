// Vida social entre habitantes (estados Conversar, DeLaMano y Perseguir de la máquina de estados de HU-39).
//   HU-42 Conversar  -> dos o tres habitantes libres que se cruzan a veces se detienen frente a frente y conversan
//                       5-10 s: burbujas con íconos (sin texto) y gestos con emotes (Pensar, Aplaudir, Amor...).
//                       Si el jugador los saluda, quien lo ve lo interrumpe para devolverle el saludo (HU-40).
//                       Después, esos mismos no vuelven a conversar entre ellos durante un rato.
//   HU-43 DeLaMano   -> algunas conversaciones de dos terminan tomados de la mano: caminan lado a lado, a la misma
//                       velocidad, hasta un punto de interés. Se sueltan al llegar o si el camino es muy estrecho.
//   HU-44 Perseguir  -> de vez en cuando uno "toca" a otro, que sale corriendo mientras el primero lo persigue
//                       (carrera ninja). Si lo alcanza, se alegran y cambian de papel. Termina a los 20-40 s o si se
//                       alejan demasiado. Solo en zonas abiertas (ni en el lobby ni junto a los kioscos).
// Todo se configura desde el Inspector del prefab Habitante_Gel.
// Cada actividad la comparten sus participantes y se actualiza una sola vez por frame (la del primero que llegue).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public partial class HabitanteGel
{
    const int Aplaudir = 2, Pensar = 3;

    [Header("Encuentros (HU-42 / 43 / 44)")]
    public float radioEncuentro = 4.5f;                         // a esta distancia "se cruzan"
    public float intervaloEncuentros = 1.5f;                    // cada cuánto mira si hay alguien cerca
    public float descansoSocial = 15f;                          // tras una actividad, un rato sin otra

    [Header("Conversar (HU-42)")]
    [Range(0f, 1f)] public float probabilidadConversar = 0.18f; // por cada vez que se cruza con alguien
    public Vector2 duracionConversacion = new Vector2(5f, 10f);
    public float esperaMismosVecinos = 90f;                     // CA4: no repiten conversación entre ellos
    public float distanciaConversacion = 0.8f;                  // del centro del grupo a cada uno

    [Header("De la mano (HU-43)")]
    [Range(0f, 1f)] public float probabilidadDeLaMano = 0.35f; // al terminar una conversación de dos
    public float separacionDeLaMano = 0.72f;
    public float duracionMaximaDeLaMano = 45f;

    [Header("Perseguir (HU-44)")]
    [Range(0f, 1f)] public float probabilidadPerseguir = 0.05f;
    public Vector2 duracionJuego = new Vector2(20f, 40f);
    public float distanciaMaximaJuego = 22f;
    public float distanciaAlcanzar = 1.1f;

    class Actividad
    {
        public EstadoHabitante tipo;
        public readonly List<HabitanteGel> miembros = new List<HabitanteGel>();
        public HabitanteGel lider;              // DeLaMano: el que guía. Perseguir: el que persigue.
        public Vector3 centro;
        public float fin, siguienteGesto, siguienteRumbo, pausaHasta, esperaPerseguidor, estrecho;
        public int ultimoFrame = -1;
        public bool terminada;
    }

    static readonly List<HabitanteGel> todos = new List<HabitanteGel>();
    static readonly List<HabitanteGel> cercanos = new List<HabitanteGel>();

    Actividad actividad;
    float siguienteEncuentro, libreDesde;
    readonly Dictionary<HabitanteGel, float> ultimaCharlaCon = new Dictionary<HabitanteGel, float>();

    // lo mueve su compañero (HU-43): HabitanteGel.Update usa esta velocidad para la animación
    Vector3 velocidadManual;
    int velocidadManualFrame = -1;

    // ajustes del agente que se cambian mientras va de la mano
    bool agenteAjustado;
    float radioAgente;
    ObstacleAvoidanceType evitarAgente;

    void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }

    void OnDisable()
    {
        todos.Remove(this);
        if (actividad != null) Terminar(actividad, Time.time);
    }

    bool AgenteListo => agente != null && agente.enabled && agente.isOnNavMesh;

    bool Libre => actividad == null && AgenteListo && Time.time >= libreDesde && empujando <= 0f && emotePendiente < 0
                  && (estado == EstadoHabitante.Pasear || estado == EstadoHabitante.Detenido);

    // ================================================================== bucle
    void ActualizarSocial(float t)
    {
        if (actividad != null)
        {
            var a = actividad;
            if (a.ultimoFrame == Time.frameCount) return;
            a.ultimoFrame = Time.frameCount;
            switch (a.tipo)
            {
                case EstadoHabitante.Conversar: ActualizarConversacion(a, t); break;
                case EstadoHabitante.DeLaMano: ActualizarDeLaMano(a, t); break;
                case EstadoHabitante.Perseguir: ActualizarPersecucion(a, t); break;
            }
            return;
        }

        if (t < siguienteEncuentro) return;
        siguienteEncuentro = t + intervaloEncuentros * Random.Range(0.7f, 1.3f);
        if (!Libre) return;

        cercanos.Clear();
        foreach (var o in todos)
            if (o != this && o.Libre && (o.transform.position - transform.position).sqrMagnitude < radioEncuentro * radioEncuentro && SeVen(o))
                cercanos.Add(o);
        if (cercanos.Count == 0) return;

        // HU-44: jugar a perseguirse (de a dos, en zona abierta)
        var otro = cercanos[Random.Range(0, cercanos.Count)];
        var nav = NavegacionIsla.Instancia;
        if (Random.value < probabilidadPerseguir && nav != null && nav.ZonaAbierta(transform.position) && nav.ZonaAbierta(otro.transform.position))
        {
            EmpezarPersecucion(this, otro, t);
            return;
        }

        // HU-42: conversar (dos o tres, que no hayan conversado entre ellos hace poco)
        if (Random.value >= probabilidadConversar) return;
        var grupo = new List<HabitanteGel> { this };
        foreach (var o in cercanos)
        {
            if (grupo.Count >= 3) break;
            bool reciente = false;
            foreach (var g in grupo) if (g.ConversoHacePoco(o, t)) { reciente = true; break; }
            if (!reciente && (grupo.Count < 2 || Random.value < 0.5f)) grupo.Add(o);
        }
        if (grupo.Count >= 2) EmpezarConversacion(grupo, t);
    }

    bool ConversoHacePoco(HabitanteGel o, float t) => ultimaCharlaCon.TryGetValue(o, out var cuando) && t - cuando < esperaMismosVecinos;

    bool SeVen(HabitanteGel o)
    {
        var ojos = transform.position + Vector3.up * 1.3f;
        var otros = o.transform.position + Vector3.up * 1.3f;
        if (!Physics.Linecast(ojos, otros, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        return hit.collider.transform.IsChildOf(o.transform) || hit.collider.transform.IsChildOf(transform);
    }

    // ================================================================== común
    void Unirse(Actividad a, EstadoHabitante e)
    {
        actividad = a;
        estado = e;
        Corriendo = false;
        if (!a.miembros.Contains(this)) a.miembros.Add(this);
    }

    /// <summary>Saca a este habitante de su actividad y lo deja libre (tras un descanso).</summary>
    void Salir(float t)
    {
        actividad = null;
        Corriendo = false;
        RestaurarAgente();
        if (animacion != null) { animacion.SoltarMano(); animacion.OcultarBurbujaDialogo(); }
        if (estado == EstadoHabitante.Conversar || estado == EstadoHabitante.DeLaMano || estado == EstadoHabitante.Perseguir)
            Detener(Random.Range(0.8f, 2.5f));
        libreDesde = t + descansoSocial * Random.Range(0.8f, 1.3f);
    }

    static void Terminar(Actividad a, float t)
    {
        if (a.terminada) return;
        a.terminada = true;
        foreach (var h in a.miembros.ToArray())
            if (h != null && h.actividad == a) h.Salir(t);
        a.miembros.Clear();
    }

    /// <summary>Quita a los que dejaron la actividad (los saludó el jugador, los empujó...). Devuelve cuántos quedan.</summary>
    static int Depurar(Actividad a, float t)
    {
        for (int i = a.miembros.Count - 1; i >= 0; i--)
        {
            var h = a.miembros[i];
            if (h != null && h.actividad == a && h.estado == a.tipo && h.AgenteListo) continue;
            a.miembros.RemoveAt(i);
            if (h != null && h.actividad == a) h.Salir(t);
        }
        return a.miembros.Count;
    }

    void Mirar(Vector3 punto, float rapidez)
    {
        var dir = punto - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude > 0.0004f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), rapidez * Time.deltaTime);
    }

    void Parar()
    {
        if (!AgenteListo) return;
        agente.isStopped = true;
        agente.ResetPath();
        agente.velocity = Vector3.zero;
    }

    /// <summary>Hace un emote estando quieto (los emotes se cortan si se mueve).</summary>
    void Gesto(int emote)
    {
        if (animacion == null || !animacion.enabled) return;
        VelocidadHorizontal = Vector3.zero;
        animacion.HacerEmote(emote);
    }

    void Burbuja(Texture2D icono, float segundos)
    {
        if (animacion != null && animacion.enabled) animacion.MostrarBurbujaDialogo(icono, segundos);
    }

    // ================================================================== HU-42 Conversar
    static void EmpezarConversacion(List<HabitanteGel> grupo, float t)
    {
        var a = new Actividad
        {
            tipo = EstadoHabitante.Conversar,
            fin = t + Random.Range(grupo[0].duracionConversacion.x, grupo[0].duracionConversacion.y),
            siguienteGesto = t + Random.Range(0.8f, 1.5f)
        };
        foreach (var h in grupo) a.centro += h.transform.position;
        a.centro /= grupo.Count;

        for (int i = 0; i < grupo.Count; i++)
        {
            var h = grupo[i];
            h.Unirse(a, EstadoHabitante.Conversar);
            // cada uno va a un lugar alrededor del centro, frente a frente
            var dir = h.transform.position - a.centro; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Quaternion.Euler(0f, 360f * i / grupo.Count, 0f) * Vector3.forward;
            var lugar = a.centro + dir.normalized * h.distanciaConversacion;
            if (NavMesh.SamplePosition(lugar, out var hit, 1f, NavMesh.AllAreas)) lugar = hit.position;
            h.agente.speed = h.miVelocidad;
            h.agente.isStopped = false;
            h.agente.SetDestination(lugar);
        }
    }

    static void ActualizarConversacion(Actividad a, float t)
    {
        if (Depurar(a, t) < 2 || t >= a.fin) { TerminarConversacion(a, t); return; }

        foreach (var h in a.miembros)
        {
            var ag = h.agente;
            if (ag.hasPath && !ag.pathPending && ag.remainingDistance <= 0.15f) h.Parar();   // llegó a su lugar
            // de a dos se miran entre ellos; de a tres, al centro del grupo
            var objetivo = a.miembros.Count == 2 ? a.miembros[a.miembros[0] == h ? 1 : 0].transform.position : a.centro;
            if (!ag.hasPath || ag.isStopped) h.Mirar(objetivo, 6f);
        }

        // gestos: uno a la vez, con burbuja de ícono y emote
        if (t < a.siguienteGesto) return;
        a.siguienteGesto = t + Random.Range(1.3f, 2.4f);
        var quien = a.miembros[Random.Range(0, a.miembros.Count)];
        if (quien.agente.hasPath && !quien.agente.isStopped) return;     // todavía está llegando
        var anim = quien.animacion;
        if (anim == null) return;
        switch (Random.Range(0, 5))
        {
            case 0: quien.Burbuja(anim.texturaPregunta, 2f); quien.Gesto(Pensar); break;
            case 1: quien.Burbuja(anim.texturaNota, 1.8f); quien.Gesto(Aplaudir); break;
            case 2: quien.Burbuja(anim.texturaCorazon, 1.8f); quien.Gesto(Amor); break;
            case 3: quien.Burbuja(anim.texturaOndas, 1.6f); quien.Gesto(Saludar); break;
            default: quien.Burbuja(Random.value < 0.5f ? anim.texturaNota : anim.texturaCorazon, 1.6f); break;   // solo habla
        }
    }

    static void TerminarConversacion(Actividad a, float t)
    {
        // CA4: los que conversaron no lo repiten entre ellos durante un rato
        foreach (var x in a.miembros)
            foreach (var y in a.miembros)
                if (x != y) x.ultimaCharlaCon[y] = t;

        // HU-43: a veces una conversación de dos termina tomados de la mano
        if (!a.terminada && a.miembros.Count == 2 && Random.value < a.miembros[0].probabilidadDeLaMano)
        {
            var x = a.miembros[0]; var y = a.miembros[1];
            a.terminada = true;
            x.actividad = y.actividad = null;
            if (EmpezarDeLaMano(x, y, t)) return;
            x.Salir(t); y.Salir(t);
            return;
        }
        Terminar(a, t);
    }

    // ================================================================== HU-43 De la mano
    static bool EmpezarDeLaMano(HabitanteGel x, HabitanteGel y, float t)
    {
        var nav = NavegacionIsla.Instancia;
        var medio = (x.transform.position + y.transform.position) * 0.5f;
        if (nav == null || !x.AgenteListo || !y.AgenteListo || !nav.DestinoAleatorio(medio, out var destino)) return false;

        // el que queda a la izquierda (mirando hacia el destino) guía y le da la mano derecha al otro
        var adelante = destino - medio; adelante.y = 0f;
        var derecha = Vector3.Cross(Vector3.up, adelante.normalized);
        bool xIzquierda = Vector3.Dot(x.transform.position - medio, derecha) <= 0f;
        var lider = xIzquierda ? x : y;
        var acompanante = xIzquierda ? y : x;

        var a = new Actividad { tipo = EstadoHabitante.DeLaMano, lider = lider, fin = t + lider.duracionMaximaDeLaMano };
        lider.Unirse(a, EstadoHabitante.DeLaMano);
        acompanante.Unirse(a, EstadoHabitante.DeLaMano);

        // los dos a la misma velocidad: la del más lento
        lider.agente.speed = Mathf.Min(lider.miVelocidad, acompanante.miVelocidad);
        lider.agente.isStopped = false;
        lider.agente.SetDestination(destino);
        // el acompañante no navega solo: lo lleva el que guía (y los demás no lo esquivan por separado)
        acompanante.AjustarAgente(0.05f, ObstacleAvoidanceType.NoObstacleAvoidance);
        acompanante.Parar();
        return true;
    }

    void AjustarAgente(float radio, ObstacleAvoidanceType evitar)
    {
        if (!agenteAjustado) { radioAgente = agente.radius; evitarAgente = agente.obstacleAvoidanceType; agenteAjustado = true; }
        agente.radius = radio;
        agente.obstacleAvoidanceType = evitar;
    }

    void RestaurarAgente()
    {
        if (!agenteAjustado || agente == null) return;
        agente.radius = radioAgente;
        agente.obstacleAvoidanceType = evitarAgente;
        agenteAjustado = false;
    }

    static void ActualizarDeLaMano(Actividad a, float t)
    {
        if (Depurar(a, t) < 2 || t >= a.fin) { Terminar(a, t); return; }
        var lider = a.lider;
        var acomp = a.miembros[a.miembros[0] == lider ? 1 : 0];
        var ag = lider.agente;

        // CA3: se sueltan al llegar
        if (!ag.pathPending && (!ag.hasPath || ag.remainingDistance <= ag.stoppingDistance + 0.2f)) { Terminar(a, t); return; }

        // lugar del acompañante: al lado derecho del que guía
        var vel = ag.velocity; vel.y = 0f;
        var adelante = vel.sqrMagnitude > 0.04f ? vel.normalized : lider.transform.forward;
        var derecha = Vector3.Cross(Vector3.up, adelante);
        var lugar = lider.transform.position + derecha * lider.separacionDeLaMano;

        // CA3: camino muy estrecho (no cabe uno al lado del otro) -> se sueltan
        if (NavMesh.Raycast(lider.transform.position, lugar, out _, NavMesh.AllAreas)) a.estrecho += Time.deltaTime;
        else a.estrecho = 0f;
        if (a.estrecho > 0.5f) { Terminar(a, t); return; }

        // el acompañante va a su lugar y sigue el paso del que guía (CA2: lado a lado, misma velocidad)
        var falta = lugar - acomp.transform.position; falta.y = 0f;
        var mover = Vector3.ClampMagnitude(vel + falta * 4f, ag.speed * 1.8f + 0.5f);
        acomp.agente.Move(mover * Time.deltaTime);
        acomp.velocidadManual = mover;
        acomp.velocidadManualFrame = Time.frameCount;
        acomp.Mirar(acomp.transform.position + (mover.sqrMagnitude > 0.04f ? mover : adelante), 8f);

        // CA1: las manos flotantes se acercan y quedan unidas (cuando ya van lado a lado)
        if (falta.magnitude < 0.35f)
        {
            var punto = (lider.transform.position + acomp.transform.position) * 0.5f + adelante * 0.12f;
            if (lider.animacion != null) lider.animacion.TomarDeLaMano(+1, punto);
            if (acomp.animacion != null) acomp.animacion.TomarDeLaMano(-1, punto);
        }
        else
        {
            if (lider.animacion != null) lider.animacion.SoltarMano();
            if (acomp.animacion != null) acomp.animacion.SoltarMano();
        }
    }

    // ================================================================== HU-44 Perseguir
    static void EmpezarPersecucion(HabitanteGel quienToca, HabitanteGel tocado, float t)
    {
        var a = new Actividad
        {
            tipo = EstadoHabitante.Perseguir,
            lider = quienToca,
            fin = t + Random.Range(quienToca.duracionJuego.x, quienToca.duracionJuego.y),
            esperaPerseguidor = t + 0.8f              // le da ventaja al que sale corriendo
        };
        quienToca.Unirse(a, EstadoHabitante.Perseguir);
        tocado.Unirse(a, EstadoHabitante.Perseguir);
        // "¡te toqué!": el tocado se sorprende y sale corriendo
        if (tocado.animacion != null) tocado.Burbuja(tocado.animacion.texturaExclamacion, 1f);
        quienToca.Parar();
        quienToca.Mirar(tocado.transform.position, 20f);
    }

    static void ActualizarPersecucion(Actividad a, float t)
    {
        if (Depurar(a, t) < 2 || t >= a.fin) { Terminar(a, t); return; }
        var persigue = a.lider;
        var huye = a.miembros[a.miembros[0] == persigue ? 1 : 0];
        var dist = huye.transform.position - persigue.transform.position; dist.y = 0f;

        // CA2: termina si se alejan demasiado
        if (dist.magnitude > persigue.distanciaMaximaJuego) { Terminar(a, t); return; }

        // pausa de alegría tras alcanzarse
        if (t < a.pausaHasta)
        {
            persigue.Mirar(huye.transform.position, 8f);
            huye.Mirar(persigue.transform.position, 8f);
            return;
        }

        // CA1 / CA2: lo alcanzó -> se alegran (CA4) y cambian de papel
        if (t >= a.esperaPerseguidor && dist.magnitude < persigue.distanciaAlcanzar)
        {
            foreach (var h in a.miembros)
            {
                h.Parar();
                h.Corriendo = false;
                h.Gesto(Aplaudir);
                if (h.animacion != null) h.Burbuja(Random.value < 0.5f ? h.animacion.texturaCorazon : h.animacion.texturaNota, 1.5f);
            }
            a.pausaHasta = t + 1.6f;
            a.lider = huye;                               // ahora persigue el que huía
            a.esperaPerseguidor = a.pausaHasta + 0.8f;
            a.siguienteRumbo = 0f;
            return;
        }

        // el que huye: corre alejándose, por zonas abiertas
        huye.Corriendo = true;
        huye.agente.speed = huye.velocidadCorrer * 0.9f;
        huye.agente.isStopped = false;
        if (t >= a.siguienteRumbo || (!huye.agente.pathPending && huye.agente.remainingDistance < 1.5f))
        {
            a.siguienteRumbo = t + 0.8f;
            if (huye.DestinoHuida(persigue.transform.position, out var d)) huye.agente.SetDestination(d);
        }

        // el que persigue: espera un momento y sale tras él con la carrera ninja
        if (t < a.esperaPerseguidor) { persigue.Mirar(huye.transform.position, 10f); return; }
        persigue.Corriendo = true;
        persigue.agente.speed = persigue.velocidadCorrer;
        persigue.agente.isStopped = false;
        persigue.agente.SetDestination(huye.transform.position);
    }

    bool DestinoHuida(Vector3 perseguidor, out Vector3 destino)
    {
        var nav = NavegacionIsla.Instancia;
        var lejos = transform.position - perseguidor; lejos.y = 0f;
        if (lejos.sqrMagnitude < 0.01f) lejos = transform.forward;
        lejos.Normalize();
        for (int i = 0; i < 10; i++)
        {
            float abrir = 50f + i * 15f;                       // si no hay salida, prueba ángulos más abiertos
            var dir = Quaternion.Euler(0f, Random.Range(-abrir, abrir), 0f) * lejos;
            var p = transform.position + dir * Random.Range(5f, 9f);
            if (!NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) continue;
            if (nav != null && (Mathf.Abs(hit.position.y - nav.alturaSuelo) > 0.6f || !nav.ZonaAbierta(hit.position))) continue;
            destino = hit.position;
            return true;
        }
        destino = transform.position;
        return false;
    }
}

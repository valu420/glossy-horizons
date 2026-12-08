// Gota de agua que flota por el aire del mariposario (como en gravedad cero).
//   - Deriva despacio con una ruta suave (ruido), sin salir de la cúpula (media esfera de "radioCupula").
//   - Se estira y encoge como líquido (más larga hacia donde va) y gira lento.
//   - Las ondas de la superficie las hace el shader Glossy/AguaFlotante.
// La arma LookFrutiger.Mariposario (editor). Va en EscenografiaEstatica.Moviles (no se marca estática).
using UnityEngine;

public class AguaFlotante : MonoBehaviour
{
    public Vector3 centro;                 // centro del piso de la cúpula (mundo)
    public float radioCupula = 19f;        // no se acerca más que esto al vidrio
    public float alturaMinima = 2.5f;
    public float velocidad = 0.35f;
    public float estirar = 0.12f;          // cuánto se deforma al moverse / respirar

    Vector3 escalaBase, vel;
    float semilla, fase;
    Quaternion giro;

    void Start()
    {
        escalaBase = transform.localScale;
        semilla = Random.value * 500f;
        fase = Random.value * 10f;
        velocidad *= Random.Range(0.75f, 1.3f);
        giro = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(-25f, 25f), Random.Range(-12f, 12f));
    }

    void Update()
    {
        float dt = Time.deltaTime, t = Time.time;
        var deseado = new Vector3(Mathf.PerlinNoise(semilla, t * 0.07f) - 0.5f,
                                  (Mathf.PerlinNoise(semilla + 21f, t * 0.09f) - 0.5f) * 0.6f,
                                  Mathf.PerlinNoise(semilla + 47f, t * 0.07f) - 0.5f) * 2f;
        var rel = transform.position - centro;
        float limite = radioCupula - transform.lossyScale.x;
        if (rel.magnitude > limite) deseado -= rel.normalized * (rel.magnitude - limite) * 1.5f;
        if (rel.y < alturaMinima) deseado.y += (alturaMinima - rel.y) * 1.5f;
        vel = Vector3.Lerp(vel, deseado.normalized * velocidad, 1f - Mathf.Exp(-0.8f * dt));
        transform.position += vel * dt;
        transform.rotation = Quaternion.Slerp(Quaternion.identity, giro, dt) * transform.rotation;

        // "respira": se estira en un eje y se encoge en los otros (el volumen se mantiene)
        float r = Mathf.Sin(t * 1.1f + fase) * estirar, q = Mathf.Sin(t * 0.7f + fase * 2f) * estirar * 0.6f;
        transform.localScale = Vector3.Scale(escalaBase, new Vector3(1f + r, 1f - r * 0.5f + q, 1f - r * 0.5f - q));
    }
}

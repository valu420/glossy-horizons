// Crisálida viva: de vez en cuando se sacude un poquito colgada de su gancho (como las de verdad cuando la mariposa
// se mueve adentro) y vuelve a quedarse quieta. El objeto gira sobre su origen (el gancho).
// Va en EscenografiaEstatica.Moviles (no se marca estática).
using UnityEngine;

public class CapulloMovimiento : MonoBehaviour
{
    public Vector2 pausa = new Vector2(3f, 10f);   // segundos entre sacudidas
    public float fuerza = 12f;                     // grados

    Quaternion reposo;
    float proxima, inicio = -10f;
    Vector3 eje;

    void Start()
    {
        reposo = transform.localRotation;
        proxima = Time.time + Random.Range(pausa.x, pausa.y);
    }

    void Update()
    {
        float t = Time.time;
        if (t >= proxima)
        {
            inicio = t;
            proxima = t + Random.Range(pausa.x, pausa.y);
            eje = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
        }
        float d = t - inicio;
        if (d > 1.4f) { transform.localRotation = reposo; return; }
        float a = Mathf.Sin(d * 22f) * fuerza * Mathf.Exp(-d * 3.2f);
        transform.localRotation = reposo * Quaternion.AngleAxis(a, eje);
    }
}

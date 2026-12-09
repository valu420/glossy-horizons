using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Movimiento del cuerpo al nadar (lo mueve quien lo desplaza: CardumenPeces u OrcaNado, con 'velocidad').
    ///   - Peces de una malla: 4 formas de onda (OndaS±, OndaC±) combinadas con seno/coseno: el cuerpo ondula.
    ///   - Peces por piezas: la cola (Tail_1, Tail_2) se mueve de lado y las aletas aletean.
    ///   - Orca (vertical): la cola sube y baja, como los cetáceos.
    /// Más rápido nada, más rápido mueve la cola.
    /// </summary>
    public class PezNado : MonoBehaviour
    {
        public SkinnedMeshRenderer onda;
        public Transform cola1, cola2, aletaI, aletaD;
        public bool vertical;
        public float frecuencia = 2.2f;          // aletazos por segundo nadando tranquilo
        public float amplitud = 1f;
        [HideInInspector] public float velocidad;

        int sMas = -1, sMenos = -1, cMas = -1, cMenos = -1;
        Quaternion b1, b2, bI, bD;
        float fase;

        void Start()
        {
            fase = Random.value * 10f;
            if (onda != null && onda.sharedMesh != null)
            {
                var m = onda.sharedMesh;
                sMas = m.GetBlendShapeIndex("OndaS+"); sMenos = m.GetBlendShapeIndex("OndaS-");
                cMas = m.GetBlendShapeIndex("OndaC+"); cMenos = m.GetBlendShapeIndex("OndaC-");
            }
            // la punta de la cola cuelga de la primera parte, así la sigue al doblarse
            if (cola1 != null && cola2 != null && cola2.parent != cola1) cola2.SetParent(cola1, true);
            if (cola1 != null) b1 = cola1.localRotation;
            if (cola2 != null) b2 = cola2.localRotation;
            if (aletaI != null) bI = aletaI.localRotation;
            if (aletaD != null) bD = aletaD.localRotation;
        }

        void LateUpdate()
        {
            float ritmo = frecuencia * (0.65f + Mathf.Clamp(velocidad, 0f, 8f) * (vertical ? 0.06f : 0.35f));
            fase += ritmo * 2f * Mathf.PI * Time.deltaTime;
            float s = Mathf.Sin(fase), c = Mathf.Cos(fase);
            float amp = amplitud * (0.75f + Mathf.Clamp01(velocidad * 0.25f) * 0.35f);

            if (sMas >= 0)
            {
                // onda viajera: sin(k·x − ω·t) = sin(kx)·cos(ωt) − cos(kx)·sin(ωt)
                float ws = c * 100f * amp, wc = -s * 100f * amp;
                onda.SetBlendShapeWeight(sMas, Mathf.Max(0f, ws)); onda.SetBlendShapeWeight(sMenos, Mathf.Max(0f, -ws));
                onda.SetBlendShapeWeight(cMas, Mathf.Max(0f, wc)); onda.SetBlendShapeWeight(cMenos, Mathf.Max(0f, -wc));
            }
            var eje = vertical ? transform.right : transform.up;
            if (cola1 != null) cola1.localRotation = Rot(cola1, eje, (vertical ? 7f : 14f) * amp * s) * b1;
            if (cola2 != null) cola2.localRotation = Rot(cola2, eje, (vertical ? 11f : 22f) * amp * Mathf.Sin(fase - 0.9f)) * b2;
            float aleteo = (vertical ? 5f : 18f) * Mathf.Sin(fase * (vertical ? 0.5f : 1.3f) + 0.6f);
            if (aletaI != null) aletaI.localRotation = Rot(aletaI, transform.forward, aleteo) * bI;
            if (aletaD != null) aletaD.localRotation = Rot(aletaD, transform.forward, -aleteo) * bD;
        }

        /// <summary>Giro alrededor de un eje del mundo, expresado en el espacio del padre de la pieza.</summary>
        static Quaternion Rot(Transform pieza, Vector3 ejeMundo, float grados)
        {
            var eje = pieza.parent != null ? pieza.parent.InverseTransformDirection(ejeMundo) : ejeMundo;
            return Quaternion.AngleAxis(grados, eje);
        }
    }
}

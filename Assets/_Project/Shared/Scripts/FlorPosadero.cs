// Punto de una flor donde se puede posar una mariposa (va en el vacío "Posadero" de los modelos de flores).
// Las mariposas (MariposaCristal) buscan aquí dónde descansar; solo una a la vez por flor.
using System.Collections.Generic;
using UnityEngine;

public class FlorPosadero : MonoBehaviour
{
    public static readonly List<FlorPosadero> Todos = new List<FlorPosadero>();
    [System.NonSerialized] public MariposaCristal ocupante;

    void OnEnable() => Todos.Add(this);
    void OnDisable() { Todos.Remove(this); ocupante = null; }
}

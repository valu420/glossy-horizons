// Datos de la Mariposapedia (enciclopedia del mariposario): una entrada por especie, con su prefab (el modelo 3D
// que se gira en el visor) y su ficha. Lo llena LookFrutiger.Mariposario (editor) en la escena del Hub.
using UnityEngine;

public class DatosMariposapedia : MonoBehaviour
{
    [System.Serializable]
    public class Especie
    {
        public string nombre;
        public string cientifico;
        public GameObject prefab;
        public string rareza;              // COMÚN, RARA, ULTRA RARA, MEGA RARA
        [Range(1, 5)] public int estrellas = 1;
        public Color colorRareza = Color.green;
        public Color color = Color.cyan;   // color de la especie (ícono de la lista)
        public Color[] colores;            // si tiene varios (la Prisma), el ícono los muestra todos
        public string alas, estela, habitat;   // "habitat" se muestra como "Origen"
        [TextArea(3, 8)] public string descripcion;
    }

    public Especie[] especies = new Especie[0];

    [Header("Estilo Windows Vista (sprites del HUD)")]
    public Sprite ventana;        // marco de vidrio Aero
    public Sprite reflejo;        // reflejo del vidrio
    public Sprite barra;          // barra de herramientas azul oscuro
    public Sprite boton, botonAzul;
    public Sprite cliente;        // área blanca
    public Sprite detalles;       // panel celeste de detalles
    public Sprite cerrar;         // botón rojo
    public Sprite orbe;           // esfera de vidrio (se tiñe)
    public Sprite brillo;         // aro de luz de la esfera (aviso "E  Ver")
}

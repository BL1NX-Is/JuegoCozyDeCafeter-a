using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CortarIngredientes : MonoBehaviour
{
    [System.Serializable]
    public class Ingrediente
    {
        public GameObject objeto;       // sprite del ingrediente entero (con Collider2D)
        public Sprite spriteVariante;   // sprite en trozos (vacío = no se pica)
        [HideInInspector] public Vector3 posicionInicial;
    }

    [Header("Tabla de picar y cuchillo (ambos con Collider2D)")]
    [SerializeField] private Collider2D tablaPicar;
    [SerializeField] private GameObject cuchillo;

    [Header("Ingredientes EN EL ORDEN en que se deben cortar")]
    [SerializeField] private Ingrediente[] ingredientes;

    [Header("Ajustes")]
    [SerializeField] private bool centrarEnTabla = true;
    [SerializeField] private float tiempoVariante = 0.7f;
    [SerializeField] private bool desaparecerAlTerminar = true;

    [Header("Al terminar todo")]
    [SerializeField] private string escenaSiguiente = "";   // vacío = no cambia de escena
    [SerializeField] private float esperaAntesDeCambiar = 1f;

    [Header("Eventos")]
    public UnityEvent alColocarEnTabla;   // un ingrediente quedó en la tabla
    public UnityEvent alPicarIngrediente; // el cuchillo cortó un ingrediente
    public UnityEvent alCortarTodo;       // se terminó el último ingrediente

    private Camera cam;
    private int siguiente;                  // índice del ingrediente que toca
    private Ingrediente enTabla;            // ingrediente esperando el cuchillo
    private bool ocupado;

    // Lo que se está arrastrando ahora
    private GameObject arrastradoObj;
    private Collider2D arrastradoCol;
    private Ingrediente arrastradoIng;      // null si es el cuchillo
    private Vector3 offset;
    private Vector3 cuchilloInicio;

    private void Awake()
    {
        cam = Camera.main;
        if (cam == null)
            Debug.LogError("No hay cámara con el tag MainCamera en esta escena.");

        if (tablaPicar == null) Debug.LogError("Asigna la tabla de picar (Collider2D).");

        if (cuchillo == null)
            Debug.LogError("Asigna el UtensilioCuchillo.");
        else
        {
            cuchilloInicio = cuchillo.transform.position;
            if (cuchillo.GetComponent<Collider2D>() == null)
                Debug.LogError("El cuchillo necesita un Collider2D.");
        }

        if (ingredientes == null || ingredientes.Length == 0)
            Debug.LogError("La lista de ingredientes está vacía.");

        foreach (Ingrediente ing in ingredientes)
        {
            if (ing.objeto == null)
            {
                Debug.LogError("Hay un elemento de la lista de ingredientes sin objeto asignado.");
                continue;
            }
            ing.posicionInicial = ing.objeto.transform.position;
            if (ing.objeto.GetComponent<Collider2D>() == null)
                Debug.LogError($"'{ing.objeto.name}' necesita un Collider2D.");
        }
    }

    private void Update()
    {
        if (cam == null || ocupado || !TieneMouse()) return;
        if (ingredientes == null || siguiente >= ingredientes.Length) return;

        Vector3 mundo = PosicionMouseMundo();

        if (BotonPresionado())
            IntentarAgarrar(mundo);

        if (arrastradoObj != null)
        {
            arrastradoObj.transform.position = mundo + offset;

            // El cuchillo corta apenas toca el ingrediente de la tabla
            if (arrastradoIng == null && enTabla != null)
            {
                Collider2D colIng = enTabla.objeto.GetComponent<Collider2D>();
                if (colIng != null && arrastradoCol.Distance(colIng).isOverlapped)
                {
                    StartCoroutine(Picar());
                    return;
                }
            }
        }

        if (BotonSoltado() && arrastradoObj != null)
            Soltar();
    }

    private void IntentarAgarrar(Vector3 mundo)
    {
        if (enTabla == null)
        {
            // Fase 1: tomar ingredientes
            for (int i = ingredientes.Length - 1; i >= 0; i--)
            {
                Ingrediente ing = ingredientes[i];
                if (ing.objeto == null || !ing.objeto.activeSelf) continue;

                Collider2D col = ing.objeto.GetComponent<Collider2D>();
                if (col != null && col.OverlapPoint(mundo))
                {
                    Agarrar(ing.objeto, col, ing, mundo);
                    return;
                }
            }
        }
        else if (cuchillo != null)
        {
            // Fase 2: tomar el cuchillo
            Collider2D col = cuchillo.GetComponent<Collider2D>();
            if (col != null && col.OverlapPoint(mundo))
                Agarrar(cuchillo, col, null, mundo);
        }
    }

    private void Agarrar(GameObject obj, Collider2D col, Ingrediente ing, Vector3 mundo)
    {
        arrastradoObj = obj;
        arrastradoCol = col;
        arrastradoIng = ing;
        offset = obj.transform.position - mundo;
    }

    private void Soltar()
    {
        GameObject obj = arrastradoObj;
        Ingrediente ing = arrastradoIng;
        Collider2D col = arrastradoCol;
        arrastradoObj = null;
        arrastradoIng = null;
        arrastradoCol = null;

        // Soltó el cuchillo sin tocar el ingrediente: regresa a su lugar
        if (ing == null)
        {
            obj.transform.position = cuchilloInicio;
            return;
        }

        bool sobreTabla = tablaPicar != null && col.Distance(tablaPicar).isOverlapped;

        if (sobreTabla && ing == ingredientes[siguiente])
        {
            if (centrarEnTabla)
            {
                Vector3 c = tablaPicar.bounds.center;
                obj.transform.position = new Vector3(c.x, c.y, obj.transform.position.z);
            }

            if (ing.spriteVariante == null)
            {
                StartCoroutine(SinCorte(ing));
            }
            else
            {
                enTabla = ing; // ahora se habilita el cuchillo
                alColocarEnTabla?.Invoke();
            }
        }
        else
        {
            if (sobreTabla)
                Debug.Log($"'{ing.objeto.name}' no es el siguiente. Toca: '{ingredientes[siguiente].objeto.name}'.");
            obj.transform.position = ing.posicionInicial;
        }
    }

    private IEnumerator Picar()
    {
        ocupado = true;
        Ingrediente ing = enTabla;

        // Suelta el cuchillo y lo regresa a su lugar
        arrastradoObj = null;
        arrastradoIng = null;
        arrastradoCol = null;
        cuchillo.transform.position = cuchilloInicio;

        // Cambia al sprite en trozos
        SpriteRenderer sr = ing.objeto.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = ing.spriteVariante;

        alPicarIngrediente?.Invoke();

        yield return new WaitForSeconds(tiempoVariante);
        yield return Terminar(ing);
    }

    private IEnumerator SinCorte(Ingrediente ing)
    {
        ocupado = true;
        yield return new WaitForSeconds(tiempoVariante);
        yield return Terminar(ing);
    }

    private IEnumerator Terminar(Ingrediente ing)
    {
        if (desaparecerAlTerminar)
            ing.objeto.SetActive(false);

        enTabla = null;
        siguiente++;
        ocupado = false;

        if (siguiente >= ingredientes.Length)
        {
            alCortarTodo?.Invoke();

            if (!string.IsNullOrEmpty(escenaSiguiente))
            {
                yield return new WaitForSeconds(esperaAntesDeCambiar);
                SceneManager.LoadScene(escenaSiguiente);
            }
        }
    }

    // ---------- Lectura del mouse (compatible con ambos sistemas) ----------
    private bool TieneMouse()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null;
#else
        return true;
#endif
    }

    private Vector3 PosicionMouseMundo()
    {
#if ENABLE_INPUT_SYSTEM
        Vector2 pantalla = Mouse.current.position.ReadValue();
#else
        Vector2 pantalla = Input.mousePosition;
#endif
        Vector3 p = cam.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y, -cam.transform.position.z));
        p.z = 0f;
        return p;
    }

    private bool BotonPresionado()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private bool BotonSoltado()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current.leftButton.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }
}

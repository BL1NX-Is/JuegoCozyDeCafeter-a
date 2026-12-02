using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum AccionBoton { Start, Back, PaginaSiguiente, PaginaAnterior }

[RequireComponent(typeof(Collider2D))]
public class BotonSprite : MonoBehaviour
{
    [Header("¿Qué hace este botón?")]
    [SerializeField] private AccionBoton accion;

    [Header("Efecto visual (opcional)")]
    [SerializeField] private float escalaAlPasarMouse = 1.1f;
    [SerializeField] private float escalaAlPresionar = 0.92f;

    private SelectorNiveles selector;
    private Collider2D miCollider;
    private Camera cam;
    private Vector3 escalaOriginal;
    private bool presionado;

    private void Awake()
    {
        miCollider = GetComponent<Collider2D>();
        cam = Camera.main;
        escalaOriginal = transform.localScale;
        selector = FindFirstObjectByType<SelectorNiveles>();

        if (selector == null)
            Debug.LogError("No encontré el SelectorNiveles. Crea el objeto GestorNiveles con ese script.");
    }

    private void OnEnable()
    {
        // Al reaparecer (cambio de página) vuelve a su tamaño normal
        presionado = false;
        transform.localScale = escalaOriginal;
    }

    private void Update()
    {
        if (!TieneMouse()) return;

        bool encima = miCollider.OverlapPoint(PosicionMouseMundo());

        if (BotonPresionado() && encima)
            presionado = true;

        float escala = presionado ? escalaAlPresionar : (encima ? escalaAlPasarMouse : 1f);
        transform.localScale = escalaOriginal * escala;

        if (BotonSoltado())
        {
            if (presionado && encima) Ejecutar();
            presionado = false;
        }
    }

    private void Ejecutar()
    {
        if (selector == null) return;

        switch (accion)
        {
            case AccionBoton.Start: selector.Empezar(); break;
            case AccionBoton.Back: selector.Volver(); break;
            case AccionBoton.PaginaSiguiente: selector.Siguiente(); break;
            case AccionBoton.PaginaAnterior: selector.Anterior(); break;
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

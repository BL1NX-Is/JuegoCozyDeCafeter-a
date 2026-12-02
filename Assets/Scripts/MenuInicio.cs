using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class MenuInicio : MonoBehaviour
{
    [Header("Escena que se carga")]
    [SerializeField] private string escenaJuego = "Level Select";

    [Header("Efecto visual (opcional)")]
    [SerializeField] private float escalaAlPasarMouse = 1.1f;
    [SerializeField] private float escalaAlPresionar = 0.92f;

    private Collider2D miCollider;
    private Camera cam;
    private Vector3 escalaOriginal;
    private bool presionado;
    private bool cargando;

    private void Awake()
    {
        miCollider = GetComponent<Collider2D>();
        cam = Camera.main;
        escalaOriginal = transform.localScale;
    }

    private void Update()
    {
        if (cargando || !TieneMouse()) return;

        bool encima = miCollider.OverlapPoint(PosicionMouseMundo());

        if (BotonPresionado() && encima)
            presionado = true;

        // Escala según el estado del mouse
        float escala = presionado ? escalaAlPresionar : (encima ? escalaAlPasarMouse : 1f);
        transform.localScale = escalaOriginal * escala;

        // El click se completa al soltar sobre el sprite
        if (BotonSoltado())
        {
            if (presionado && encima)
            {
                cargando = true;
                SceneManager.LoadScene(escenaJuego);
            }
            presionado = false;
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

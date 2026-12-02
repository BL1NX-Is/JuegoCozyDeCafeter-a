using System.Collections;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class ArrastrarIngrediente : MonoBehaviour
{
    [Header("Caldero (se busca solo por nombre si lo dejas vacío)")]
    [SerializeField] private string nombreCaldero = "Utensilio_Caldero";
    [SerializeField] private Collider2D calderoCollider;
    [SerializeField] private Animator calderoAnimator;

    [Header("Nombres de los ESTADOS en el Animator")]
    [SerializeField] private string estadoMezclar = "mezclar";
    [SerializeField] private string estadoIdle = "Idle";

    [Header("Eventos")]
    public UnityEvent alMezclar; // el ingrediente tocó el caldero

    private Collider2D miCollider;
    private Camera cam;
    private bool arrastrando;
    private bool usado;
    private Vector3 offset;

    private void Awake()
    {
        miCollider = GetComponent<Collider2D>();
        cam = Camera.main;

        if (cam == null)
            Debug.LogError("No hay cámara con el tag MainCamera en esta escena.");

        if (calderoCollider == null || calderoAnimator == null)
        {
            GameObject caldero = GameObject.Find(nombreCaldero);

            if (caldero == null)
            {
                Debug.LogError($"No encontré ningún objeto llamado '{nombreCaldero}' en la escena.");
                return;
            }

            if (calderoCollider == null)
                calderoCollider = caldero.GetComponent<Collider2D>();

            if (calderoAnimator == null)
                calderoAnimator = caldero.GetComponentInChildren<Animator>();

            if (calderoCollider == null)
                Debug.LogError($"'{nombreCaldero}' necesita un Collider2D.");
            if (calderoAnimator == null)
                Debug.LogError($"'{nombreCaldero}' necesita un Animator.");
        }
    }

    private void Update()
    {
        if (cam == null || usado || !TieneMouse()) return;

        Vector3 mundo = PosicionMouseMundo();

        if (BotonPresionado() && miCollider.OverlapPoint(mundo))
        {
            arrastrando = true;
            offset = transform.position - mundo;
        }

        if (arrastrando)
        {
            transform.position = mundo + offset;

            if (calderoCollider != null && miCollider.Distance(calderoCollider).isOverlapped)
            {
                Mezclar();
                return;
            }
        }

        if (BotonSoltado())
        {
            arrastrando = false;
        }
    }

    private void Mezclar()
    {
        usado = true;
        arrastrando = false;

        alMezclar?.Invoke();

        // Oculta el ingrediente sin desactivar el objeto (para que la corrutina siga viva)
        miCollider.enabled = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        StartCoroutine(MezclarYVolverAIdle());
    }

    private IEnumerator MezclarYVolverAIdle()
    {
        if (calderoAnimator != null)
        {
            int hashMezclar = Animator.StringToHash(estadoMezclar);
            int hashIdle = Animator.StringToHash(estadoIdle);

            if (!calderoAnimator.HasState(0, hashMezclar))
            {
                Debug.LogError($"El Animator no tiene un estado llamado '{estadoMezclar}'.");
            }
            else
            {
                // Reproduce la animación desde el inicio
                calderoAnimator.Play(hashMezclar, 0, 0f);
                yield return null; // espera un frame para que el Animator actualice

                // Espera a que termine (normalizedTime llega a 1)
                while (calderoAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash == hashMezclar &&
                       calderoAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
                {
                    yield return null;
                }

                // Regresa a Idle
                if (calderoAnimator.HasState(0, hashIdle))
                    calderoAnimator.Play(hashIdle, 0, 0f);
                else
                    Debug.LogError($"El Animator no tiene un estado llamado '{estadoIdle}'.");
            }
        }

        gameObject.SetActive(false); // ahora sí, desaparece por completo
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

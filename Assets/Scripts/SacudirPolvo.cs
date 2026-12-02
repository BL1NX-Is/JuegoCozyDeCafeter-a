using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class SacudirPolvo : MonoBehaviour
{
    [Header("Activación")]
    [SerializeField] private bool bloqueadaAlInicio = true; // se activa con Activar()

    [Header("Zona donde se espolvorea (opcional, con Collider2D)")]
    [SerializeField] private Collider2D zonaDestino;        // vacío = funciona en cualquier lugar

    [Header("Sacudida")]
    [SerializeField] private int sacudidasNecesarias = 8;
    [SerializeField] private float velocidadMinima = 6f;    // unidades/seg para contar como sacudida

    [Header("Partículas")]
    [SerializeField] private Vector2 puntoSalida = new Vector2(0f, -0.5f); // boca de la botella (local)
    [SerializeField] private Color colorA = new Color(1f, 0.75f, 1f);      // rosa claro
    [SerializeField] private Color colorB = new Color(1f, 0.92f, 0.5f);    // dorado
    [SerializeField] private int particulasPorFrame = 2;
    [SerializeField] private int particulasPorSacudida = 25;

    [Header("Al terminar")]
    [SerializeField] private float esperaFinal = 1.5f;
    [SerializeField] private string escenaSiguiente = "";   // vacío = no cambia de escena

    [Header("Eventos")]
    public UnityEvent alAgarrarBotella;
    public UnityEvent alTerminar;

    private Collider2D miCollider;
    private Camera cam;
    private ParticleSystem polvo;
    private Vector3 posicionInicial;
    private Vector3 offset;
    private Vector3 ultimoMouse;
    private Vector2 ultimaDireccion;
    private bool activa;
    private bool arrastrando;
    private bool terminado;
    private int sacudidas;

    private void Awake()
    {
        miCollider = GetComponent<Collider2D>();
        cam = Camera.main;
        posicionInicial = transform.position;
        activa = !bloqueadaAlInicio;

        if (cam == null)
            Debug.LogError("No hay cámara con el tag MainCamera en esta escena.");

        CrearParticulas();
    }

    // Llámala desde el evento "Al Cortar Todo" de GestorCorte
    public void Activar()
    {
        activa = true;
    }

    private void Update()
    {
        if (cam == null || !activa || terminado || !TieneMouse()) return;

        Vector3 mundo = PosicionMouseMundo();

        if (BotonPresionado() && miCollider.OverlapPoint(mundo))
        {
            arrastrando = true;
            offset = transform.position - mundo;
            ultimoMouse = mundo;
            ultimaDireccion = Vector2.zero;
            alAgarrarBotella?.Invoke();
        }

        if (arrastrando)
        {
            transform.position = mundo + offset;

            Vector2 delta = mundo - ultimoMouse;
            ultimoMouse = mundo;
            float velocidad = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;

            bool enZona = zonaDestino == null || miCollider.Distance(zonaDestino).isOverlapped;

            if (velocidad > velocidadMinima)
            {
                if (enZona) polvo.Emit(particulasPorFrame);

                Vector2 direccion = delta.normalized;

                // Cambio brusco de dirección = una sacudida
                if (ultimaDireccion != Vector2.zero &&
                    Vector2.Dot(direccion, ultimaDireccion) < -0.3f &&
                    enZona)
                {
                    sacudidas++;
                    polvo.Emit(particulasPorSacudida);

                    if (sacudidas >= sacudidasNecesarias)
                    {
                        StartCoroutine(Terminar());
                        return;
                    }
                }

                ultimaDireccion = direccion;
            }
        }

        if (BotonSoltado() && arrastrando)
        {
            arrastrando = false;
            transform.position = posicionInicial; // regresa a su lugar
        }
    }

    private IEnumerator Terminar()
    {
        terminado = true;
        arrastrando = false;

        polvo.Emit(particulasPorSacudida * 3); // ráfaga final

        // Oculta la botella sin desactivar el objeto (para que sigan las partículas)
        miCollider.enabled = false;
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            sr.enabled = false;

        yield return new WaitForSeconds(esperaFinal);

        alTerminar?.Invoke();

        if (!string.IsNullOrEmpty(escenaSiguiente))
            SceneManager.LoadScene(escenaSiguiente);
    }

    // ---------- Partículas creadas por código ----------
    private void CrearParticulas()
    {
        GameObject go = new GameObject("PolvoDeHada_Particulas");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = puntoSalida;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // el cono apunta hacia abajo

        polvo = go.AddComponent<ParticleSystem>();
        polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = polvo.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = 0.3f;
        main.maxParticles = 500;

        var emision = polvo.emission;
        emision.rateOverTime = 0f; // solo emitimos por código

        var forma = polvo.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 20f;
        forma.radius = 0.05f;

        // Se desvanecen al final de su vida
        var color = polvo.colorOverLifetime;
        color.enabled = true;
        Gradient degradado = new Gradient();
        degradado.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        color.color = degradado;

        // Se encogen poco a poco
        var tamano = polvo.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

        // Material con textura redonda y suave (generada por código)
        Texture2D tex = new Texture2D(32, 32);
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 16f;
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();

        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = tex;

        var render = go.GetComponent<ParticleSystemRenderer>();
        render.material = mat;

        // Se dibujan por encima de la botella
        SpriteRenderer sr2 = GetComponent<SpriteRenderer>();
        if (sr2 != null)
        {
            render.sortingLayerID = sr2.sortingLayerID;
            render.sortingOrder = sr2.sortingOrder + 1;
        }

        polvo.Play();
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

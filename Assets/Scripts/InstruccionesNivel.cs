using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InstruccionesNivel : MonoBehaviour
{
    [Header("Carteles EN ORDEN (sprites ya colocados arriba en la escena)")]
    [SerializeField] private GameObject[] carteles;

    [Header("Inicio")]
    [SerializeField] private bool mostrarPrimeroAlInicio = true;
    [SerializeField] private float retardoInicial = 0.5f;

    [Header("Animación")]
    [SerializeField] private float duracion = 0.4f;
    [SerializeField] private float distanciaEntrada = 3f;   // cuánto bajan desde arriba (unidades)

    [Header("Opcional")]
    [SerializeField] private float ocultarDespuesDe = 0f;   // 0 = se queda hasta el siguiente cartel

    private Vector3[] posFinal;
    private SpriteRenderer[][] renders;
    private float[][] alfas;

    private readonly Queue<int> cola = new Queue<int>();
    private int ultimoPedido = -1;  // solo se puede avanzar, nunca repetir ni retroceder
    private int visible = -1;
    private bool corriendo;

    private void Awake()
    {
        int n = carteles.Length;
        posFinal = new Vector3[n];
        renders = new SpriteRenderer[n][];
        alfas = new float[n][];

        for (int i = 0; i < n; i++)
        {
            if (carteles[i] == null) continue;
            posFinal[i] = carteles[i].transform.position;

            renders[i] = carteles[i].GetComponentsInChildren<SpriteRenderer>(true);
            alfas[i] = new float[renders[i].Length];
            for (int j = 0; j < renders[i].Length; j++)
                alfas[i][j] = renders[i][j].color.a;

            carteles[i].SetActive(false);
        }
    }

    private void Start()
    {
        if (mostrarPrimeroAlInicio)
            StartCoroutine(PrimerCartel());
    }

    private IEnumerator PrimerCartel()
    {
        yield return new WaitForSeconds(retardoInicial);
        MostrarPaso(0);
    }

    // Se puede llamar desde eventos del Inspector: MostrarPaso(1), MostrarPaso(2)...
    public void MostrarPaso(int indice)
    {
        if (indice <= ultimoPedido || indice >= carteles.Length) return; // ignora repetidos
        ultimoPedido = indice;
        cola.Enqueue(indice);
        if (!corriendo) StartCoroutine(Procesar());
    }

    public void OcultarActual()
    {
        if (!corriendo && visible >= 0) StartCoroutine(SalirYLimpiar());
    }

    private IEnumerator Procesar()
    {
        corriendo = true;

        while (cola.Count > 0)
        {
            int nuevo = cola.Dequeue();

            if (visible >= 0)
                yield return Animar(visible, false);

            visible = nuevo;
            yield return Animar(nuevo, true);

            if (ocultarDespuesDe > 0f)
                StartCoroutine(AutoOcultar(nuevo));
        }

        corriendo = false;
    }

    private IEnumerator AutoOcultar(int indice)
    {
        yield return new WaitForSeconds(ocultarDespuesDe);
        if (visible == indice && !corriendo)
            yield return SalirYLimpiar();
    }

    private IEnumerator SalirYLimpiar()
    {
        int i = visible;
        visible = -1;
        yield return Animar(i, false);
    }

    private IEnumerator Animar(int i, bool entrando)
    {
        GameObject c = carteles[i];
        if (c == null) yield break;

        Vector3 arriba = posFinal[i] + Vector3.up * distanciaEntrada;
        Vector3 desde = entrando ? arriba : posFinal[i];
        Vector3 hasta = entrando ? posFinal[i] : arriba;

        c.SetActive(true);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duracion);
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

            c.transform.position = Vector3.Lerp(desde, hasta, s);
            PonerAlfa(i, entrando ? s : 1f - s);
            yield return null;
        }

        c.transform.position = hasta;
        if (!entrando) c.SetActive(false);
    }

    private void PonerAlfa(int i, float factor)
    {
        for (int j = 0; j < renders[i].Length; j++)
        {
            Color col = renders[i][j].color;
            col.a = alfas[i][j] * factor;
            renders[i][j].color = col;
        }
    }
}

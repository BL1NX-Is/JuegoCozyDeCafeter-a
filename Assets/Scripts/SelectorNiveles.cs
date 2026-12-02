using UnityEngine;
using UnityEngine.SceneManagement;

public class SelectorNiveles : MonoBehaviour
{
    [Header("Páginas (un objeto padre por página, con sus niveles dentro)")]
    [SerializeField] private GameObject[] paginas;

    [Header("Botones de página (opcional: se ocultan en los extremos)")]
    [SerializeField] private GameObject botonAnterior;
    [SerializeField] private GameObject botonSiguiente;

    [Header("Escenas")]
    [SerializeField] private string escenaJuego = "Cutting";
    [SerializeField] private string escenaInicio = "Inicio"; // <- pon el nombre real de tu pantalla de inicio

    private int actual;
    private bool cargando;

    private void Start()
    {
        MostrarPagina(0);
    }

    public void Siguiente()
    {
        if (actual < paginas.Length - 1) MostrarPagina(actual + 1);
    }

    public void Anterior()
    {
        if (actual > 0) MostrarPagina(actual - 1);
    }

    public void Empezar()
    {
        if (cargando) return;
        cargando = true;
        SceneManager.LoadScene(escenaJuego);
    }

    public void Volver()
    {
        if (cargando) return;
        cargando = true;
        SceneManager.LoadScene(escenaInicio);
    }

    private void MostrarPagina(int indice)
    {
        actual = indice;

        for (int i = 0; i < paginas.Length; i++)
            if (paginas[i] != null) paginas[i].SetActive(i == actual);

        if (botonAnterior != null) botonAnterior.SetActive(actual > 0);
        if (botonSiguiente != null) botonSiguiente.SetActive(actual < paginas.Length - 1);
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuInicio : MonoBehaviour
{
    [SerializeField] private string escenaJuego = "Level Select";

    private bool cargando;

    // Se conecta al OnClick del Button
    public void Empezar()
    {
        if (cargando) return;
        cargando = true;
        Debug.Log($"Cargando '{escenaJuego}'");
        SceneManager.LoadScene(escenaJuego);
    }
}


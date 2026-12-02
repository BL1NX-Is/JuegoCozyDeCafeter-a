using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuPausa : MonoBehaviour
{
    // Los demás scripts consultan esto para no reaccionar al mouse durante la pausa
    public static bool EnPausa { get; private set; }

    [Header("Recuadro de pausa (empieza desactivado)")]
    [SerializeField] private GameObject panelPausa;

    [Header("Escena del menú principal")]
    [SerializeField] private string escenaMenu = "Main_menu";

    private void Awake()
    {
        EnPausa = false;
        Time.timeScale = 1f;
        if (panelPausa != null) panelPausa.SetActive(false);
        else Debug.LogError("Asigna el recuadro de pausa en el Inspector.");
    }

    private void Update()
    {
        if (EscPresionado())
        {
            if (EnPausa) Continuar();
            else Pausar();
        }
    }

    public void Pausar()
    {
        EnPausa = true;
        Time.timeScale = 0f;
        if (panelPausa != null) panelPausa.SetActive(true);
    }

    // Conéctalo al botón "Continuar"
    public void Continuar()
    {
        EnPausa = false;
        Time.timeScale = 1f;
        if (panelPausa != null) panelPausa.SetActive(false);
    }

    // Conéctalo al botón "Menú principal"
    public void IrAlMenu()
    {
        EnPausa = false;
        Time.timeScale = 1f; // importante: si no, la siguiente escena queda congelada
        SceneManager.LoadScene(escenaMenu);
    }

    // Conéctalo al botón "Salir" (opcional)
    public void Salir()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        EnPausa = false;
        Time.timeScale = 1f;
    }

    private bool EscPresionado()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}


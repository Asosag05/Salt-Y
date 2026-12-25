using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{

    [SerializeField] private string sceneToLoad = "nivel";

    public void Jugar()
    {
        SceneManager.LoadScene(sceneToLoad);
    }

    public void Salir()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }
}
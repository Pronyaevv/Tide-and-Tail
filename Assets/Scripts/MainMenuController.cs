using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    // Переход к игровой сцене
    public void StartGame()
    {
        SceneManager.LoadScene("Null Scene");
    }

    // Выход из игры
    public void ExitGame()
    {
        Debug.Log("Выход из игры");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    
   public void Jogar(int indice)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(indice);
    }

    public void Sair()
    {
        #if UNITY_EDITOR
           EditorApplication.isPlaying = false;
        #else
           Application.Quit();
        #endif
    }
}

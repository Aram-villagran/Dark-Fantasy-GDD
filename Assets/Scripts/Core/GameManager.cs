using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Core
{
    public class GameManager : PersistentSingleton<GameManager>
    {
        [SerializeField] private string campSceneName = "Camp";

        public void LoadCamp()
        {
            SceneManager.LoadScene(campSceneName);
        }

        public void LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
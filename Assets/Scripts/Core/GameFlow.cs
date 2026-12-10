using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoodleRush
{
    public static class GameFlow
    {
        public const string MainMenuScene = "MainMenu";
        public const string KitchenScene = "Kitchen";

        public static void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuScene);
        }

        public static void LoadKitchen()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(KitchenScene);
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

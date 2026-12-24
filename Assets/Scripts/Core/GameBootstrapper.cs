using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Automatically spawns the game root after the scene loads so the scene file stays minimal and warning-free.
    /// </summary>
    public static class GameBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            if (GameManager.Instance != null)
            {
                return;
            }

            GameObject root = new GameObject("[CyberSurvivorRoot]");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<GameManager>();
        }
    }
}

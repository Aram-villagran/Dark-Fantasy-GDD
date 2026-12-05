using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Hace que Play arranque siempre en la escena inicial del juego (Act1_Opening),
    /// aunque no haya ninguna escena abierta. Al salir de Play, el editor recupera
    /// la escena que estaba abierta. Se puede desactivar desde el menú.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        private const string ScenePath = "Assets/Scenes/Levels/Act1_Opening.unity";
        private const string MenuPath = "DarkFantasyGD/Play desde Act1_Opening";
        private const string PrefKey = "DarkFantasyGD.PlayFromAct1Opening";

        private static bool warnedMissingScene;

        static PlayModeStartScene()
        {
            // En arranque en frío el AssetDatabase puede no estar listo: se intenta ya (sin avisar)
            // y se repite en la siguiente iteración del editor, que es la que puede avisar.
            Apply(false);
            EditorApplication.delayCall += () => Apply(true);
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply(true);
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        /// <summary>Asigna o limpia la escena de arranque según la preferencia.</summary>
        private static void Apply(bool allowWarning)
        {
            if (!Enabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene == null)
            {
                EditorSceneManager.playModeStartScene = null;
                if (allowWarning && !warnedMissingScene)
                {
                    warnedMissingScene = true;
                    Debug.LogWarning($"PlayModeStartScene: no existe la escena '{ScenePath}'. Play usará la escena abierta.");
                }
                return;
            }

            EditorSceneManager.playModeStartScene = scene;
        }
    }
}

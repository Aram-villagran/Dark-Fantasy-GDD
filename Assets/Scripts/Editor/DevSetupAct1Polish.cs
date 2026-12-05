using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Parte de DevSetup para el pulido del Acto I: cámara con seguimiento, Kip que señala y aviso mínimo de
    /// rematar/perdonar, aplicados a las escenas existentes sin reconstruirlas. Idempotente: la segunda
    /// ejecución da "0 cambio(s)".
    /// </summary>
    public static partial class DevSetup
    {
        /// <summary>Cámara en las cinco escenas, y en Act1_Raid además Kip señalando y MercyHint.</summary>
        [MenuItem("DarkFantasyGD/Setup Act1 Polish")]
        public static void SetupAct1Polish()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int changes = 0;
            foreach (string path in CameraFollowScenePaths)
            {
                if (!System.IO.File.Exists(path))
                {
                    Debug.LogWarning($"[DevSetup] La escena '{path}' no existe; se omite (ejecuta su Setup antes).");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    Debug.LogError($"[DevSetup] No se pudo abrir la escena '{path}'.");
                    return;
                }

                int before = changes;
                EnsureCameraFollow(scene, path, ref changes);
                if (path == Act1RaidScenePath)
                {
                    EnsureRaidPolish(scene, ref changes);
                }

                if (changes > before)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                    {
                        Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                        return;
                    }
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DevSetup] Setup Act1 Polish: {changes} cambio(s) aplicados.");
        }

        /// <summary>
        /// En la escena de la incursión abierta: Kip señala la chatarra, la salida y el enemigo con peso, y
        /// Raid_Act1Director lleva el MercyHint. No guarda la escena.
        /// </summary>
        private static void EnsureRaidPolish(Scene scene, ref int changes)
        {
            KipCompanion kip = FindComponent<KipCompanion>(scene);
            if (kip != null)
            {
                System.Collections.Generic.List<UnityEngine.Object> targets = new System.Collections.Generic.List<UnityEngine.Object>();
                for (int i = 1; ; i++)
                {
                    GameObject scrap = FindRoot(scene, Act1RaidScrapPrefix + i);
                    if (scrap == null)
                    {
                        break;
                    }

                    targets.Add(scrap.transform);
                }

                GameObject exit = FindRoot(scene, RaidFlashbackExitName);
                GameObject weightyGo = FindRoot(scene, RaidWeightyEnemyName);
                if (exit != null) targets.Add(exit.transform);
                if (weightyGo != null) targets.Add(weightyGo.transform);
                EnsureObjectArrayExact(kip, "pointTargets", targets.ToArray(), ref changes);
            }
            else
            {
                Debug.LogError($"[DevSetup] '{scene.name}' no tiene Kip; no se pueden asignar sus pointTargets.");
            }

            GameObject directorGo = FindRoot(scene, RaidStoryDirectorName);
            GameObject weighty = FindRoot(scene, RaidWeightyEnemyName);
            TrainingAttacker attacker = weighty != null ? weighty.GetComponent<TrainingAttacker>() : null;
            if (directorGo == null || attacker == null)
            {
                Debug.LogError($"[DevSetup] '{scene.name}' no tiene director o enemigo con peso; no se puede añadir MercyHint.");
                return;
            }

            MercyHint hint = directorGo.GetComponent<MercyHint>();
            if (hint == null)
            {
                hint = directorGo.AddComponent<MercyHint>();
                changes++;
            }

            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            AssignReference(hint, "data", act1Data, ref changes);
            AssignReference(hint, "attacker", attacker, ref changes);
        }
    }
}

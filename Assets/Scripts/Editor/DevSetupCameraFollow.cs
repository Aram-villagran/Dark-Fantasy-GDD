using DarkFantasyGD.CameraRig;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Parte de DevSetup para la cámara con seguimiento: añade y cablea CameraFollow2D en la Main Camera de
    /// Camp y de las escenas del Acto I sin reconstruirlas. Idempotente: la segunda ejecución da "0 cambio(s)".
    /// </summary>
    public static partial class DevSetup
    {
        public const string CameraDataFolder = "Assets/Data/Camera";
        public const string CameraFollowAssetPath = CameraDataFolder + "/DefaultCameraFollow.asset";

        /// <summary>Área de la cámara en Camp, que no tiene objeto de límites propio (coordenadas de mundo).</summary>
        public static readonly Rect CampCameraBounds = new Rect(-12f, -7f, 24f, 14f);

        /// <summary>Escenas con seguimiento de cámara, en el orden en que se procesan.</summary>
        public static readonly string[] CameraFollowScenePaths =
        {
            CampScenePath,
            Act1OpeningScenePath,
            Act1RaidScenePath,
            Act1FlashbackScenePath,
            Act1ClosingScenePath
        };

        /// <summary>Abre las cinco escenas y deja CameraFollow2D añadido y cableado en su Main Camera.</summary>
        [MenuItem("DarkFantasyGD/Setup Act1 Camera Follow")]
        public static void SetupAct1CameraFollow()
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

            Debug.Log($"[DevSetup] Setup Act1 Camera Follow: {changes} cambio(s) aplicados.");
        }

        /// <summary>
        /// Añade (si falta) y cablea CameraFollow2D en la Main Camera de la escena abierta. El objetivo principal es
        /// March (en la apertura, Kip, que es el jugable), el acompañante es Kip (o Malen en el flashback) y los
        /// límites son el objeto de límites de la escena o, en Camp, un rectángulo. No guarda la escena.
        /// </summary>
        private static void EnsureCameraFollow(Scene scene, string path, ref int changes)
        {
            Camera camera = FindComponent<Camera>(scene);
            CameraFollowData data = EnsureDataAsset<CameraFollowData>(CameraFollowAssetPath, ref changes);
            if (camera == null)
            {
                Debug.LogError($"[DevSetup] '{scene.name}' no tiene cámara; no se puede añadir CameraFollow2D.");
                return;
            }

            Transform primary;
            Transform companion = null;
            string boundsName = null;

            if (path == Act1OpeningScenePath)
            {
                // En la apertura el jugable es Kip; March yace inmóvil bajo los escombros.
                KipPlayerController kipPlayer = FindComponent<KipPlayerController>(scene);
                primary = kipPlayer != null ? kipPlayer.transform : null;
                boundsName = OpeningBoundsName;
            }
            else
            {
                PlayerController march = FindComponent<PlayerController>(scene);
                primary = march != null ? march.transform : null;

                if (path == Act1FlashbackScenePath)
                {
                    MalenAlly malen = FindComponent<MalenAlly>(scene);
                    companion = malen != null ? malen.transform : null;
                    boundsName = FlashbackBoundsName;
                }
                else
                {
                    KipCompanion kip = FindComponent<KipCompanion>(scene);
                    companion = kip != null ? kip.transform : null;
                    if (path == Act1RaidScenePath) boundsName = RaidBoundsName;
                    else if (path == Act1ClosingScenePath) boundsName = ClosingBoundsName;
                }
            }

            if (primary == null)
            {
                Debug.LogError($"[DevSetup] '{scene.name}' no tiene objetivo principal para la cámara.");
                return;
            }

            CameraFollow2D follow = camera.GetComponent<CameraFollow2D>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow2D>();
                changes++;
            }

            AssignReference(follow, "data", data, ref changes);
            AssignReference(follow, "primaryTarget", primary, ref changes);
            AssignReference(follow, "companionTarget", companion, ref changes);

            GameObject boundsRoot = boundsName != null ? FindRoot(scene, boundsName) : null;
            AssignReference(follow, "boundsRoot", boundsRoot != null ? boundsRoot.transform : null, ref changes);
            EnsureBool(follow, "useFallbackBounds", boundsRoot == null, ref changes);
            if (boundsRoot == null)
            {
                EnsureRect(follow, "fallbackBounds", CampCameraBounds, ref changes);
            }
        }

        private static void EnsureRect(UnityEngine.Object owner, string property, Rect value, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.rectValue == value)
            {
                return;
            }

            prop.rectValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }
    }
}

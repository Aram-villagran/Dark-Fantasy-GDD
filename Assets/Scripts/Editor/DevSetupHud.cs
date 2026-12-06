using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using DarkFantasyGD.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Parte de DevSetup para el HUD uGUI: crea HudConfig y, en cada escena jugable con March, un objeto HUD con Canvas
    /// Screen Space Overlay, CanvasScaler y las vistas. También retira la barra de vida en el mundo de March y el panel
    /// de depuración de moral de esas escenas. Idempotente: la segunda ejecución da "0 cambio(s)".
    /// </summary>
    public static partial class DevSetup
    {
        public const string HudDataFolder = "Assets/Data/UI";
        public const string HudConfigAssetPath = HudDataFolder + "/HudConfig.asset";
        public const string HudObjectName = "HUD";
        private const int UiLayer = 5;

        /// <summary>
        /// Escenas con HUD: todas las de Levels con March jugable. Act1_Opening (jugable con Kip, sin vida de March) y
        /// TestLighting (escena de pruebas con su depuración OnGUI) quedan fuera.
        /// </summary>
        public static readonly string[] HudScenePaths =
        {
            CampScenePath,
            Act1RaidScenePath,
            Act1FlashbackScenePath,
            Act1ClosingScenePath,
            Act2GrietaScenePath,
            Act2MalenScenePath,
            Act2MonasteryScenePath,
            Act2RevelationScenePath,
            Act3LastFireScenePath,
            Act3TessaScenePath,
            Act3VaultScenePath,
            Act3EpilogueScenePath
        };

        /// <summary>
        /// Batchmode: -executeMethod DarkFantasyGD.EditorTools.DevSetup.SetupHud (con -quit).
        /// </summary>
        [MenuItem("DarkFantasyGD/Setup HUD")]
        public static void SetupHud()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int total = 0;
            int configChanges = 0;
            EnsureDataAsset<HudConfig>(HudConfigAssetPath, ref configChanges);
            total += configChanges;

            foreach (string path in HudScenePaths)
            {
                int changes = SetupHudScene(path);
                Debug.Log($"[DevSetup] HUD '{path}': {changes} cambio(s).");
                total += changes;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DevSetup] Setup HUD: {total} cambio(s) aplicados.");
        }

        private static int SetupHudScene(string scenePath)
        {
            int changes = 0;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{scenePath}'.");
                return 0;
            }

            HudConfig config = AssetDatabase.LoadAssetAtPath<HudConfig>(HudConfigAssetPath);
            RunSession session = AssetDatabase.LoadAssetAtPath<RunSession>(RunSessionAssetPath);
            PlayerController march = FindComponent<PlayerController>(scene);
            Health health = march != null ? march.GetComponent<Health>() : null;
            if (config == null || session == null || march == null || health == null)
            {
                Debug.LogError($"[DevSetup] '{scene.name}': faltan HudConfig, RunSession, PlayerController o Health.");
                return 0;
            }

            // La vida de March la pinta el HUD: se retira la barra en el mundo del jugador (las de enemigos se quedan).
            HealthBarPlaceholder worldBar = march.GetComponent<HealthBarPlaceholder>();
            if (worldBar != null)
            {
                UnityEngine.Object.DestroyImmediate(worldBar);
                changes++;
            }

            // Depuración de moral solo en TestLighting.
            foreach (MoralityDebugPanel panel in FindAllComponents<MoralityDebugPanel>(scene))
            {
                UnityEngine.Object.DestroyImmediate(panel.gameObject);
                changes++;
            }

            PlayerMorality morality = FindComponent<PlayerMorality>(scene);
            bool hasScrap = HasComponent<ScrapCollector>(scene);
            MercyHint[] hints = FindAllComponents<MercyHint>(scene).ToArray();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject hud = FindRoot(scene, HudObjectName);
            if (hud == null)
            {
                hud = new GameObject(HudObjectName, typeof(RectTransform));
                hud.layer = UiLayer;
                changes++;
            }

            Canvas canvas = EnsureComponent<Canvas>(hud, ref changes);
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                changes++;
            }

            if (canvas.sortingOrder != config.SortingOrder)
            {
                canvas.sortingOrder = config.SortingOrder;
                changes++;
            }

            CanvasScaler scaler = EnsureComponent<CanvasScaler>(hud, ref changes);
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize
                || scaler.referenceResolution != config.ReferenceResolution
                || scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
                || !Mathf.Approximately(scaler.matchWidthOrHeight, config.MatchWidthOrHeight))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = config.ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = config.MatchWidthOrHeight;
                changes++;
            }

            GameHud gameHud = EnsureComponent<GameHud>(hud, ref changes);

            // Vida.
            GameObject healthGo = EnsureUiChild(hud.transform, "HealthBar", ref changes);
            HealthBarView healthView = EnsureComponent<HealthBarView>(healthGo, ref changes);
            Image healthBackground = EnsureImage(EnsureUiChild(healthGo.transform, "Background", ref changes), ref changes);
            Image healthFill = EnsureImage(EnsureUiChild(healthGo.transform, "Fill", ref changes), ref changes);
            Text healthLabel = EnsureText(EnsureUiChild(healthGo.transform, "Label", ref changes), font, ref changes);
            AssignReference(healthView, "background", healthBackground, ref changes);
            AssignReference(healthView, "fill", healthFill, ref changes);
            AssignReference(healthView, "label", healthLabel, ref changes);

            // Moral.
            GameObject moralityGo = EnsureUiChild(hud.transform, "Morality", ref changes);
            MoralityView moralityView = EnsureComponent<MoralityView>(moralityGo, ref changes);
            Text moralityLabel = EnsureText(EnsureUiChild(moralityGo.transform, "Label", ref changes), font, ref changes);
            UnityEngine.Object[] marks = new UnityEngine.Object[HudConfig.MoralLevelCount];
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = EnsureImage(EnsureUiChild(moralityGo.transform, "Mark" + (i + 1), ref changes), ref changes);
            }

            AssignReference(moralityView, "label", moralityLabel, ref changes);
            EnsureObjectArrayExact(moralityView, "marks", marks, ref changes);

            // Chatarra.
            GameObject scrapGo = EnsureUiChild(hud.transform, "Scrap", ref changes);
            ScrapView scrapView = EnsureComponent<ScrapView>(scrapGo, ref changes);
            Text scrapLabel = EnsureText(EnsureUiChild(scrapGo.transform, "Label", ref changes), font, ref changes);
            AssignReference(scrapView, "label", scrapLabel, ref changes);

            // Aviso de piedad.
            GameObject mercyGo = EnsureUiChild(hud.transform, "MercyPrompt", ref changes);
            MercyPromptView mercyView = EnsureComponent<MercyPromptView>(mercyGo, ref changes);
            Text mercyLabel = EnsureText(EnsureUiChild(mercyGo.transform, "Label", ref changes), font, ref changes);
            AssignReference(mercyView, "label", mercyLabel, ref changes);

            // Viñeta del Veredicto: a pantalla completa y detrás del resto del HUD (primer hijo).
            GameObject verdictGo = EnsureUiChild(hud.transform, "VerdictVignette", ref changes);
            VerdictVignetteView verdictView = EnsureComponent<VerdictVignetteView>(verdictGo, ref changes);
            Image verdictImage = EnsureImage(verdictGo, ref changes);
            AssignReference(verdictView, "image", verdictImage, ref changes);
            // Invisible en el editor: la textura y el alfa los pone la vista en runtime.
            if (verdictImage.color != Color.clear || verdictImage.enabled)
            {
                verdictImage.color = Color.clear;
                verdictImage.enabled = false;
                changes++;
            }
            if (verdictGo.transform.GetSiblingIndex() != 0)
            {
                verdictGo.transform.SetAsFirstSibling();
                changes++;
            }

            // HUD raíz.
            AssignReference(gameHud, "config", config, ref changes);
            AssignReference(gameHud, "marchHealth", health, ref changes);
            AssignReference(gameHud, "morality", morality, ref changes);
            AssignReference(gameHud, "session", hasScrap ? session : null, ref changes);
            EnsureObjectArrayExact(gameHud, "mercyHints", hints, ref changes);
            AssignReference(gameHud, "healthView", healthView, ref changes);
            AssignReference(gameHud, "moralityView", moralityView, ref changes);
            AssignReference(gameHud, "scrapView", scrapView, ref changes);
            AssignReference(gameHud, "mercyView", mercyView, ref changes);
            AssignReference(gameHud, "verdictView", verdictView, ref changes);
            AssignReference(gameHud, "march", march, ref changes);

            if (changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                }
            }

            return changes;
        }

        private static List<T> FindAllComponents<T>(Scene scene) where T : Component
        {
            List<T> result = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                result.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return result;
        }

        private static T EnsureComponent<T>(GameObject go, ref int changes) where T : Component
        {
            T component = go.GetComponent<T>();
            if (component == null)
            {
                component = go.AddComponent<T>();
                changes++;
            }

            return component;
        }

        private static GameObject EnsureUiChild(Transform parent, string name, ref int changes)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child.gameObject;
            }

            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            changes++;
            return go;
        }

        /// <summary>Image sin sprite (blanco) que no recibe raycasts: el HUD no tiene interacción.</summary>
        private static Image EnsureImage(GameObject go, ref int changes)
        {
            Image image = EnsureComponent<Image>(go, ref changes);
            if (image.raycastTarget)
            {
                image.raycastTarget = false;
                changes++;
            }

            return image;
        }

        private static Text EnsureText(GameObject go, Font font, ref int changes)
        {
            Text text = EnsureComponent<Text>(go, ref changes);
            if (text.raycastTarget)
            {
                text.raycastTarget = false;
                changes++;
            }

            if (text.font != font)
            {
                text.font = font;
                changes++;
            }

            return text;
        }
    }
}

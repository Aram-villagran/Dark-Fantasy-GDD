using System;
using System.Collections.Generic;
using System.Reflection;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using DarkFantasyGD.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Checks estáticos del HUD uGUI: HudConfig válido; cada escena jugable con March tiene exactamente un HUD con
    /// Canvas Overlay y referencias cableadas; Act1_Opening sin HUD; sin depuración ni barra de vida del jugador en el
    /// mundo; MercyHint sin OnGUI; y ningún OnGUI de depuración en escenas jugables (solo textos narrativos y fundido).
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.HudChecks.RunHudChecks (-quit).
    /// La prueba de Play Mode vive en <see cref="HudPlaymodeChecks"/>.
    /// </summary>
    public static class HudChecks
    {
        // Componentes con OnGUI permitidos en escenas jugables: textos narrativos y fundido a negro.
        private static readonly HashSet<string> AllowedOnGuiTypes = new HashSet<string>
        {
            "ClosingSubtitle", "CampArrival", "Act1OpeningDirector", "Act3LastFireDirector", "ScreenFadePlaceholder"
        };

        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/HUD")]
        public static void RunHudChecks()
        {
            _failures = 0;

            try
            {
                CheckConfig();
                CheckMercyHintHasNoOnGui();
                foreach (string path in DevSetup.HudScenePaths)
                {
                    CheckHudScene(path);
                }

                CheckOpeningHasNoHud();
            }
            catch (Exception exception)
            {
                Check("excepción en los checks: " + exception, false);
            }

            Debug.Log($"[HudChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="HudPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/HUD (Play Mode)")]
        public static void RunHudPlaymodeChecks()
        {
            HudPlaymodeChecks.Begin();
        }

        private static void CheckConfig()
        {
            HudConfig config = AssetDatabase.LoadAssetAtPath<HudConfig>(DevSetup.HudConfigAssetPath);
            Check("HudConfig existe", config != null);
            if (config == null)
            {
                return;
            }

            Check("HudConfig con valores válidos", config.IsValid());
            Check("HudConfig: umbral de vida baja y tamaños positivos",
                config.HealthLowThreshold > 0f && config.HealthLowThreshold < 1f
                && config.BaseFontSize > 0 && config.HealthBarSize.x > 0f && config.HealthBarSize.y > 0f
                && config.MoralityMarkSize.x > 0f && config.MercyFontSize > 0 && config.ScrapFontSize > 0);
            Check("HudConfig: viñeta del Veredicto con duraciones, alfas y colores válidos",
                config.VerdictFadeInDuration > 0f && config.VerdictFadeOutDuration > 0f && config.VerdictFlashDuration > 0f
                && config.VerdictMaxAlpha > 0f && config.VerdictMaxAlpha <= 1f
                && config.VerdictFlashAlpha > 0f && config.VerdictFlashAlpha <= 1f
                && config.VerdictMoonInnerRadius >= 0f && config.VerdictMoonInnerRadius < 1f
                && config.VerdictEdgeColor.b > config.VerdictEdgeColor.r
                && config.VerdictFlashColor.r > config.VerdictFlashColor.b);
            Check("HudConfig: cinco nombres de nivel distintos",
                new HashSet<string>
                {
                    config.GetLevelName(MoralLevel.WhiteLight), config.GetLevelName(MoralLevel.RustedIron),
                    config.GetLevelName(MoralLevel.WarmAsh), config.GetLevelName(MoralLevel.SereneEmber),
                    config.GetLevelName(MoralLevel.DawnVigil)
                }.Count == 5);
        }

        private static void CheckMercyHintHasNoOnGui()
        {
            MethodInfo onGui = typeof(MercyHint).GetMethod(
                "OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            Check("MercyHint no tiene OnGUI", onGui == null);
        }

        private static void CheckHudScene(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            string n = scene.name + ": ";

            GameHud[] huds = FindAll<GameHud>(scene);
            Check(n + "exactamente un HUD", huds.Length == 1);
            Check(n + "sin EventSystem (el HUD no tiene interacción)", FindAll<EventSystem>(scene).Length == 0);
            Check(n + "sin MoralityDebugPanel", FindAll<MoralityDebugPanel>(scene).Length == 0);

            PlayerController march = Find<PlayerController>(scene);
            Health health = march != null ? march.GetComponent<Health>() : null;
            Check(n + "March con Health", health != null);
            Check(n + "March sin barra de vida en el mundo", march != null && march.GetComponent<HealthBarPlaceholder>() == null);

            // Ningún OnGUI de depuración: solo los textos narrativos y el fundido.
            List<string> offenders = new List<string>();
            foreach (MonoBehaviour behaviour in FindAll<MonoBehaviour>(scene))
            {
                if (behaviour == null)
                {
                    continue;
                }

                Type type = behaviour.GetType();
                MethodInfo onGui = type.GetMethod(
                    "OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (onGui != null && !AllowedOnGuiTypes.Contains(type.Name))
                {
                    offenders.Add(type.Name);
                }
            }

            Check(n + "sin OnGUI de depuración (" + string.Join(",", offenders) + ")", offenders.Count == 0);

            if (huds.Length != 1)
            {
                return;
            }

            GameHud hud = huds[0];
            Canvas canvas = hud.GetComponent<Canvas>();
            CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
            Check(n + "HUD con Canvas Screen Space Overlay", canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay);
            Check(n + "HUD con CanvasScaler Scale With Screen Size",
                scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize);
            Check(n + "HUD sin GraphicRaycaster", hud.GetComponent<GraphicRaycaster>() == null);

            SerializedObject so = new SerializedObject(hud);
            Check(n + "HUD: config, vistas y Health asignados",
                Ref(so, "config") && Ref(so, "healthView") && Ref(so, "moralityView") && Ref(so, "scrapView")
                && Ref(so, "mercyView") && Ref(so, "marchHealth"));
            Check(n + "HUD: Health es el del jugador",
                health != null && so.FindProperty("marchHealth").objectReferenceValue == health);

            PlayerMorality morality = Find<PlayerMorality>(scene);
            Check(n + "HUD: PlayerMorality " + (morality != null ? "asignado" : "ausente (indicador oculto)"),
                (so.FindProperty("morality").objectReferenceValue != null) == (morality != null));

            MercyHint[] hints = FindAll<MercyHint>(scene);
            SerializedProperty hintProp = so.FindProperty("mercyHints");
            bool hintsOk = hintProp.arraySize == hints.Length;
            for (int i = 0; hintsOk && i < hints.Length; i++)
            {
                hintsOk = hintProp.GetArrayElementAtIndex(i).objectReferenceValue == hints[i];
            }

            Check(n + "HUD: " + hints.Length + " MercyHint cableados", hintsOk);

            bool hasScrap = FindAll<ScrapCollector>(scene).Length > 0;
            Check(n + "HUD: sesión de chatarra " + (hasScrap ? "asignada" : "ausente"),
                (so.FindProperty("session").objectReferenceValue != null) == hasScrap);

            Check(n + "vistas con sus Images y Texts",
                ViewsWired(hud.HealthView, "background", "fill", "label")
                && ViewsWired(hud.MoralityView, "label") && ViewsWired(hud.ScrapView, "label")
                && ViewsWired(hud.MercyView, "label") && MarksWired(hud.MoralityView));

            VerdictVignetteView verdictView = hud.VerdictView;
            Check(n + "HUD: viñeta del Veredicto cableada (vista, imagen sin raycasts y March)",
                verdictView != null && ViewsWired(verdictView, "image")
                && Ref(so, "verdictView") && Ref(so, "march")
                && so.FindProperty("march").objectReferenceValue == march
                && verdictView.GetComponent<Image>() != null && !verdictView.GetComponent<Image>().raycastTarget);
        }

        private static void CheckOpeningHasNoHud()
        {
            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act1OpeningScenePath, OpenSceneMode.Single);
            Check("Act1_Opening sin HUD", FindAll<GameHud>(scene).Length == 0);
        }

        private static bool ViewsWired(Object view, params string[] properties)
        {
            if (view == null)
            {
                return false;
            }

            SerializedObject so = new SerializedObject(view);
            foreach (string property in properties)
            {
                if (so.FindProperty(property) == null || so.FindProperty(property).objectReferenceValue == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool MarksWired(MoralityView view)
        {
            if (view == null)
            {
                return false;
            }

            SerializedProperty marks = new SerializedObject(view).FindProperty("marks");
            if (marks.arraySize != HudConfig.MoralLevelCount)
            {
                return false;
            }

            for (int i = 0; i < marks.arraySize; i++)
            {
                if (marks.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Ref(SerializedObject so, string property)
        {
            SerializedProperty prop = so.FindProperty(property);
            return prop != null && prop.objectReferenceValue != null;
        }

        private static T[] FindAll<T>(Scene scene) where T : Component
        {
            List<T> result = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                result.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return result.ToArray();
        }

        private static T Find<T>(Scene scene) where T : Component
        {
            T[] all = FindAll<T>(scene);
            return all.Length > 0 ? all[0] : null;
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[HudChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using DarkFantasyGD.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del HUD en Act1_Raid: dañar a March mueve el relleno de la barra, cambiar el nivel moral
    /// cambia el texto y la marca (sin mostrar el valor numérico), sumar chatarra actualiza ScrapView y forzar el
    /// MercyHint visible muestra su texto en MercyPromptView. Termina con 0 errores de consola.
    /// </summary>
    public static class HudPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.HudPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.HudPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.HudPlay.PendingEnter";
        private const double TimeoutSeconds = 300.0;
        private const double SettleSeconds = 10.0;

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;
        private static bool _ok;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.Act1RaidScenePath, OpenSceneMode.Single);
            Resume();
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.update -= WaitThenEnterPlaymode;

            if (SessionState.GetBool(ArmedKey, false) || SessionState.GetInt(ExitCodeKey, -1) >= 0)
            {
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
            }

            if (SessionState.GetBool(PendingEnterKey, false))
            {
                _enterDeadline = EditorApplication.timeSinceStartup + SettleSeconds;
                EditorApplication.update += WaitThenEnterPlaymode;
            }
        }

        private static void WaitThenEnterPlaymode()
        {
            if (EditorApplication.timeSinceStartup < _enterDeadline
                || EditorApplication.isCompiling
                || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= WaitThenEnterPlaymode;
            SessionState.SetBool(PendingEnterKey, false);
            PlayModeStartScene.EnterPlaymodeInOpenScene();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ArmedKey, false))
            {
                SessionState.SetBool(ArmedKey, false);
                StartDriver();
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                int code = SessionState.GetInt(ExitCodeKey, -1);
                if (code >= 0)
                {
                    SessionState.SetInt(ExitCodeKey, -1);
                    EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                    if (Application.isBatchMode)
                    {
                        EditorApplication.Exit(code);
                    }
                }
            }
        }

        private static void StartDriver()
        {
            _failures = 0;
            _errors = 0;
            _running = true;
            _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            Application.logMessageReceived += OnLog;
            RoutineStack.Clear();
            RoutineStack.Push(Sequence());
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!_running)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup > _deadline)
            {
                Check("timeout global", false);
                Finish();
                return;
            }

            try
            {
                if (!Step())
                {
                    Finish();
                }
            }
            catch (Exception exception)
            {
                Check("excepción en la prueba: " + exception.Message + " " + exception.StackTrace, false);
                Finish();
            }
        }

        private static bool Step()
        {
            while (RoutineStack.Count > 0)
            {
                IEnumerator top = RoutineStack.Peek();
                if (!top.MoveNext())
                {
                    RoutineStack.Pop();
                    continue;
                }

                if (top.Current is IEnumerator inner)
                {
                    RoutineStack.Push(inner);
                    continue;
                }

                return true;
            }

            return false;
        }

        private static void Finish()
        {
            _running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            RoutineStack.Clear();
            Time.timeScale = 1f;

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[HudChecks] Fallos (playmode): {_failures}");
            SessionState.SetInt(ExitCodeKey, _failures > 0 ? 1 : 0);
            EditorApplication.isPlaying = false;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
                Debug.Log($"[HudChecks] error de consola: {condition}");
            }
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[HudChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        private static IEnumerator WaitForReal(Func<bool> condition, float timeout)
        {
            float end = Time.unscaledTime + timeout;
            while (!condition() && Time.unscaledTime < end)
            {
                yield return null;
            }

            _ok = condition();
        }

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;
            yield return null;

            GameHud hud = UnityEngine.Object.FindAnyObjectByType<GameHud>();
            PlayerController march = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            Check("HUD y March presentes en Act1_Raid", hud != null && march != null);
            if (hud == null || march == null)
            {
                yield break;
            }

            Health health = march.GetComponent<Health>();
            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            HudConfig config = hud.Config;

            // Vida.
            HealthBarView healthView = hud.HealthView;
            yield return null;
            Check("barra de vida: llena al empezar", Mathf.Approximately(healthView.FillRatio, 1f));
            float before = healthView.FillRatio;
            Check("TryTakeDamage aplica el daño", health.TryTakeDamage(10f));
            yield return null;
            Check("barra de vida: el relleno baja al dañar a March",
                healthView.FillRatio < before && Mathf.Approximately(healthView.FillRatio, health.Current / health.Max));
            Check("barra de vida: etiqueta con vida actual y máxima",
                healthView.LabelText == string.Format(config.HealthLabelFormat, Mathf.CeilToInt(health.Current), Mathf.CeilToInt(health.Max)));
            Check("barra de vida: color normal por encima del umbral", healthView.FillColor == config.HealthFillColor);
            health.ApplyDirectDamage(health.Max, 0.1f);
            yield return null;
            Check("barra de vida: color de vida baja bajo el umbral", healthView.FillColor == config.HealthLowFillColor);

            // Moral.
            MoralityView moralityView = hud.MoralityView;
            Check("indicador de moral activo con PlayerMorality", morality != null && moralityView.gameObject.activeSelf);
            morality.SetValueForDebug(-100);
            yield return null;
            Check("moral nivel 1: texto Luz Blanca y marca 0",
                moralityView.LevelText == config.GetLevelName(MoralLevel.WhiteLight) && moralityView.ActiveMarkIndex == 0
                && moralityView.LevelColor == config.GetLevelColor(MoralLevel.WhiteLight));
            morality.SetValueForDebug(100);
            yield return null;
            Check("moral nivel 5: texto Vigilia del Alba y marca 4",
                moralityView.LevelText == config.GetLevelName(MoralLevel.DawnVigil) && moralityView.ActiveMarkIndex == 4);
            Check("el indicador de moral no muestra el valor numérico", !moralityView.LevelText.Contains("100"));

            // Chatarra.
            RunSession session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            ScrapView scrapView = hud.ScrapView;
            session.AddRaidScrap("scrap_copper", 7);
            yield return null;
            string scrapText = scrapView.DisplayedText;
            Check("chatarra: la bolsa y el tipo aparecen tras sumar",
                scrapText.Contains(string.Format(config.ScrapBagFormat, session.RaidScrap)) && scrapText.Contains("Cobre"));
            Check("chatarra: aparece el alijo", scrapText.Contains(string.Format(config.ScrapStashFormat, session.CampStash)));

            // Aviso de piedad.
            MercyHint hint = UnityEngine.Object.FindAnyObjectByType<MercyHint>();
            MercyPromptView mercyView = hud.MercyView;
            Check("aviso de piedad: MercyHint presente y oculto al empezar", hint != null && !hint.Visible && mercyView.DisplayedText.Length == 0);
            if (hint != null)
            {
                FieldInfo attackerField = typeof(MercyHint).GetField("attacker", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo started = typeof(MercyHint).GetMethod("HandleVulnerabilityStarted", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo ended = typeof(MercyHint).GetMethod("HandleVulnerabilityEnded", BindingFlags.Instance | BindingFlags.NonPublic);
                TrainingAttacker attacker = (TrainingAttacker)attackerField.GetValue(hint);
                started.Invoke(hint, new object[] { attacker });

                yield return WaitForReal(() => hint.Visible && mercyView.DisplayedText == hint.Text, 3f);
                Check("aviso de piedad: forzar MercyHint visible muestra su texto en la vista", _ok && hint.Text.Length > 0);
                Check("aviso de piedad: la opacidad de la vista sigue a MercyHint", mercyView.DisplayedAlpha > 0f);
                Check("aviso de piedad: el texto es «Q — rematar · R — perdonar» (sin controles antiguos)",
                    hint.Text.Contains("Q") && hint.Text.Contains("rematar") && hint.Text.Contains("R")
                    && hint.Text.Contains("perdonar") && !hint.Text.Contains("Mantén") && !hint.Text.Contains("Parry"));

                ended.Invoke(hint, new object[] { attacker });
                yield return WaitForReal(() => !hint.Visible && mercyView.DisplayedText.Length == 0, 3f);
                Check("aviso de piedad: se oculta al terminar la vulnerabilidad", _ok);
            }

            yield return VerdictCase(hud, march, config);
        }

        /// <summary>Dispara los eventos del Veredicto de March (sin abrir uno real) y los lee la viñeta y Kip.</summary>
        private static void RaiseMarchEvent(PlayerController march, string eventName, params object[] args)
        {
            FieldInfo field = typeof(PlayerController).GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);
            Delegate handlers = field != null ? (Delegate)field.GetValue(march) : null;
            handlers?.DynamicInvoke(args);
        }

        // Viñeta del Veredicto y Kip testigo. Todo con tiempo sin escalar (el Veredicto real va en cámara lenta).
        private static IEnumerator VerdictCase(GameHud hud, PlayerController march, HudConfig config)
        {
            VerdictVignetteView vignette = hud.VerdictView;
            KipCompanion kip = UnityEngine.Object.FindAnyObjectByType<KipCompanion>();
            Check("viñeta del Veredicto presente y oculta al empezar",
                vignette != null && !vignette.IsShowing && vignette.CurrentAlpha <= 0.001f);
            if (vignette == null)
            {
                yield break;
            }

            // Spared: fundido normal, sin destello; la piedra de Kip sube y baja.
            RaiseMarchEvent(march, "VerdictStarted", new object[] { null });
            Check("viñeta: IsShowing al empezar el Veredicto", vignette.IsShowing);
            if (kip != null)
            {
                Check("Kip alza la piedra al empezar el Veredicto", kip.IsStoneRaised);
            }

            yield return WaitForReal(() => vignette.CurrentAlpha >= config.VerdictMaxAlpha - 0.01f, config.VerdictFadeInDuration + 2f);
            Check("viñeta: llega a su opacidad máxima con fundido", _ok);
            Check("viñeta: color azul medianoche (sin carmesí)",
                vignette.CurrentColor.b > vignette.CurrentColor.r && !vignette.IsFlashing);
            if (kip != null)
            {
                yield return WaitForReal(() => kip.StoneProgress > 0.99f, kip.Data.StoneMoveDuration + 2f);
                Check("Kip: la piedra llega arriba", _ok);
            }

            RaiseMarchEvent(march, "VerdictEnded", null, VerdictOutcome.Spared);
            yield return null;
            Check("viñeta: Spared no dispara destello", !vignette.IsShowing && !vignette.IsFlashing
                && vignette.CurrentColor.b > vignette.CurrentColor.r);
            yield return WaitForReal(() => vignette.CurrentAlpha <= 0.001f, config.VerdictFadeOutDuration + 2f);
            Check("viñeta: se oculta tras perdonar", _ok);
            if (kip != null)
            {
                Check("Kip: baja la piedra al perdonar y no agacha la cabeza", !kip.IsStoneRaised && !kip.IsHeadBowed);
                yield return WaitForReal(() => kip.StoneProgress < 0.01f, kip.Data.StoneMoveDuration + 2f);
                Check("Kip: la piedra vuelve a reposo", _ok);
            }

            // Executed: destello carmesí que se desvanece y Kip agacha la cabeza.
            RaiseMarchEvent(march, "VerdictStarted", new object[] { null });
            yield return WaitForReal(() => vignette.CurrentAlpha >= config.VerdictMaxAlpha - 0.01f, config.VerdictFadeInDuration + 2f);
            RaiseMarchEvent(march, "VerdictEnded", null, VerdictOutcome.Executed);
            yield return null;
            Color flash = vignette.CurrentColor;
            Check("viñeta: Executed dispara destello carmesí",
                vignette.IsFlashing && flash.r > flash.b && flash.a >= config.VerdictFlashAlpha * 0.5f);
            if (kip != null)
            {
                Check("Kip: agacha la cabeza y baja la piedra al rematar", kip.IsHeadBowed && !kip.IsStoneRaised);
            }

            yield return WaitForReal(() => !vignette.IsFlashing && vignette.CurrentAlpha <= 0.001f,
                config.VerdictFlashDuration + config.VerdictFadeOutDuration + 2f);
            Check("viñeta: el destello se desvanece y la viñeta se oculta", _ok);
            if (kip != null)
            {
                yield return WaitForReal(() => !kip.IsHeadBowed, kip.Data.BowDuration + 2f);
                Check("Kip: vuelve a erguirse tras el remate", _ok);
            }

            // Interrupted y Lapsed: sin gesto especial.
            RaiseMarchEvent(march, "VerdictStarted", new object[] { null });
            yield return null;
            RaiseMarchEvent(march, "VerdictEnded", null, VerdictOutcome.Lapsed);
            yield return null;
            Check("viñeta: Lapsed no dispara destello y Kip no agacha la cabeza",
                !vignette.IsFlashing && (kip == null || !kip.IsHeadBowed));
        }
    }
}

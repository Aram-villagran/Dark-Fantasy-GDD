using System;
using System.Collections;
using System.IO;
using DarkFantasyGD.Core;
using DarkFantasyGD.Inventory;
using DarkFantasyGD.Raid;
using DarkFantasyGD.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del guardado: con un override de ruta temporal (se activa ya dentro de Play, tras el reinicio
    /// de dominio, así que el guardado real del usuario nunca se lee ni se escribe) comprueba que Act1_Opening salta a
    /// Camp con progreso guardado o con un archivo corrupto, que sin guardado la apertura sigue igual, que ScrapPickup
    /// tipado suma a su tipo y que la muerte pierde el 50% (EndRaidByDeath directo: el bucle real de muerte ya lo cubre
    /// CampPlaymodeChecks).
    /// </summary>
    public static class SavePlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.SavePlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.SavePlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.SavePlay.PendingEnter";
        private const double TimeoutSeconds = 300.0;
        private const double SettleSeconds = 10.0;
        private const string CampSceneName = "Camp";
        private const string OpeningSceneName = "Act1_Opening";

        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;
        private static bool _ok;
        private static IEnumerator _routine;
        private static string _tempDir;

        private static RunSession _session;
        private static CampLoopData _loopData;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.Act1OpeningScenePath, OpenSceneMode.Single);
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
            _tempDir = Path.Combine(Path.GetTempPath(), "dfgd_saveplay_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            Application.logMessageReceived += OnLog;
            _routine = Sequence();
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
                if (_routine == null || !StepRoutine())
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

        // Ejecuta rutinas anidadas (IEnumerator dentro de IEnumerator) con una pila local.
        private static readonly System.Collections.Generic.Stack<IEnumerator> Stack = new System.Collections.Generic.Stack<IEnumerator>();

        private static bool StepRoutine()
        {
            if (Stack.Count == 0)
            {
                Stack.Push(_routine);
            }

            while (Stack.Count > 0)
            {
                IEnumerator top = Stack.Peek();
                if (!top.MoveNext())
                {
                    Stack.Pop();
                    continue;
                }

                if (top.Current is IEnumerator inner)
                {
                    Stack.Push(inner);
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
            Stack.Clear();
            SaveService.ClearTestOverride();
            Time.timeScale = 1f;
            try { Directory.Delete(_tempDir, true); } catch (Exception) { }

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[SaveChecks] Fallos (save playmode): {_failures}");
            SessionState.SetInt(ExitCodeKey, _failures > 0 ? 1 : 0);
            EditorApplication.isPlaying = false;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
                Debug.Log($"[SaveChecks] error de consola: {condition}");
            }
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[SaveChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        // ------------------------------------------------------------------ Utilidades

        private static IEnumerator WaitForReal(Func<bool> condition, float timeout)
        {
            float end = Time.unscaledTime + timeout;
            while (!condition() && Time.unscaledTime < end)
            {
                yield return null;
            }

            _ok = condition();
        }

        private static IEnumerator WaitReal(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            yield return WaitForReal(() => SceneManager.GetActiveScene().name == sceneName, 10f);
            yield return null;
            yield return null;
        }

        // ------------------------------------------------------------------ Secuencia

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            _session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            _loopData = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            Check("sesión, bucle y configuración de guardado cargados",
                _session != null && _loopData != null && _session.SaveConfig != null && _session.Catalog != null);
            if (_session == null || _loopData == null || _session.SaveConfig == null)
            {
                yield break;
            }

            Check("durante los checks de Play el guardado real está suprimido (sin override)", SaveService.IsSuppressed(_session.SaveConfig));

            yield return CaseSkipWithProgress();
            yield return CaseCorrupt();
            yield return CaseNoSaveKeepsOpening();
            yield return CaseTypedPickup();
            yield return CaseDeathLoss();
        }

        private static string NewPath(string name)
        {
            return Path.Combine(_tempDir, name);
        }

        /// <summary>Guardado con progreso: abrir Act1_Opening lleva directo a Camp sin marcar la llegada de apertura.</summary>
        private static IEnumerator CaseSkipWithProgress()
        {
            string path = NewPath("progress.json");
            SaveService.SetTestOverride(path, false);
            _session.ResetForTest();
            _session.MarkStarted();
            _session.AdvanceAct1(Act1Step.OpeningDone);
            _session.StoreMorality(5);
            _session.AddRaidScrap("scrap_copper", 6);
            _session.EndRaidAlive();
            Check("el progreso se escribe a la ruta temporal", File.Exists(path));

            _session.ReloadFromDiskForTest();
            Check("la sesión carga el progreso (Loaded, Acto I en OpeningDone, alijo 6)",
                _session.LoadOutcome == SaveLoadOutcome.Loaded && _session.Act1Step == Act1Step.OpeningDone && _session.CampStash == 6);

            yield return LoadScene(CampSceneName);
            SceneManager.LoadScene(OpeningSceneName);
            yield return WaitForReal(() => SceneManager.GetActiveScene().name == CampSceneName, 8f);
            Check("con progreso, Act1_Opening salta a Camp", _ok);
            Check("no se marca la llegada de apertura", !_session.PendingOpeningArrival);
            Check("el estado cargado se conserva", _session.Act1Step == Act1Step.OpeningDone && _session.CampStashOf("scrap_copper") == 6);
        }

        /// <summary>Archivo corrupto: va a Camp con estado limpio y deja copia de seguridad.</summary>
        private static IEnumerator CaseCorrupt()
        {
            string path = NewPath("corrupt.json");
            SaveService.SetTestOverride(path, false);
            File.WriteAllText(path, "{ esto no es un guardado valido");
            _session.ReloadFromDiskForTest();
            Check("archivo corrupto: LoadOutcome = Corrupt", _session.LoadOutcome == SaveLoadOutcome.Corrupt);
            Check("archivo corrupto: copia de seguridad creada", File.Exists(path + _session.SaveConfig.BackupSuffix));

            yield return LoadScene(CampSceneName);
            SceneManager.LoadScene(OpeningSceneName);
            yield return WaitForReal(() => SceneManager.GetActiveScene().name == CampSceneName, 8f);
            Check("con guardado corrupto, Act1_Opening salta a Camp", _ok);
            Check("estado limpio: sesión iniciada, Acto I sin empezar, sin llegada de apertura, alijo 0",
                _session.HasStarted && _session.Act1Step == Act1Step.NotStarted && !_session.PendingOpeningArrival && _session.CampStash == 0);
        }

        /// <summary>Sin guardado (y con progreso sin avanzar) la apertura se reproduce como siempre.</summary>
        private static IEnumerator CaseNoSaveKeepsOpening()
        {
            SaveService.SetTestOverride(NewPath("none.json"), false);
            _session.ReloadFromDiskForTest();
            Check("sin archivo: NoSave", _session.LoadOutcome == SaveLoadOutcome.NoSave);

            yield return LoadScene(CampSceneName);
            SceneManager.LoadScene(OpeningSceneName);
            yield return WaitReal(1.5f);
            Check("sin guardado, la apertura sigue en Act1_Opening", SceneManager.GetActiveScene().name == OpeningSceneName);

            // Guardado cargado pero sin progreso del Acto I: también reproduce la apertura.
            string path = NewPath("noprogress.json");
            SaveService.SetTestOverride(path, false);
            _session.ResetForTest();
            _session.MarkStarted();
            _session.ReloadFromDiskForTest();
            Check("guardado sin progreso: Loaded con Acto I sin empezar",
                _session.LoadOutcome == SaveLoadOutcome.Loaded && _session.Act1Step == Act1Step.NotStarted);
            yield return LoadScene(CampSceneName);
            SceneManager.LoadScene(OpeningSceneName);
            yield return WaitReal(1.5f);
            Check("guardado sin progreso: la apertura se reproduce", SceneManager.GetActiveScene().name == OpeningSceneName);
        }

        /// <summary>ScrapPickup tipado suma a su tipo; sin tipo suma al por defecto.</summary>
        private static IEnumerator CaseTypedPickup()
        {
            SaveService.SetTestOverride(NewPath("pickup.json"), false);
            _session.ResetForTest();
            ScrapType copper = AssetDatabase.LoadAssetAtPath<ScrapType>(DevSetup.ScrapCopperAssetPath);
            Check("tipo Cobre cargado", copper != null);

            ScrapPickup typed = CreatePickup("Typed", copper, 3);
            ScrapPickup plain = CreatePickup("Plain", null, 2);
            yield return null;

            Check("pickup tipado: TryCollect", typed.TryCollect());
            Check("pickup sin tipo: TryCollect", plain.TryCollect());
            Check("el tipado suma a Cobre y el otro al tipo por defecto (Hierro)",
                _session.RaidScrapOf("scrap_copper") == 3 && _session.RaidScrapOf("scrap_iron") == 2 && _session.RaidScrap == 5);
            Check("no se recoge dos veces", !typed.TryCollect() && _session.RaidScrap == 5);
            Object.Destroy(typed.gameObject);
            Object.Destroy(plain.gameObject);
        }

        private static ScrapPickup CreatePickup(string name, ScrapType type, int amount)
        {
            GameObject go = new GameObject("SavePlay_" + name);
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            ScrapPickup pickup = go.AddComponent<ScrapPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("scrapType").objectReferenceValue = type;
            so.FindProperty("amount").intValue = amount;
            so.FindProperty("session").objectReferenceValue = _session;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pickup;
        }

        /// <summary>Muerte en incursión: pierde la fracción de CampLoopData (50%) repartida por tipos y guarda el resto.</summary>
        private static IEnumerator CaseDeathLoss()
        {
            SaveService.SetTestOverride(NewPath("death.json"), false);
            _session.ResetForTest();
            _session.BeginRaid();
            _session.AddRaidScrap("scrap_iron", 5);
            _session.AddRaidScrap("scrap_copper", 3);
            int total = _session.RaidScrap;
            int expected = Mathf.Min(total, Mathf.CeilToInt(total * _loopData.DeathLossFraction));
            int lost = _session.EndRaidByDeath(_loopData.DeathLossFraction);
            Check("la fracción de CampLoopData es 0.5", Mathf.Approximately(_loopData.DeathLossFraction, 0.5f));
            Check($"la muerte pierde el 50% de {total} ({expected})", lost == expected && lost == 4);
            Check("el resto va al alijo por tipos y la bolsa queda vacía",
                _session.CampStash == total - lost && _session.RaidScrap == 0 && !_session.RaidActive && _session.LastDeathLoss == lost);

            // La pérdida queda guardada en disco.
            _session.ReloadFromDiskForTest();
            Check("la pérdida y el alijo sobreviven a una recarga de disco", _session.CampStash == total - lost && _session.LoadOutcome == SaveLoadOutcome.Loaded);
            yield return null;
        }
    }
}

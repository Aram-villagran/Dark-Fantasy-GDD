using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Camp;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del Acto I (Encargo 2): incursión Act1_Raid (enemigo con peso, súplica, cámara lenta,
    /// decisión y salida al flashback), Act1_Flashback (Malen, parry visible, moral intacta, reinicio y victoria)
    /// y Act1_Closing (Malen hace lo contrario, línea exacta, fin de acto y vuelta a Camp).
    /// Decisión sobre el input: el combate (parry, remate, perdón, golpe del enemigo) se dirige por la API pública
    /// (TryStartParry, StrikeNow, TryExecute, TrySpare), que es lo que ya hacen los checks de combate y no depende
    /// del foco de la ventana; el movimiento de March en el cierre usa un teclado virtual del Input System, para
    /// comprobar con entrada real que el bloqueo funciona. InputSettings se guarda y se restaura al terminar.
    /// </summary>
    public static class Act1StoryPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.Act1StoryPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.Act1StoryPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.Act1StoryPlay.PendingEnter";
        private const double TimeoutSeconds = 900.0;
        private const double SettleSeconds = 10.0;
        private const string CampSceneName = "Camp";

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;
        private static bool _ok;

        private static Keyboard _keyboard;
        private static InputSettings.EditorInputBehaviorInPlayMode _savedEditorBehavior;
        private static InputSettings.BackgroundBehavior _savedBackground;
        private static bool _settingsSaved;

        private static RunSession _session;
        private static CampLoopData _loopData;
        private static Act1Data _data;
        private static MoralityData _moralityData;

        // Incursión.
        private static PlayerController _march;
        private static PlayerMorality _morality;
        private static Act1RaidDirector _raid;
        private static TrainingAttacker _common;
        private static TrainingAttacker _weighty;
        private static SceneExit _raidExit;
        private static BeggingVisual _begging;
        private static int _decisionEvents;
        private static Act1WeightyOutcome _lastDecision;
        private static MercyDecision _lastMercy;
        private static int _lastMercyDelta;
        private static int _mercyEvents;
        private static float _slowStart;
        private static float _slowEnd;

        // Flashback.
        private static FlashbackDirector _flash;
        private static MalenAlly _malen;
        private static readonly List<TrainingAttacker> FlashEnemies = new List<TrainingAttacker>();
        private static readonly List<float> MalenAttackTimes = new List<float>();
        private static bool _parryStartedSeen;
        private static bool _parryDeflectedSeen;
        private static Color _parryStartColor;
        private static Color _parryDeflectColor;
        private static float _parryStartTime;

        // Cierre.
        private static Act1ClosingDirector _closing;
        private static ClosingSubtitle _subtitle;
        private static ClosingSubtitle _endCard;
        private static KipCompanion _kip;
        private static int _kipReactions;
        private static float _subtitleShown;
        private static float _subtitleHidden;
        private static readonly List<ClosingPhase> ClosingPhases = new List<ClosingPhase>();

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

                    return;
                }

                Finish();
            }
            catch (Exception exception)
            {
                Check("excepción en la prueba: " + exception.Message + " " + exception.StackTrace, false);
                Finish();
            }
        }

        private static void Finish()
        {
            _running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            TeardownKeyboard();
            Time.timeScale = 1f;

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[Act1StoryChecks] Fallos (act1 story playmode): {_failures}");
            SessionState.SetInt(ExitCodeKey, _failures > 0 ? 1 : 0);
            EditorApplication.isPlaying = false;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
            }
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[Act1StoryChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        // ------------------------------------------------------------------ Teclado virtual

        private static void SetupKeyboard()
        {
            InputSettings settings = InputSystem.settings;
            _savedEditorBehavior = settings.editorInputBehaviorInPlayMode;
            _savedBackground = settings.backgroundBehavior;
            _settingsSaved = true;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

            _keyboard = InputSystem.AddDevice<Keyboard>("Act1StoryTestKeyboard");
        }

        private static void TeardownKeyboard()
        {
            if (_keyboard != null)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            if (_settingsSaved)
            {
                InputSettings settings = InputSystem.settings;
                settings.editorInputBehaviorInPlayMode = _savedEditorBehavior;
                settings.backgroundBehavior = _savedBackground;
                _settingsSaved = false;
            }
        }

        /// <summary>Deja exactamente estas teclas pulsadas (ninguna = soltar todo). Surte efecto en el siguiente frame.</summary>
        private static void Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        // ------------------------------------------------------------------ Utilidades de secuencia

        /// <summary>Espera en tiempo real (la cámara lenta altera Time.time).</summary>
        private static IEnumerator WaitReal(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }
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

        private static IEnumerator LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            while (SceneManager.GetActiveScene().name != sceneName)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>Espera a que el nombre de la escena activa sea este (carga iniciada por el propio juego).</summary>
        private static IEnumerator WaitForScene(string sceneName, float timeout)
        {
            yield return WaitForReal(() => SceneManager.GetActiveScene().name == sceneName, timeout);
            bool loaded = _ok;
            yield return null;
            yield return null;
            yield return null;
            _ok = loaded;
        }

        private static T Find<T>() where T : Component
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static List<T> FindAll<T>() where T : Component
        {
            List<T> all = new List<T>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                all.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return all;
        }

        private static Transform FindRoot(string name)
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root.transform;
                }
            }

            return null;
        }

        private static bool PlayerFree()
        {
            return _march.CurrentState == _march.IdleState || _march.CurrentState == _march.MoveState;
        }

        private static bool IsOffFrame(Vector3 world)
        {
            Camera camera = Find<Camera>();
            Vector3 view = camera.WorldToViewportPoint(world);
            return view.x < -0.05f || view.x > 1.05f || view.y < -0.05f || view.y > 1.05f;
        }

        private static void PlaceEnemy(TrainingAttacker enemy, Vector2 offset)
        {
            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            Vector2 position = (Vector2)_march.transform.position + offset;
            body.position = position;
            body.linearVelocity = Vector2.zero;
            enemy.transform.position = position;
            Physics2D.SyncTransforms();
        }

        /// <summary>Parry perfecto contra el enemigo, que queda aturdido (vulnerable).</summary>
        private static IEnumerator StunEnemyReady(TrainingAttacker enemy)
        {
            // Parry perfecto y espera (tiempo real) al bloqueo de entrada del Veredicto: listo para rematar o perdonar.
            yield return StunEnemy(enemy);
            yield return WaitReal(_march.MercyData.VerdictInputLock + 0.05f);
        }

        private static IEnumerator StunEnemy(TrainingAttacker enemy)
        {
            yield return WaitForReal(PlayerFree, 3f);
            yield return WaitForReal(() => !_march.Health.IsInvulnerable, 3f);
            PlaceEnemy(enemy, Vector2.left * 1.4f);
            _march.SetFacingDirection(Vector2.left);
            bool parry = _march.TryStartParry();
            if (!parry)
            {
                yield return WaitReal(0.6f);
                parry = _march.TryStartParry();
            }

            enemy.StrikeNow();
            _ok = parry && enemy.IsVulnerable;
        }

        private static void TeleportMarch(Vector2 position)
        {
            _march.Body.position = position;
            _march.transform.position = position;
            _march.Body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        // ------------------------------------------------------------------ Secuencia

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            SetupKeyboard();
            _session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            _loopData = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            _data = AssetDatabase.LoadAssetAtPath<Act1Data>(DevSetup.Act1DataAssetPath);
            _moralityData = AssetDatabase.LoadAssetAtPath<MoralityData>(DevSetup.MoralityDataFolder + "/DefaultMorality.asset");

            bool present = _session != null && _loopData != null && _data != null && _moralityData != null && _keyboard != null;
            Check("datos de sesión, bucle, Acto I y moral cargados y teclado virtual listo", present);
            if (!present)
            {
                yield break;
            }

            _session.ResetForTest();
            Hold();
            yield return null;

            yield return CaseRaidFirstPass();
            yield return CaseFlashback();
            yield return CaseClosing(true, Act1WeightyOutcome.Executed, ClosingMalenAction.Spares);
            yield return CaseRaidSparedPass();
            yield return CaseRaidReloadDecided();
            yield return CaseRaidDeath();
            yield return CaseClosingSpared();
            yield return CaseClosingDebugDefault();
        }

        // ------------------------------------------------------------------ Act1_Raid

        private static IEnumerator LoadRaid()
        {
            yield return LoadScene(_data.RaidSceneName);
            _march = Find<PlayerController>();
            _morality = Find<PlayerMorality>();
            _raid = Find<Act1RaidDirector>();
            _raidExit = Find<SceneExit>();
            Transform commonRoot = FindRoot(DevSetup.RaidCommonEnemyName);
            Transform weightyRoot = FindRoot(DevSetup.RaidWeightyEnemyName);
            _common = commonRoot != null ? commonRoot.GetComponent<TrainingAttacker>() : null;
            _weighty = weightyRoot != null ? weightyRoot.GetComponent<TrainingAttacker>() : null;
            _begging = weightyRoot != null ? weightyRoot.GetComponent<BeggingVisual>() : null;

            if (_common != null) _common.AutoAttack = false;
            if (_weighty != null) _weighty.AutoAttack = false;

            _decisionEvents = 0;
            _lastDecision = Act1WeightyOutcome.None;
            _mercyEvents = 0;
            _slowStart = -1f;
            _slowEnd = -1f;
            if (_raid != null)
            {
                _raid.DecisionMade += outcome =>
                {
                    _decisionEvents++;
                    _lastDecision = outcome;
                };
            }

            if (_march != null)
            {
                _march.MercyDecisionMade += (decision, weight, delta) =>
                {
                    _mercyEvents++;
                    _lastMercy = decision;
                    _lastMercyDelta = delta;
                };
            }

            if (_march != null)
            {
                // La cámara lenta es la del Veredicto de March.
                _march.VerdictStarted += attacker => _slowStart = Time.unscaledTime;
                _march.VerdictEnded += (attacker, outcome) => _slowEnd = Time.unscaledTime;
            }
        }

        private static bool RaidRefsOk()
        {
            return _march != null && _morality != null && _raid != null && _raidExit != null
                && _common != null && _weighty != null && _begging != null;
        }

        private static IEnumerator CaseRaidFirstPass()
        {
            _session.ResetForTest();
            yield return LoadRaid();
            Check("Act1_Raid cargada con March, moral, director, enemigos, súplica y salida", RaidRefsOk());
            if (!RaidRefsOk())
            {
                yield break;
            }

            Check("entrar llama a BeginRaid (incursión activa, botín a 0)",
                _session.RaidActive && _session.RaidsBegun == 1 && _session.RaidScrap == 0);
            Check("primero solo hay un enemigo común: el de peso y la salida están inactivos",
                _common.isActiveAndEnabled && _common.Weight == EnemyWeight.Common
                && !_weighty.gameObject.activeSelf && !_raidExit.gameObject.activeSelf);
            Check("la salida neutra lleva a Act1_Flashback", _raidExit.CurrentTargetSceneName == _data.FlashbackSceneName);
            Check("Act1RaidDirector no muestra texto (sin OnGUI propio)", typeof(Act1RaidDirector).GetMethod("OnGUI",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public) == null);

            int moralBefore = _morality.Value;
            Act1Step stepBefore = _session.Act1Step;

            // Derrotar al común hace aparecer al enemigo con peso tras el retardo.
            _common.Health.Kill();
            Check("al caer el común el de peso aún no ha aparecido", !_weighty.gameObject.activeSelf && !_raid.WeightySpawned);
            float killTime = Time.unscaledTime;
            yield return WaitForReal(() => _weighty.gameObject.activeSelf, _data.WeightySpawnDelay + 3f);
            float spawnDelay = Time.unscaledTime - killTime;
            Check($"el enemigo con peso aparece tras {_data.WeightySpawnDelay:F1}s ({spawnDelay:F2}s)",
                _ok && _raid.WeightySpawned && Mathf.Abs(spawnDelay - _data.WeightySpawnDelay) < 0.5f);
            Check("el enemigo con peso es Weighty", _weighty.Weight == EnemyWeight.Weighty);

            PaleMarks marks = _weighty.GetComponent<PaleMarks>();
            Color marksColor = marks != null ? marks.GetComponentsInChildren<SpriteRenderer>()[1].color : Color.clear;
            bool sameRgb = Mathf.Abs(marksColor.r - _data.HaloColor.r) < 0.01f && Mathf.Abs(marksColor.g - _data.HaloColor.g) < 0.01f
                && Mathf.Abs(marksColor.b - _data.HaloColor.b) < 0.01f;
            Check("marcas pálidas del mismo color que el halo de March (Act1Data.HaloColor)",
                marks != null && marks.MarkCount > 0 && sameRgb && Mathf.Abs(marks.AppliedAlpha - _data.PaleMarkAlpha) < 0.01f);

            // Sin parry no hay súplica.
            yield return WaitReal(0.4f);
            Check("de pie y sin súplica antes del parry", !_begging.IsKneeling && _begging.CurrentScaleFactor > 0.98f);

            // a) No hacer nada: parry perfecto, súplica y cámara lenta de 1 s; el enemigo se recupera y no se registra nada.
            yield return StunEnemy(_weighty);
            bool stunned = _ok;
            Check("el parry perfecto deja al enemigo con peso vulnerable (suplica)", stunned && _weighty.IsVulnerable);
            Check("hay cámara lenta del Veredicto (no pausa)", _march.IsInVerdict && Time.timeScale > 0f && Time.timeScale < 1f);
            yield return WaitForReal(() => _begging.KneelAmount > 0.99f, 1.5f);
            Check($"se arrodilla: el visual se encoge a {_data.KneelScaleY:F2}",
                _ok && _begging.IsKneeling && Mathf.Abs(_begging.CurrentScaleFactor - _data.KneelScaleY) < 0.03f);

            yield return WaitForReal(() => !_weighty.IsVulnerable, 8f);
            Check("sin hacer nada el enemigo se recupera", _ok && !_weighty.IsDead
                && _weighty.CurrentPhase != TrainingAttacker.Phase.Spared);
            yield return WaitForReal(() => !_march.IsInVerdict && _slowEnd >= 0f, 2f);
            float slowDuration = _slowEnd - _slowStart;
            float verdictDuration = _march.MercyData.VerdictDuration;
            Check($"el Veredicto dura {verdictDuration:F1}s reales ({slowDuration:F2}s) y el tiempo se restaura",
                _ok && Mathf.Abs(slowDuration - verdictDuration) < 0.35f && Mathf.Approximately(Time.timeScale, 1f));
            yield return WaitForReal(() => _begging.KneelAmount < 0.01f, 1.5f);
            Check("al recuperarse se levanta", _ok && !_begging.IsKneeling);
            Check("no hacer nada no registra nada ni abre la salida",
                _session.FirstWeightyOutcome == Act1WeightyOutcome.None && _session.Act1Step == stepBefore
                && _decisionEvents == 0 && !_raid.Decided && !_raidExit.gameObject.activeSelf
                && _mercyEvents == 0 && _morality.Value == moralBefore);

            // b) Morir por daño (sin remate ni perdón) tampoco es una decisión: se recupera.
            bool diedByDamage = false;
            _weighty.Health.Died += () => diedByDamage = true;
            _weighty.Health.Kill();
            Check("el de peso cae por daño: aún no hay decisión", diedByDamage && !_raid.Decided);
            yield return WaitForReal(() => !_weighty.IsDead, 2f);
            Check("sin remate ni perdón explícito el enemigo se recupera entero y el encuentro sigue",
                _ok && _weighty.Health.Current >= _weighty.Health.Max - 0.01f && _session.FirstWeightyOutcome == Act1WeightyOutcome.None
                && !_raid.Decided && !_raidExit.gameObject.activeSelf);

            // c) Rematar: se registra Executed y se abre la salida.
            yield return WaitForReal(() => !_march.Health.IsInvulnerable, 3f);
            _weighty.AutoAttack = false;
            yield return StunEnemyReady(_weighty);
            Check("segundo parry perfecto vuelve a dejarlo vulnerable y abre el Veredicto", _ok && _march.IsInVerdict);
            int before = _morality.Value;
            bool executed = _march.TryExecute();
            Check("rematar al enemigo con peso", executed && _weighty.IsDead);
            Check("remate: se registra Executed y el acto pasa a WeightyDecided",
                _session.FirstWeightyOutcome == Act1WeightyOutcome.Executed && _session.Act1Step == Act1Step.WeightyDecided
                && _decisionEvents == 1 && _lastDecision == Act1WeightyOutcome.Executed && _raid.Decided);
            Check("remate: la moral se aplica como siempre (peso)",
                _lastMercy == MercyDecision.Execute && _lastMercyDelta == _moralityData.WeightyExecuteDelta
                && _morality.Value == before + _lastMercyDelta);
            Check("remate: la cámara lenta termina al resolverse", !_march.IsInVerdict && Mathf.Approximately(Time.timeScale, 1f));
            Check("tras decidir se activa el disparador neutro hacia el flashback",
                _raidExit.gameObject.activeSelf && _raid.ExitActive && _raidExit.CurrentTargetSceneName == _data.FlashbackSceneName);

            // d) Cruzar el disparador: la chatarra pasa al alijo y se carga el flashback.
            _session.AddRaidScrap(3);
            int stash = _session.CampStash;
            TeleportMarch(_raidExit.transform.position);
            yield return WaitForScene(_data.FlashbackSceneName, _loopData.FadeDuration + 8f);
            Check("cruzar el disparador carga Act1_Flashback", _ok);
            Check("la chatarra de la incursión pasa al alijo (EndRaidAlive) como en una salida normal",
                _session.CampStash >= stash + 3 && _session.RaidScrap == 0 && !_session.RaidActive);
        }

        private static IEnumerator CaseRaidSparedPass()
        {
            // Segunda pasada: perdonar registra Spared.
            _session.ResetForTest();
            yield return LoadRaid();
            if (!RaidRefsOk())
            {
                Check("Act1_Raid (segunda pasada) cargada", false);
                yield break;
            }

            Check("segunda pasada: sesión limpia al empezar", _session.FirstWeightyOutcome == Act1WeightyOutcome.None
                && _session.Act1Step == Act1Step.NotStarted);
            _raid.SpawnWeighty();
            Check("el enemigo con peso aparece", _weighty.gameObject.activeSelf);
            yield return StunEnemyReady(_weighty);
            Check("parry perfecto: suplica con cámara lenta", _ok && _march.IsInVerdict && _begging.IsKneeling);

            int before = _morality.Value;
            bool spared = _march.TrySpare();
            Check("perdonar al enemigo con peso", spared && _weighty.CurrentPhase == TrainingAttacker.Phase.Spared);
            Check("perdón: se registra Spared y el acto pasa a WeightyDecided",
                _session.FirstWeightyOutcome == Act1WeightyOutcome.Spared && _session.Act1Step == Act1Step.WeightyDecided
                && _decisionEvents == 1 && _lastDecision == Act1WeightyOutcome.Spared);
            Check("perdón: la moral se aplica como siempre (peso)",
                _lastMercy == MercyDecision.Spare && _lastMercyDelta == _moralityData.WeightySpareDelta
                && _morality.Value == before + _lastMercyDelta);
            Check("perdón: se abre la salida hacia el flashback", _raidExit.gameObject.activeSelf);

            // Solo cuenta la primera decisión.
            Check("RecordFirstWeightyOutcome posterior no cambia el resultado",
                !_session.RecordFirstWeightyOutcome(Act1WeightyOutcome.Executed)
                && _session.FirstWeightyOutcome == Act1WeightyOutcome.Spared);
        }

        private static IEnumerator CaseRaidReloadDecided()
        {
            _session.ResetForTest();
            _session.RecordFirstWeightyOutcome(Act1WeightyOutcome.Spared);
            _session.AdvanceAct1(Act1Step.WeightyDecided);
            yield return LoadRaid();
            if (!RaidRefsOk())
            {
                Check("Act1_Raid (recarga tras decidir) cargada", false);
                yield break;
            }

            Check("recarga con WeightyDecided: el disparador al flashback está activo desde el inicio",
                _raidExit.gameObject.activeSelf && _raid.ExitActive && _raid.Decided);
            Check("recarga con WeightyDecided: el enemigo con peso no aparece", !_weighty.gameObject.activeSelf);
            Check("recarga: sigue habiendo un enemigo común", _common.isActiveAndEnabled);

            _common.Health.Kill();
            yield return WaitReal(_data.WeightySpawnDelay + 1.5f);
            Check("recarga: ni siquiera al caer el común aparece el de peso", !_weighty.gameObject.activeSelf && !_raid.WeightySpawned);
            Check("recarga: no se vuelve a registrar nada", _decisionEvents == 0
                && _session.FirstWeightyOutcome == Act1WeightyOutcome.Spared && _session.Act1Step == Act1Step.WeightyDecided);

            // La salida sigue llevando al flashback.
            TeleportMarch(_raidExit.transform.position);
            yield return WaitForScene(_data.FlashbackSceneName, _loopData.FadeDuration + 8f);
            Check("recarga: el disparador lleva al flashback", _ok);
        }

        private static IEnumerator CaseRaidDeath()
        {
            _session.ResetForTest();
            yield return LoadRaid();
            if (!RaidRefsOk())
            {
                Check("Act1_Raid (muerte) cargada", false);
                yield break;
            }

            _session.AddRaidScrap(4);
            _march.Health.Kill();
            yield return WaitForScene(CampSceneName, _loopData.DeathDelay + _loopData.DragDuration + _loopData.FadeDuration + 14f);
            Check("morir antes de decidir lleva a Camp (RaidDeathLoop)", _ok);

            CampArrival arrival = Find<CampArrival>();
            Act1CampRouter router = Find<Act1CampRouter>();
            SceneExit exit = Find<SceneExit>();
            Check("llegada a Camp por rescate", arrival != null && arrival.ArrivedByRescue);
            Check("el acto sigue sin decidir: la salida de Camp vuelve a Act1_Raid",
                _session.Act1Step < Act1Step.WeightyDecided && _session.FirstWeightyOutcome == Act1WeightyOutcome.None
                && router != null && exit != null && exit.CurrentTargetSceneName == _data.RaidSceneName);
        }

        // ------------------------------------------------------------------ Act1_Flashback

        private static IEnumerator FlashbackRefs()
        {
            _march = Find<PlayerController>();
            _flash = Find<FlashbackDirector>();
            _malen = Find<MalenAlly>();
            FlashEnemies.Clear();
            FlashEnemies.AddRange(FindAll<TrainingAttacker>());
            foreach (TrainingAttacker enemy in FlashEnemies)
            {
                // Los enemigos no atacan: así March sobrevive de forma estable mientras se comprueba lo demás.
                enemy.AutoAttack = false;
            }

            _lastMercyDelta = 0;
            _mercyEvents = 0;
            if (_march != null)
            {
                _march.MercyDecisionMade += (decision, weight, delta) =>
                {
                    _mercyEvents++;
                    _lastMercy = decision;
                    _lastMercyDelta = delta;
                };
            }

            MalenAttackTimes.Clear();
            _parryStartedSeen = false;
            _parryDeflectedSeen = false;
            if (_malen != null)
            {
                _malen.Attacked += enemy => MalenAttackTimes.Add(Time.time);
                _malen.ParryStarted += () =>
                {
                    _parryStartedSeen = true;
                    _parryStartColor = _malen.CurrentColor;
                    _parryStartTime = Time.time;
                };
                _malen.ParryDeflected += () =>
                {
                    _parryDeflectedSeen = true;
                    _parryDeflectColor = _malen.CurrentColor;
                };
            }

            yield return null;
        }

        private static IEnumerator CaseFlashback()
        {
            // Se llega desde la incursión (cruzando el disparador): comprobamos que hemos aterrizado en el flashback.
            Check("el flashback está cargado tras cruzar el disparador", SceneManager.GetActiveScene().name == _data.FlashbackSceneName);
            yield return FlashbackRefs();
            bool present = _march != null && _flash != null && _malen != null && FlashEnemies.Count == 3;
            Check("flashback: March, director, Malen y tres enemigos presentes", present);
            if (!present)
            {
                yield break;
            }

            _session.TryGetMorality(out int moralBefore);
            int stashBefore = _session.CampStash;
            Act1Step stepBefore = _session.Act1Step;

            Light2D tint = Find<Light2D>();
            Check("flashback: Kip no está", Find<KipCompanion>() == null);
            Check("flashback: sin PlayerMorality en la escena (la moral no puede cambiar)", Find<PlayerMorality>() == null);
            Check("flashback: tinte global distinto al presente, aplicado desde Act1Data",
                tint != null && tint.lightType == Light2D.LightType.Global && tint.color == _data.FlashbackTintColor
                && Mathf.Approximately(tint.intensity, _data.FlashbackTintIntensity));
            Check("flashback: enemigos comunes", FlashEnemies.TrueForAll(e => e.Weight == EnemyWeight.Common));
            Check("flashback: Malen con marcas pálidas más leves que en el presente",
                _malen.Marks != null && Mathf.Abs(_malen.Marks.AppliedAlpha - _data.PaleMarkAlpha * _data.MalenFlashbackMarksFactor) < 0.01f
                && _malen.Marks.AppliedAlpha < _data.PaleMarkAlpha);

            // Malen: se mueve hacia el enemigo más cercano, lo daña periódicamente y hace el mismo parry que March.
            Vector2 malenStart = _malen.transform.position;
            TrainingAttacker nearest = NearestEnemyTo(malenStart);
            float startDistance = Vector2.Distance(malenStart, nearest.transform.position);
            yield return WaitReal(0.8f);
            float laterDistance = Vector2.Distance(_malen.transform.position, nearest.transform.position);
            Check($"Malen avanza hacia el enemigo más cercano ({startDistance:F1} -> {laterDistance:F1})", laterDistance < startDistance - 0.5f);

            PlayerFeedbackTint marchTint = _march.GetComponent<PlayerFeedbackTint>();
            yield return WaitForReal(() => _malen.AttackCount >= 2 && _parryDeflectedSeen, 25f);
            Check("Malen daña a un enemigo de forma periódica", _malen.AttackCount >= 2 && MalenAttackTimes.Count >= 2);
            if (MalenAttackTimes.Count >= 2)
            {
                float interval = MalenAttackTimes[1] - MalenAttackTimes[0];
                Check($"el intervalo entre golpes de Malen es el de los datos ({interval:F2}s)",
                    interval >= _data.MalenAttackInterval - 0.1f && interval < _data.MalenAttackInterval + 1f);
            }

            bool damaged = false;
            foreach (TrainingAttacker enemy in FlashEnemies)
            {
                damaged |= enemy.DamageTaken >= _data.MalenAttackDamage - 0.01f;
            }

            Check("el daño de Malen se aplica al enemigo (Act1Data.MalenAttackDamage)", damaged);
            Check("Malen hace su parry visible ella sola (ciclo automático)", _parryStartedSeen && _parryDeflectedSeen && _malen.ParryCount >= 1);
            Check("parry de Malen: ventana con el color de la ventana de parry de March",
                _parryStartColor == marchTint.ParryWindowColor);
            Check("parry de Malen: destello con el color del parry perfecto de March",
                _parryDeflectColor == marchTint.DeflectFlashColor);
            yield return WaitReal(_march.ParryData.TotalParryDuration + 0.25f);
            Check("tras el parry Malen vuelve a su color", !_malen.IsParrying && _malen.CurrentColor != marchTint.ParryWindowColor
                && _malen.CurrentColor != marchTint.ParryRecoveryColor);

            // Pedir un parry explícito también funciona (misma secuencia).
            _parryStartedSeen = false;
            _parryDeflectedSeen = false;
            Check("Malen acepta un parry explícito", _malen.TryParryNow());
            yield return WaitForReal(() => _parryDeflectedSeen, 2f);
            Check("parry explícito: ventana y destello idénticos a los de March",
                _ok && _parryStartColor == marchTint.ParryWindowColor && _parryDeflectColor == marchTint.DeflectFlashColor);
            yield return WaitForReal(() => !_malen.IsParrying, 2f);

            // La moral no cambia ni rematando ni perdonando.
            int mercyBefore = _mercyEvents;
            TrainingAttacker first = LeastDamagedEnemy(null);
            yield return StunEnemyReady(first);
            bool stunned = _ok;
            bool executed = stunned && _march.TryExecute();
            Check("flashback: March puede rematar con los mismos controles", executed && first.IsDead);
            Check("flashback: rematar no mueve la moral (delta 0, sin PlayerMorality)",
                _mercyEvents == mercyBefore + 1 && _lastMercy == MercyDecision.Execute && _lastMercyDelta == 0);

            yield return WaitForReal(PlayerFree, 3f);
            TrainingAttacker second = LeastDamagedEnemy(first);
            yield return StunEnemyReady(second);
            bool spared = _ok && _march.TrySpare();
            Check("flashback: March puede perdonar con los mismos controles",
                spared && second.CurrentPhase == TrainingAttacker.Phase.Spared);
            Check("flashback: perdonar no mueve la moral (delta 0)",
                _mercyEvents == mercyBefore + 2 && _lastMercy == MercyDecision.Spare && _lastMercyDelta == 0);
            _session.TryGetMorality(out int moralAfter);
            Check("flashback: la moral guardada en la sesión es la misma", moralAfter == moralBefore);
            Check("flashback: dos enemigos vencidos, el acto sigue sin acabar",
                _flash.DefeatedCount == 2 && !_flash.IsEnding && _session.Act1Step == stepBefore);

            // Morir reinicia el flashback (recarga de su propia escena) sin pérdida de chatarra.
            FlashbackDirector oldDirector = _flash;
            _march.Health.Kill();
            Check("flashback: al caer March se programa el reinicio", _flash.Restarting && !_flash.Won);
            yield return WaitForReal(() =>
            {
                FlashbackDirector now = Find<FlashbackDirector>();
                return now != null && now != oldDirector;
            }, _data.FlashbackRestartDelay + _loopData.FadeDuration + 8f);
            Check("flashback: se recarga su propia escena", _ok && SceneManager.GetActiveScene().name == _data.FlashbackSceneName);
            yield return FlashbackRefs();
            _session.TryGetMorality(out int moralReload);
            Check("flashback tras morir: todos los enemigos vuelven y March está entero",
                FlashEnemies.Count == 3 && _flash.DefeatedCount == 0 && !_flash.IsEnding
                && Mathf.Approximately(_march.Health.Current, _march.Health.Max));
            Check("flashback tras morir: sin pérdida de chatarra ni de progreso ni de moral",
                _session.CampStash == stashBefore && _session.RaidScrap == 0 && _session.Act1Step == stepBefore
                && moralReload == moralBefore);

            // Vencer a todos: FlashbackDone, fundido y carga del cierre.
            foreach (TrainingAttacker enemy in FlashEnemies)
            {
                enemy.Health.Kill();
            }

            Check("flashback: al vencer a todos se gana", _flash.Won && _flash.DefeatedCount == 3);
            yield return WaitForReal(() => _session.Act1Step == Act1Step.FlashbackDone, _data.FlashbackVictoryDelay + 3f);
            Check("flashback: AdvanceAct1(FlashbackDone)", _ok);
            yield return WaitForScene(_data.ClosingSceneName, _loopData.FadeDuration + 8f);
            Check("flashback: se carga Act1_Closing tras el fundido", _ok);
        }

        private static TrainingAttacker NearestEnemyTo(Vector2 position)
        {
            TrainingAttacker best = null;
            float bestSqr = float.PositiveInfinity;
            foreach (TrainingAttacker enemy in FlashEnemies)
            {
                float sqr = ((Vector2)enemy.transform.position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = enemy;
                }
            }

            return best;
        }

        /// <summary>El enemigo vivo con menos daño recibido (el de Malen suele ser otro).</summary>
        private static TrainingAttacker LeastDamagedEnemy(TrainingAttacker exclude)
        {
            TrainingAttacker best = null;
            foreach (TrainingAttacker enemy in FlashEnemies)
            {
                if (enemy == exclude || enemy.IsDead || enemy.CurrentPhase == TrainingAttacker.Phase.Spared)
                {
                    continue;
                }

                if (best == null || enemy.DamageTaken < best.DamageTaken)
                {
                    best = enemy;
                }
            }

            return best;
        }

        // ------------------------------------------------------------------ Act1_Closing

        private static void ClosingRefs()
        {
            _march = Find<PlayerController>();
            _closing = Find<Act1ClosingDirector>();
            _kip = Find<KipCompanion>();
            List<ClosingSubtitle> texts = FindAll<ClosingSubtitle>();
            _subtitle = null;
            _endCard = null;
            foreach (ClosingSubtitle text in texts)
            {
                if (text.name == DevSetup.ClosingSubtitleName) _subtitle = text;
                if (text.name == DevSetup.ClosingEndCardName) _endCard = text;
            }

            _kipReactions = 0;
            _subtitleShown = -1f;
            _subtitleHidden = -1f;
            ClosingPhases.Clear();
            if (_kip != null)
            {
                _kip.Reacted += (decision, weight) => _kipReactions++;
            }

            if (_subtitle != null)
            {
                _subtitle.Shown += text => _subtitleShown = Time.unscaledTime;
                _subtitle.Hidden += () => _subtitleHidden = Time.unscaledTime;
            }

            if (_closing != null)
            {
                _closing.PhaseChanged += phase => ClosingPhases.Add(phase);
            }
        }

        private static bool ClosingRefsOk()
        {
            return _march != null && _closing != null && _kip != null && _subtitle != null && _endCard != null;
        }

        /// <summary>Camina con el teclado virtual hasta que el cierre bloquea a March y comprueba el bloqueo.</summary>
        private static IEnumerator ApproachAndLock()
        {
            Check("cierre: March empieza con control libre y el cierre sin disparar",
                _closing.Phase == ClosingPhase.Approach && !_closing.InputLocked && _march.Input.enabled);
            Check("cierre: Kip acompaña a March", Vector2.Distance(_kip.transform.position, _march.transform.position) < 4f);

            Vector2 start = _march.transform.position;
            Hold(Key.D);
            yield return WaitReal(0.4f);
            Check("cierre: antes de la zona March se mueve con D",
                ((Vector2)_march.transform.position - start).x > 0.5f && _closing.Phase == ClosingPhase.Approach);

            yield return WaitForReal(() => _closing.Phase != ClosingPhase.Approach, 12f);
            Check("cierre: al acercarse a la zona el input de March queda bloqueado",
                _ok && _closing.InputLocked && !_march.Input.enabled);
            float distance = Vector2.Distance(_march.transform.position, _closing.ZonePosition);
            Check($"cierre: el bloqueo ocurre a la distancia de Act1Data ({distance:F1})",
                distance <= _data.ClosingTriggerDistance + 0.6f);

            // La tecla D sigue pulsada: con el input bloqueado March no se mueve.
            yield return WaitReal(0.15f);
            Vector2 lockedAt = _march.transform.position;
            yield return WaitReal(0.6f);
            Check("cierre: con D pulsada March no se mueve estando bloqueado",
                Vector2.Distance(lockedAt, _march.transform.position) < 0.05f && _march.MoveInput.sqrMagnitude < 0.0001f);
            Hold();
        }

        private static IEnumerator CaseClosing(bool arrivedFromFlashback, Act1WeightyOutcome outcome, ClosingMalenAction expected)
        {
            if (arrivedFromFlashback)
            {
                Check("el cierre se alcanza desde el flashback con FlashbackDone",
                    SceneManager.GetActiveScene().name == _data.ClosingSceneName && _session.Act1Step == Act1Step.FlashbackDone);
            }

            ClosingRefs();
            Check("Act1_Closing cargada con March, Kip, director y textos", ClosingRefsOk());
            if (!ClosingRefsOk())
            {
                yield break;
            }

            yield return ApproachAndLock();
            yield return RunClosingSequence(outcome, expected);
        }

        private static IEnumerator RunClosingSequence(Act1WeightyOutcome outcome, ClosingMalenAction expected)
        {
            Transform malen = FindRoot(DevSetup.ClosingMalenName);
            Transform person = FindRoot(DevSetup.ClosingPersonName);
            BeggingVisual personKneel = person.GetComponent<BeggingVisual>();
            Check("cierre: la persona quemada está arrodillada", personKneel.IsKneeling);
            Check("cierre: Malen y la persona llevan marcas pálidas",
                malen.GetComponent<PaleMarks>().AppliedAlpha > 0f && person.GetComponent<PaleMarks>().AppliedAlpha > 0f);
            Check("cierre: la figura de Malen no ofrece unirse (sin textos de diálogo antes de la línea)",
                !_subtitle.IsVisible && !_endCard.IsVisible);

            yield return WaitForReal(() => _closing.Phase >= ClosingPhase.MalenActs, 6f);
            Check($"cierre: el resultado usado es el del jugador ({outcome})",
                _ok && _closing.ResolvedOutcome == outcome && !_closing.UsedDebugOutcome);
            Check($"cierre: Malen hace lo CONTRARIO ({expected})", _closing.MalenAction == expected);

            if (expected == ClosingMalenAction.Executes)
            {
                yield return WaitForReal(() => _closing.PersonFallen, 8f);
                SpriteRenderer personRenderer = person.GetComponentInChildren<SpriteRenderer>();
                Check("cierre: Malen la remata, la figura cae y se desvanece",
                    _ok && !_closing.PersonLeft && personRenderer.color.a < 0.5f
                    && Mathf.Abs(Mathf.DeltaAngle(personRenderer.transform.localEulerAngles.z, 90f)) < 5f);
            }
            else
            {
                yield return WaitForReal(() => _closing.PersonLeft, 15f);
                Check("cierre: Malen la perdona, se levanta y se va fuera de cuadro",
                    _ok && !_closing.PersonFallen && !personKneel.IsKneeling && IsOffFrame(person.position));
            }

            yield return WaitForReal(() => _subtitle.CurrentText.Length > 0, 8f);
            Check("cierre: aparece la línea de Malen EXACTA", _ok
                && _subtitle.CurrentText == "¿Todavía te acuerdas de cómo tosía al final?"
                && _subtitle.CurrentText == _data.MalenClosingLine && _closing.Phase == ClosingPhase.Subtitle);

            yield return WaitForReal(() => !_subtitle.IsVisible, _data.SubtitleDuration + 2f);
            float shownFor = _subtitleHidden - _subtitleShown;
            Check($"cierre: la línea dura lo configurado ({shownFor:F1}s)", _ok && Mathf.Abs(shownFor - _data.SubtitleDuration) < 0.6f);

            // Malen se va caminando sin acercarse a March; Kip no reacciona.
            yield return WaitForReal(() => _closing.Phase == ClosingPhase.MalenLeaves, 3f);
            float minDistance = float.PositiveInfinity;
            float end = Time.unscaledTime + 25f;
            while (!_closing.MalenLeft && Time.unscaledTime < end)
            {
                minDistance = Mathf.Min(minDistance, Vector2.Distance(malen.position, _march.transform.position));
                yield return null;
            }

            Check("cierre: Malen se va caminando fuera de cuadro", _closing.MalenLeft && IsOffFrame(malen.position));
            Check("cierre: Malen no se acerca a March ni ofrece unirse", minDistance >= 1.5f);
            Check("cierre: Kip no reacciona", _kipReactions == 0 && _kip.State != KipState.React);

            yield return WaitForReal(() => _endCard.CurrentText.Length > 0, 6f);
            Check("cierre: aparece «Fin del Acto I»", _ok && _endCard.CurrentText == "Fin del Acto I"
                && _endCard.CurrentText == _data.EndCardText && _closing.Phase == ClosingPhase.EndCard && !_subtitle.IsVisible);

            yield return WaitForReal(() => _session.Act1Step == Act1Step.Closed, _data.EndCardDuration + 3f);
            Check("cierre: AdvanceAct1(Closed)", _ok);
            yield return WaitForScene(CampSceneName, _loopData.FadeDuration + 8f);
            Check("cierre: tras el fundido se carga Camp", _ok);

            CampArrival arrival = Find<CampArrival>();
            SceneExit exit = Find<SceneExit>();
            PlayerController campMarch = Find<PlayerController>();
            Check("Camp tras el cierre: llegada normal, sin rescate ni apertura ni pérdida",
                arrival != null && !arrival.ArrivedByRescue && !arrival.ArrivedAfterAct1Opening && !arrival.LastArrivalWasOpening
                && !campMarch.IsDowned && _session.LastDeathLoss == 0 && string.IsNullOrEmpty(arrival.CurrentMessage));
            Act2Data act2Data = AssetDatabase.LoadAssetAtPath<Act2Data>(DevSetup.Act2DataAssetPath);
            Check("Camp tras el cierre: con el Acto I cerrado la salida lleva a Act2_Grieta",
                _session.Act1Step == Act1Step.Closed && exit != null && act2Data != null
                && exit.CurrentTargetSceneName == act2Data.GrietaSceneName);
            Check("el cierre pasa por todas las fases en orden", PhasesInOrder());
        }

        private static bool PhasesInOrder()
        {
            ClosingPhase[] expected =
            {
                ClosingPhase.Locked, ClosingPhase.MalenActs, ClosingPhase.Subtitle, ClosingPhase.MalenLeaves,
                ClosingPhase.EndCard, ClosingPhase.Closing
            };

            if (ClosingPhases.Count != expected.Length)
            {
                return false;
            }

            for (int i = 0; i < expected.Length; i++)
            {
                if (ClosingPhases[i] != expected[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static IEnumerator CaseClosingSpared()
        {
            // El jugador perdonó: Malen la remata.
            _session.ResetForTest();
            _session.RecordFirstWeightyOutcome(Act1WeightyOutcome.Spared);
            _session.AdvanceAct1(Act1Step.FlashbackDone);
            yield return LoadScene(_data.ClosingSceneName);
            yield return CaseClosing(false, Act1WeightyOutcome.Spared, ClosingMalenAction.Executes);
        }

        private static IEnumerator CaseClosingDebugDefault()
        {
            // Escena abierta directamente: sin resultado registrado se usa el valor de depuración de Act1Data.
            _session.ResetForTest();
            yield return LoadScene(_data.ClosingSceneName);
            ClosingRefs();
            if (!ClosingRefsOk())
            {
                Check("Act1_Closing (depuración) cargada", false);
                yield break;
            }

            Check("depuración: sin decisión previa no hay resultado registrado",
                _session.FirstWeightyOutcome == Act1WeightyOutcome.None);
            TeleportMarch((Vector2)_closing.ZonePosition + Vector2.left * 2f);
            yield return WaitForReal(() => _closing.Phase >= ClosingPhase.MalenActs, 10f);
            Check("depuración: se usa el valor por defecto de Act1Data",
                _ok && _closing.UsedDebugOutcome && _closing.ResolvedOutcome == _data.DebugDefaultOutcome);
            ClosingMalenAction expectedAction = _data.DebugDefaultOutcome == Act1WeightyOutcome.Executed
                ? ClosingMalenAction.Spares
                : ClosingMalenAction.Executes;
            Check("depuración: Malen hace lo contrario del valor por defecto", _closing.MalenAction == expectedAction);
            Check("depuración: la sesión no se ensucia con el valor de depuración",
                _session.FirstWeightyOutcome == Act1WeightyOutcome.None);
        }
    }
}

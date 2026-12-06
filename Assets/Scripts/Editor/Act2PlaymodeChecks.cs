using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del Acto II: incursiones de la Grieta (perdonar) y del Monasterio (rematar), revivir al
    /// enemigo con peso sin decisión, escena de Malen (compuerta, línea, reinicio por muerte), revelación en dos
    /// tiempos y enrutado del campamento. El combate se dirige por la API pública (TryStartParry, StrikeNow,
    /// TryExecute, TrySpare) y el movimiento teletransportando a March/Malen, así que no depende del foco de la
    /// ventana. Para no esperar tiempos reales largos, las escenas de Malen y la revelación usan una COPIA en
    /// memoria de Act2Data con valores acelerados (los assets nunca se modifican).
    /// </summary>
    public static class Act2PlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.Act2Play.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.Act2Play.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.Act2Play.PendingEnter";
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

        private static RunSession _session;
        private static CampLoopData _loopData;
        private static Act1Data _act1Data;
        private static Act2Data _data;
        private static MoralityData _moralityData;

        private static PlayerController _march;
        private static PlayerMorality _morality;
        private static Act2RaidDirector _raid;
        private static TrainingAttacker _weighty;
        private static readonly List<TrainingAttacker> Commons = new List<TrainingAttacker>();
        private static SceneExit _exit;
        private static ClosingSubtitle _nameSubtitle;
        private static int _decisionEvents;
        private static MercyDecision _lastDecision;
        private static int _mercyEvents;
        private static MercyDecision _lastMercy;
        private static int _lastMercyDelta;
        private static float _slowStart;
        private static float _slowEnd;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.Act2GrietaScenePath, OpenSceneMode.Single);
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
            Time.timeScale = 1f;

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[Act2Checks] Fallos (act2 playmode): {_failures}");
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
            Debug.Log($"[Act2Checks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        // ------------------------------------------------------------------ Utilidades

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

        private static T OnRoot<T>(string name) where T : Component
        {
            Transform root = FindRoot(name);
            return root != null ? root.GetComponent<T>() : null;
        }

        private static bool PlayerFree()
        {
            return _march.CurrentState == _march.IdleState || _march.CurrentState == _march.MoveState;
        }

        private static void TeleportMarch(Vector2 position)
        {
            _march.Body.position = position;
            _march.transform.position = position;
            _march.Body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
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

        /// <summary>Copia en memoria de Act2Data con tiempos cortos, asignada al campo "data" del director.</summary>
        private static void UseFastData(Component director)
        {
            Act2Data fast = UnityEngine.Object.Instantiate(_data);
            SerializedObject so = new SerializedObject(fast);
            so.FindProperty("gateCloseDuration").floatValue = 0.6f;
            so.FindProperty("woundedCrawlSpeed").floatValue = 3f;
            so.FindProperty("malenLinePause").floatValue = 0.2f;
            so.FindProperty("malenSubtitleDuration").floatValue = 0.6f;
            so.FindProperty("malenEndDelay").floatValue = 0.3f;
            so.FindProperty("malenRestartDelay").floatValue = 0.3f;
            so.FindProperty("correctionPauseBefore").floatValue = 0.2f;
            so.FindProperty("correctionLineDuration").floatValue = 0.4f;
            so.FindProperty("correctionLineGap").floatValue = 0.1f;
            so.FindProperty("visionFadeDuration").floatValue = 0.2f;
            so.FindProperty("tessaHideDuration").floatValue = 0.2f;
            so.FindProperty("visionEndHold").floatValue = 0.3f;
            so.FindProperty("endCardDuration").floatValue = 0.6f;
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject directorSo = new SerializedObject(director);
            directorSo.FindProperty("data").objectReferenceValue = fast;
            directorSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ResetSession(Act2Step step, bool closeAct1 = true)
        {
            _session.ResetForTest();
            if (closeAct1)
            {
                _session.AdvanceAct1(Act1Step.Closed);
            }

            if (step != Act2Step.NotStarted)
            {
                _session.AdvanceAct2(step);
            }
        }

        // ------------------------------------------------------------------ Secuencia

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            _session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            _loopData = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            _act1Data = AssetDatabase.LoadAssetAtPath<Act1Data>(DevSetup.Act1DataAssetPath);
            _data = AssetDatabase.LoadAssetAtPath<Act2Data>(DevSetup.Act2DataAssetPath);
            _moralityData = AssetDatabase.LoadAssetAtPath<MoralityData>(DevSetup.MoralityDataFolder + "/DefaultMorality.asset");

            bool present = _session != null && _loopData != null && _act1Data != null && _data != null && _moralityData != null;
            Check("datos de sesión, bucle, Acto I, Acto II y moral cargados", present);
            if (!present)
            {
                yield break;
            }

            yield return CaseRaid(DevSetup.Act2GrietaScenePath, DevSetup.Act2GrietaPrefix, Act2Step.NotStarted,
                Act2Step.GrietaDecided, true);
            yield return CaseRaid(DevSetup.Act2MonasteryScenePath, DevSetup.Act2MonasteryPrefix, Act2Step.MalenSceneDone,
                Act2Step.MonasteryDecided, false);
            yield return CaseRevive();
            yield return CaseMalenRestart();
            yield return CaseMalen();
            yield return CaseRevelation();
            yield return CaseCampRouter();
        }

        // ------------------------------------------------------------------ Incursiones (casos 1 y 2)

        private static IEnumerator LoadRaid(string scenePath, string prefix)
        {
            yield return LoadScene(System.IO.Path.GetFileNameWithoutExtension(scenePath));
            _march = Find<PlayerController>();
            _morality = Find<PlayerMorality>();
            _raid = Find<Act2RaidDirector>();
            _exit = OnRoot<SceneExit>(prefix + "Exit");
            _weighty = OnRoot<TrainingAttacker>(prefix + "WeightyEnemy");
            _nameSubtitle = OnRoot<ClosingSubtitle>(prefix + "NameSubtitle");

            Commons.Clear();
            foreach (TrainingAttacker attacker in FindAll<TrainingAttacker>())
            {
                attacker.AutoAttack = false;
                if (attacker != _weighty)
                {
                    Commons.Add(attacker);
                }
            }

            _decisionEvents = 0;
            _mercyEvents = 0;
            _slowStart = -1f;
            _slowEnd = -1f;
            if (_raid != null)
            {
                _raid.DecisionMade += decision =>
                {
                    _decisionEvents++;
                    _lastDecision = decision;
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
            return _march != null && _morality != null && _raid != null && _exit != null
                && _weighty != null && _nameSubtitle != null && Commons.Count == 3;
        }

        private static IEnumerator CaseRaid(string scenePath, string prefix, Act2Step startStep, Act2Step doneStep, bool spare)
        {
            string label = prefix.TrimEnd('_');
            ResetSession(startStep);
            yield return LoadRaid(scenePath, prefix);
            Check($"{label}: escena cargada con March, moral, director, enemigos, nombre y salida", RaidRefsOk());
            if (!RaidRefsOk())
            {
                yield break;
            }

            Act2RaidZoneData zone = _raid.Zone;
            Check($"{label}: entrar llama a BeginRaid y el enemigo con peso y la salida empiezan ocultos",
                _session.RaidActive && _session.RaidsBegun == 1 && !_weighty.gameObject.activeSelf && !_exit.gameObject.activeSelf);
            Check($"{label}: la salida lleva a {zone.NextSceneName}", _exit.CurrentTargetSceneName == zone.NextSceneName);
            Check($"{label}: hay 3 comunes sin vencer", _raid.CommonCount == 3 && _raid.DefeatedCommons == 0);

            // El enemigo con peso solo aparece al caer TODOS los comunes.
            Commons[0].Health.Kill();
            Commons[1].Health.Kill();
            yield return WaitReal(zone.WeightySpawnDelay + 0.6f);
            Check($"{label}: con dos comunes caídos el de peso aún no aparece", !_raid.WeightySpawned && _raid.DefeatedCommons == 2);
            Commons[2].Health.Kill();
            float killTime = Time.unscaledTime;
            yield return WaitForReal(() => _weighty.gameObject.activeSelf, zone.WeightySpawnDelay + 3f);
            float spawnDelay = Time.unscaledTime - killTime;
            Check($"{label}: aparece tras {zone.WeightySpawnDelay:F1}s ({spawnDelay:F2}s)",
                _ok && _raid.WeightySpawned && Mathf.Abs(spawnDelay - zone.WeightySpawnDelay) < 0.5f
                && _weighty.Weight == EnemyWeight.Weighty);
            Check($"{label}: se muestra su nombre «{zone.WeightyName}»", _nameSubtitle.CurrentText == zone.WeightyName);

            // Primer parry: Veredicto de cámara lenta (1.2 s reales), sin decidir.
            PlayerMercyData mercy = _march.MercyData;
            yield return StunEnemy(_weighty);
            Check($"{label}: parry perfecto deja vulnerable y hay cámara lenta a escala {mercy.VerdictTimeScale:F1}",
                _ok && _march.IsInVerdict && Mathf.Abs(Time.timeScale - mercy.VerdictTimeScale) < 0.06f);
            yield return WaitForReal(() => !_march.IsInVerdict && _slowEnd >= 0f, 2.5f);
            float slowDuration = _slowEnd - _slowStart;
            Check($"{label}: el Veredicto dura ~{mercy.VerdictDuration:F1}s reales ({slowDuration:F2}s) y el tiempo vuelve a 1",
                _ok && Mathf.Abs(slowDuration - mercy.VerdictDuration) < 0.35f && Mathf.Approximately(Time.timeScale, 1f));
            yield return WaitForReal(() => !_weighty.IsVulnerable, 8f);
            Check($"{label}: sin decidir no se registra nada y la salida sigue cerrada",
                _ok && _decisionEvents == 0 && !_raid.Decided && _session.Act2Step == startStep && !_exit.gameObject.activeSelf);

            // Segundo parry: decisión.
            yield return StunEnemyReady(_weighty);
            Check($"{label}: segundo parry perfecto", _ok && _march.IsInVerdict);
            int before = _morality.Value;
            bool resolved = spare ? _march.TrySpare() : _march.TryExecute();
            MercyDecision expected = spare ? MercyDecision.Spare : MercyDecision.Execute;
            int expectedDelta = spare ? _moralityData.WeightySpareDelta : _moralityData.WeightyExecuteDelta;
            Check($"{label}: {(spare ? "perdonar" : "rematar")} al enemigo con peso", resolved);
            Check($"{label}: DecisionMade({expected}) emitido una vez", _decisionEvents == 1 && _lastDecision == expected
                && _raid.Decided && _raid.LastDecision == expected);
            Check($"{label}: la moral se mueve {expectedDelta:+#;-#} (peso)",
                _lastMercy == expected && _lastMercyDelta == expectedDelta && _morality.Value == before + expectedDelta);
            Check($"{label}: al resolverse la cámara lenta termina y el tiempo vuelve a 1",
                !_march.IsInVerdict && Mathf.Approximately(Time.timeScale, 1f));
            Check($"{label}: el Acto II avanza a {doneStep}", _session.Act2Step == doneStep);
            Check($"{label}: la salida se activa y lleva a {zone.NextSceneName}",
                _exit.gameObject.activeSelf && _raid.ExitActive && _exit.CurrentTargetSceneName == zone.NextSceneName);
        }

        // ------------------------------------------------------------------ Revivir sin decisión (caso 3)

        private static IEnumerator CaseRevive()
        {
            ResetSession(Act2Step.NotStarted);
            yield return LoadRaid(DevSetup.Act2GrietaScenePath, DevSetup.Act2GrietaPrefix);
            if (!RaidRefsOk())
            {
                Check("revivir: Grieta cargada", false);
                yield break;
            }

            _raid.SpawnWeighty();
            bool died = false;
            _weighty.Health.Died += () => died = true;
            _weighty.Health.Kill();
            Check("revivir: el enemigo con peso cae por daño y aún no hay decisión", died && !_raid.Decided);
            yield return WaitForReal(() => !_weighty.IsDead, 2f);
            Check("revivir: sin decisión vuelve a estar vivo con la vida llena",
                _ok && _weighty.Health.Current >= _weighty.Health.Max - 0.01f && !_raid.Decided
                && _session.Act2Step == Act2Step.NotStarted && !_exit.gameObject.activeSelf);
        }

        // ------------------------------------------------------------------ Malen (caso 4)

        private static IEnumerator LoadMalen()
        {
            yield return LoadScene("Act2_Malen");
            _march = Find<PlayerController>();
        }

        private static IEnumerator CaseMalen()
        {
            ResetSession(Act2Step.NotStarted);
            yield return LoadMalen();
            Act2MalenDirector director = Find<Act2MalenDirector>();
            Check("Malen: escena con jugable y director", _march != null && director != null);
            if (_march == null || director == null)
            {
                yield break;
            }

            UseFastData(director);
            List<TrainingAttacker> enemies = FindAll<TrainingAttacker>();
            foreach (TrainingAttacker enemy in enemies) enemy.AutoAttack = false;
            Transform lever = FindRoot(DevSetup.Act2MalenPrefix + "Lever");
            Transform gate = FindRoot(DevSetup.Act2MalenPrefix + "Gate");
            Transform gateClosed = FindRoot(DevSetup.Act2MalenPrefix + "GateClosedPoint");
            ClosingSubtitle subtitle = OnRoot<ClosingSubtitle>(DevSetup.Act2MalenPrefix + "Subtitle");
            BeggingVisual kneel = FindRoot(DevSetup.Act2MalenPrefix + "Wounded").GetComponent<BeggingVisual>();

            List<Act2MalenPhase> phases = new List<Act2MalenPhase>();
            director.PhaseChanged += phase => phases.Add(phase);
            string shown = string.Empty;
            subtitle.Shown += text => shown = text;
            bool sealedSeen = false;
            director.Sealed += () => sealedSeen = true;

            int moralBefore = _session.TryGetMorality(out int stored) ? stored : 0;
            Check("Malen: empieza peleando y la compuerta abierta",
                director.Phase == Act2MalenPhase.Fighting && !director.GateClosed && !director.WoundedKneeling
                && enemies.Count >= 2);

            // Llegar a la palanca sin haber vencido a todos no activa nada.
            TeleportMarch(lever.position);
            yield return WaitReal(0.4f);
            Check("Malen: junto a la palanca con enemigos vivos no se bloquea", director.Phase == Act2MalenPhase.Fighting
                && !director.InputLocked);
            TeleportMarch(new Vector2(-6f, 0f));

            foreach (TrainingAttacker enemy in enemies) enemy.Health.Kill();
            yield return WaitReal(0.2f);
            Check("Malen: vencidos todos pasa a ToGate", director.AllEnemiesDefeated && director.Phase == Act2MalenPhase.ToGate);

            TeleportMarch(lever.position);
            yield return WaitForReal(() => director.Phase == Act2MalenPhase.Sealing, 2f);
            Check("Malen: junto a la palanca se bloquea el control y empieza a sellar",
                _ok && director.InputLocked && !_march.Input.enabled);

            yield return WaitForReal(() => director.GateClosed, 6f);
            Check("Malen: la compuerta se cierra en su punto", _ok && Vector2.Distance(gate.position, gateClosed.position) < 0.05f);
            yield return WaitForReal(() => director.WoundedKneeling, 6f);
            Check("Malen: el herido se arrodilla al quedar fuera", _ok && kneel.IsKneeling && sealedSeen);

            yield return WaitForReal(() => shown.Length > 0, 3f);
            string lower = shown.ToLowerInvariant();
            Check("Malen: aparece UNA línea, la de Act2Data, sin revelar el giro",
                _ok && shown == _data.MalenLine && !lower.Contains("tessa") && !lower.Contains("fuga")
                && !lower.Contains("núcleo") && !lower.Contains("orden") && director.Phase == Act2MalenPhase.Subtitle);

            yield return WaitForReal(() => _session.Act2Step == Act2Step.MalenSceneDone, 4f);
            Check("Malen: AdvanceAct2(MalenSceneDone)", _ok);
            Check("Malen: no mueve la moral de March", (_session.TryGetMorality(out int after) ? after : 0) == moralBefore);
            yield return WaitForScene(CampSceneName, _loopData.FadeDuration + 8f);
            Check("Malen: tras el fundido se carga Camp", _ok);
            Check("Malen: las fases van en orden (ToGate, Locked, Sealing, Subtitle, Closing)",
                phases.Count == 5 && phases[0] == Act2MalenPhase.ToGate && phases[1] == Act2MalenPhase.Locked
                && phases[2] == Act2MalenPhase.Sealing && phases[3] == Act2MalenPhase.Subtitle
                && phases[4] == Act2MalenPhase.Closing);
        }

        private static IEnumerator CaseMalenRestart()
        {
            ResetSession(Act2Step.NotStarted);
            yield return LoadMalen();
            Act2MalenDirector director = Find<Act2MalenDirector>();
            if (_march == null || director == null)
            {
                Check("Malen (muerte): escena cargada", false);
                yield break;
            }

            UseFastData(director);
            foreach (TrainingAttacker enemy in FindAll<TrainingAttacker>()) enemy.AutoAttack = false;

            _march.Health.Kill();
            yield return WaitReal(0.1f);
            Check("Malen (muerte): se marca el reinicio sin avanzar el paso",
                director.Restarting && _session.Act2Step == Act2Step.NotStarted);
            yield return WaitForReal(() => director == null, _loopData.FadeDuration + 6f);
            Check("Malen (muerte): la escena se recarga", _ok);
            yield return WaitReal(0.3f);
            Act2MalenDirector fresh = Find<Act2MalenDirector>();
            Check("Malen (muerte): tras reiniciar vuelve a pelear sin tocar la sesión",
                fresh != null && fresh.Phase == Act2MalenPhase.Fighting && !fresh.Restarting
                && _session.Act2Step == Act2Step.NotStarted && SceneManager.GetActiveScene().name == "Act2_Malen");
        }

        // ------------------------------------------------------------------ Revelation (caso 5)

        private static IEnumerator CaseRevelation()
        {
            ResetSession(Act2Step.MonasteryDecided);
            yield return LoadScene("Act2_Revelation");
            _march = Find<PlayerController>();
            Act2RevelationDirector director = Find<Act2RevelationDirector>();
            Check("Revelation: escena con March y director", _march != null && director != null);
            if (_march == null || director == null)
            {
                yield break;
            }

            UseFastData(director);
            string prefix = DevSetup.Act2RevelationPrefix;
            Transform zone = FindRoot(prefix + "Zone");
            Transform hall = FindRoot(prefix + "Hall");
            Transform vision = FindRoot(prefix + "Vision");
            ClosingSubtitle subtitle = OnRoot<ClosingSubtitle>(prefix + "Subtitle");
            ClosingSubtitle endCard = OnRoot<ClosingSubtitle>(prefix + "EndCard");
            Light2D light = Find<Light2D>();

            // Vision está inactiva: sus hijos se buscan con la raíz (no se puede usar GetRootGameObjects().Find por actividad).
            Transform tessa = vision.Find("Tessa");
            SpriteRenderer tessaVisual = tessa.Find(DevSetup.ActorVisualName).GetComponent<SpriteRenderer>();
            PaleMarks tessaMarks = tessa.GetComponent<PaleMarks>();

            List<string> lines = new List<string>();
            subtitle.Shown += text => lines.Add(text);
            List<int> indexes = new List<int>();
            director.LineShown += index => indexes.Add(index);
            int hidEvents = 0;
            director.TessaHid += () => hidEvents++;

            Check("Revelation: empieza en Approach con sala activa, visión inactiva y control libre",
                director.Phase == Act2RevelationPhase.Approach && hall.gameObject.activeSelf && !vision.gameObject.activeSelf
                && !director.MarchControlLocked && _march.Input.enabled && !director.VisionActive);
            Check("Revelation: Kip no está", Find<DarkFantasyGD.Companion.KipCompanion>() == null);

            // Tiempo 1: la corrección del recuerdo.
            TeleportMarch((Vector2)zone.position + new Vector2(-_data.RevelationTriggerDistance + 0.4f, 0f));
            yield return WaitForReal(() => director.Phase == Act2RevelationPhase.Locked, 2f);
            Check("Revelation: cerca de Malen se bloquea el control", _ok && director.MarchControlLocked && !_march.Input.enabled);
            yield return WaitForReal(() => indexes.Count >= _data.CorrectionLines.Length, 8f);
            bool sameLines = lines.Count == _data.CorrectionLines.Length;
            for (int i = 0; sameLines && i < lines.Count; i++)
            {
                sameLines &= lines[i] == _data.CorrectionLines[i];
            }

            Check("Revelation: LineShown 0..3 en orden con los textos de Act2Data",
                _ok && indexes.Count == 4 && indexes[0] == 0 && indexes[3] == 3 && sameLines);
            yield return WaitForReal(() => director.Phase == Act2RevelationPhase.Vision, 6f);
            Check("Revelation: Acto II pasa a MemoryCorrected", _session.Act2Step >= Act2Step.MemoryCorrected);

            // Tiempo 2: visión nítida y jugable.
            Check("Revelation: visión activa, sala inactiva y March desbloqueada",
                _ok && director.VisionActive && !hall.gameObject.activeSelf && !director.MarchControlLocked
                && _march.Input.enabled);
            Check("Revelation: luz de la visión aplicada",
                light.color == _data.VisionLightColor && Mathf.Approximately(light.intensity, _data.VisionLightIntensity));
            Check("Revelation: Tessa con marcas visibles y sin girar",
                Mathf.Approximately(tessaMarks.Intensity, _data.TessaMarksIntensity) && !tessaVisual.flipX && !director.TessaHasHidden);

            TeleportMarch((Vector2)tessa.position + new Vector2(-(_data.TessaReactDistance - 0.3f), 0f));
            yield return WaitForReal(() => director.TessaHasHidden, 2f);
            Check("Revelation: Tessa se gira y emite TessaHid una vez", _ok && hidEvents == 1 && tessaVisual.flipX);
            yield return WaitReal(0.6f);
            Check("Revelation: sus marcas bajan al valor de datos",
                Mathf.Abs(tessaMarks.Intensity - _data.TessaHiddenMarksIntensity) < 0.02f
                && director.Phase == Act2RevelationPhase.Vision && !director.MarchControlLocked);

            // Final: muy cerca de Tessa.
            TeleportMarch((Vector2)tessa.position + new Vector2(-(_data.VisionEndDistance - 0.3f), 0f));
            yield return WaitForReal(() => director.MarchControlLocked, 2f);
            Check("Revelation: muy cerca de Tessa se bloquea el control", _ok && !_march.Input.enabled);
            yield return WaitForReal(() => endCard.CurrentText.Length > 0, 4f);
            Check("Revelation: aparece «Fin del Acto II»", _ok && endCard.CurrentText == _data.EndCardText);
            yield return WaitForReal(() => _session.Act2Step == Act2Step.Closed, 4f);
            Check("Revelation: AdvanceAct2(Closed)", _ok);
            yield return WaitForScene(CampSceneName, _loopData.FadeDuration + 8f);
            Check("Revelation: tras el fundido se carga Camp", _ok);
        }

        // ------------------------------------------------------------------ Router de Camp (caso 6)

        private static IEnumerator CaseCampRouter()
        {
            ResetSession(Act2Step.NotStarted);
            yield return LoadScene(CampSceneName);
            SceneExit exit = Find<SceneExit>();
            Check("router: Camp con salida y Act2CampRouter", exit != null && Find<Act2CampRouter>() != null);
            if (exit == null)
            {
                yield break;
            }

            Check("router: Acto II sin empezar → Act2_Grieta", exit.CurrentTargetSceneName == _data.GrietaSceneName);
            _session.AdvanceAct2(Act2Step.GrietaDecided);
            Check("router: GrietaDecided → Act2_Grieta", exit.CurrentTargetSceneName == _data.GrietaSceneName);
            _session.AdvanceAct2(Act2Step.MalenSceneDone);
            Check("router: MalenSceneDone → Act2_Monasterio", exit.CurrentTargetSceneName == _data.MonasterySceneName);
            _session.AdvanceAct2(Act2Step.MemoryCorrected);
            Check("router: MemoryCorrected → Act2_Monasterio", exit.CurrentTargetSceneName == _data.MonasterySceneName);
            _session.AdvanceAct2(Act2Step.Closed);
            // Cambio intencionado: con el Acto II cerrado y el III sin empezar la salida lleva a Act3_LastFire.
            Act3Data act3Data = AssetDatabase.LoadAssetAtPath<Act3Data>(DevSetup.Act3DataAssetPath);
            Check("router: Closed con el Acto III sin empezar → Act3_LastFire",
                act3Data != null && exit.CurrentTargetSceneName == act3Data.LastFireSceneName);
            _session.AdvanceAct3(Act3Step.Closed);
            Check("router: Closed (Actos II y III) → override limpio (vuelve a la escena de CampLoopData)",
                exit.CurrentTargetSceneName == _loopData.RaidSceneName);

            // Con el Acto I sin cerrar manda el Acto I: el router del Acto II no toca nada.
            ResetSession(Act2Step.NotStarted, false);
            yield return LoadScene(CampSceneName);
            exit = Find<SceneExit>();
            Check("router: con el Acto I sin cerrar la salida sigue yendo a Act1_Raid",
                exit != null && exit.CurrentTargetSceneName == _act1Data.RaidSceneName);
            _session.AdvanceAct2(Act2Step.GrietaDecided);
            Check("router: avanzar el Acto II con el Acto I sin cerrar no cambia el destino",
                exit.CurrentTargetSceneName == _act1Data.RaidSceneName);
        }
    }
}

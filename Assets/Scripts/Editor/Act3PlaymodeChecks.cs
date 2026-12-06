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
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del Acto III: router de Camp, último fuego (contar con cada reacción de Kip y callar),
    /// escena de Tessa, Bóveda (incursión, decisiones con peso, descubrimiento de Kip, duelo con Malen con piedad
    /// bloqueada, fase final, parry y cámara lenta, desenlaces), recarga de la Bóveda y epílogo con varias
    /// combinaciones. El combate se dirige por la API pública (TryStartParry, StrikeNow, TryExecute, TrySpare) y el
    /// movimiento teletransportando a March, así que no depende del foco de la ventana. Para no esperar tiempos largos
    /// los directores reciben una COPIA en memoria de Act3Data con valores acelerados (los assets nunca se modifican).
    /// </summary>
    public static class Act3PlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.Act3Play.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.Act3Play.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.Act3Play.PendingEnter";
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
        private static bool _parried;

        private static RunSession _session;
        private static CampLoopData _loopData;
        private static Act2Data _act2Data;
        private static Act3Data _data;
        private static MoralityData _moralityData;

        private static PlayerController _march;
        private static PlayerMorality _morality;
        private static int _mercyEvents;
        private static MercyDecision _lastMercy;
        private static int _lastMercyDelta;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.Act3LastFireScenePath, OpenSceneMode.Single);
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
            Debug.Log($"[Act3Checks] Fallos (act3 playmode): {_failures}");
            SessionState.SetInt(ExitCodeKey, _failures > 0 ? 1 : 0);
            EditorApplication.isPlaying = false;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
                Debug.Log($"[Act3Checks] error de consola: {condition}");
            }
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[Act3Checks] {(passed ? "PASS" : "FAIL")} {name}");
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

        /// <summary>Parry perfecto contra el enemigo (deja el resultado en _parried).</summary>
        private static IEnumerator ParryEnemy(TrainingAttacker enemy)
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
            _parried = parry;
        }

        /// <summary>Parry perfecto contra el enemigo, que queda aturdido y vulnerable (_ok).</summary>
        private static IEnumerator StunEnemy(TrainingAttacker enemy)
        {
            yield return ParryEnemy(enemy);
            _ok = _parried && enemy.IsVulnerable;
        }

        /// <summary>Parry perfecto y espera (tiempo real) al bloqueo de entrada del Veredicto: listo para decidir (_ok).</summary>
        private static IEnumerator StunEnemyReady(TrainingAttacker enemy)
        {
            yield return StunEnemy(enemy);
            bool stunned = _ok;
            yield return WaitReal(_march.MercyData.VerdictInputLock + 0.05f);
            _ok = stunned;
        }

        /// <summary>Copia en memoria de Act3Data con tiempos cortos, asignada al campo "data" del director.</summary>
        private static void UseFastData(Component director)
        {
            Act3Data fast = UnityEngine.Object.Instantiate(_data);
            SerializedObject so = new SerializedObject(fast);
            so.FindProperty("lineDuration").floatValue = 0.3f;
            so.FindProperty("kipWalkSpeed").floatValue = 40f;
            so.FindProperty("tessaEndDelay").floatValue = 0.3f;
            so.FindProperty("weightySpawnDelay").floatValue = 0.3f;
            so.FindProperty("weightyNameDuration").floatValue = 0.3f;
            so.FindProperty("discoveryReactionDelay").floatValue = 0.3f;
            so.FindProperty("decisionLineDuration").floatValue = 0.3f;
            so.FindProperty("toEpilogueDelay").floatValue = 0.3f;
            so.FindProperty("epilogueHoldSeconds").floatValue = 0.4f;
            so.FindProperty("endCardDuration").floatValue = 0.4f;
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject directorSo = new SerializedObject(director);
            directorSo.FindProperty("data").objectReferenceValue = fast;
            directorSo.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sesión nueva con los Actos I y II cerrados y el Acto III en el paso indicado.</summary>
        private static void ResetSession(Act3Step step, bool closeAct2 = true)
        {
            _session.ResetForTest();
            _session.AdvanceAct1(Act1Step.Closed);
            if (closeAct2)
            {
                _session.AdvanceAct2(Act2Step.Closed);
            }

            if (step != Act3Step.NotStarted)
            {
                _session.AdvanceAct3(step);
            }
        }

        /// <summary>Valor de moral que da el nivel pedido (1..5) con los umbrales de MoralityData.</summary>
        private static int ValueForLevel(int level)
        {
            switch (level)
            {
                case 5: return _moralityData.Level5Min;
                case 4: return _moralityData.Level4Min;
                case 3: return 0;
                case 2: return _moralityData.Level2Min;
                default: return _moralityData.MinValue;
            }
        }

        private static string MarkerFor(string prefix, int level)
        {
            return prefix + (level >= 4 ? "KipSide" : (level == 3 ? "KipAcross" : "KipApart"));
        }

        private static void HookMercy()
        {
            _mercyEvents = 0;
            _march.MercyDecisionMade += (decision, weight, delta) =>
            {
                _mercyEvents++;
                _lastMercy = decision;
                _lastMercyDelta = delta;
            };
        }

        // ------------------------------------------------------------------ Secuencia

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            _session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            _loopData = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            _act2Data = AssetDatabase.LoadAssetAtPath<Act2Data>(DevSetup.Act2DataAssetPath);
            _data = AssetDatabase.LoadAssetAtPath<Act3Data>(DevSetup.Act3DataAssetPath);
            _moralityData = AssetDatabase.LoadAssetAtPath<MoralityData>(DevSetup.MoralityDataFolder + "/DefaultMorality.asset");

            bool present = _session != null && _loopData != null && _act2Data != null && _data != null && _moralityData != null;
            Check("datos de sesión, bucle, Acto II, Acto III y moral cargados", present);
            if (!present)
            {
                yield break;
            }

            yield return CaseCampRouter();

            // Contar: una reacción de cada tipo según la tabla (y los niveles 1, 3 y 5 que pide el diseño).
            yield return CaseLastFireTell(1);
            yield return CaseLastFireTell(2);
            yield return CaseLastFireTell(3);
            yield return CaseLastFireTell(5);
            yield return CaseLastFireSilent();
            yield return CaseLastFireReload();

            yield return CaseTessa();

            yield return CaseVaultReload();
            yield return CaseVaultDiscoveryAndExecute();
            yield return CaseVaultReviveAndSpare();

            yield return CaseEpilogue();
        }

        // ------------------------------------------------------------------ Router de Camp

        private static IEnumerator CaseCampRouter()
        {
            ResetSession(Act3Step.NotStarted);
            yield return LoadScene(CampSceneName);
            SceneExit exit = Find<SceneExit>();
            Check("router: Camp con salida y Act3CampRouter", exit != null && Find<Act3CampRouter>() != null);
            if (exit == null)
            {
                yield break;
            }

            Check("router: Acto III sin empezar → Act3_LastFire", exit.CurrentTargetSceneName == _data.LastFireSceneName);
            _session.AdvanceAct3(Act3Step.KipDecided);
            Check("router: KipDecided → Act3_Tessa", exit.CurrentTargetSceneName == _data.TessaSceneName);
            _session.AdvanceAct3(Act3Step.TessaSceneDone);
            Check("router: TessaSceneDone → Act3_Boveda", exit.CurrentTargetSceneName == _data.VaultSceneName);
            _session.AdvanceAct3(Act3Step.VaultWeightyDecided);
            Check("router: VaultWeightyDecided → Act3_Boveda", exit.CurrentTargetSceneName == _data.VaultSceneName);
            _session.AdvanceAct3(Act3Step.MalenDecided);
            Check("router: MalenDecided → Act3_Epilogue", exit.CurrentTargetSceneName == _data.EpilogueSceneName);

            // Con el acto cerrado se recarga Camp (como en el juego): el override queda limpio.
            ResetSession(Act3Step.Closed);
            yield return LoadScene(CampSceneName);
            exit = Find<SceneExit>();
            Check("router: Closed → vuelve a la escena de CampLoopData",
                exit != null && exit.CurrentTargetSceneName == _loopData.RaidSceneName);

            // Con el Acto II sin cerrar el router del Acto III no toca nada.
            ResetSession(Act3Step.NotStarted, false);
            yield return LoadScene(CampSceneName);
            exit = Find<SceneExit>();
            Check("router: con el Acto II sin cerrar la salida sigue yendo a Act2_Grieta",
                exit != null && exit.CurrentTargetSceneName == _act2Data.GrietaSceneName);
            _session.AdvanceAct3(Act3Step.KipDecided);
            Check("router: avanzar el Acto III con el Acto II sin cerrar no cambia el destino",
                exit.CurrentTargetSceneName == _act2Data.GrietaSceneName);
        }

        // ------------------------------------------------------------------ Último fuego

        private static IEnumerator LoadLastFire(int level)
        {
            ResetSession(Act3Step.NotStarted);
            _session.StoreMorality(ValueForLevel(level));
            yield return LoadScene("Act3_LastFire");
            _march = Find<PlayerController>();
            _morality = Find<PlayerMorality>();
        }

        private static IEnumerator CaseLastFireTell(int level)
        {
            string label = $"LastFire contar (nivel {level})";
            yield return LoadLastFire(level);
            Act3LastFireDirector director = Find<Act3LastFireDirector>();
            Act3KipActor kip = Find<Act3KipActor>();
            Transform marker = FindRoot(MarkerFor(DevSetup.Act3LastFirePrefix, level));
            Transform side = FindRoot(DevSetup.Act3LastFirePrefix + "KipSide");
            Check($"{label}: escena con March, moral, director, Kip y marcadores",
                _march != null && _morality != null && director != null && kip != null && marker != null && side != null);
            if (_march == null || _morality == null || director == null || kip == null || marker == null || side == null)
            {
                yield break;
            }

            UseFastData(director);
            Check($"{label}: la moral cargada es el nivel {level}", (int)_morality.Level == level);
            Check($"{label}: Kip colocado en el marcador según la moral ({marker.name})",
                Vector2.Distance(kip.transform.position, marker.position) < 0.3f);
            Check($"{label}: empieza libre y sin decidir",
                director.Phase == Act3LastFirePhase.Free && !director.Decided && director.Choice == KipTruthChoice.None
                && !director.MarchLocked && _march.Input.enabled);

            // Lejos de Kip no hay aviso; cerca sí.
            Check($"{label}: lejos de Kip no se puede contar", !director.PromptVisible && !director.BeginTell());
            TeleportMarch((Vector2)kip.transform.position + new Vector2(-1f, 0f));
            yield return WaitReal(0.2f);
            Check($"{label}: cerca de Kip aparece el aviso", director.PromptVisible);

            KipFinalReaction expected = _data.ReactionFor(KipTruthChoice.Told, level);
            Check($"{label}: la tabla da una reacción válida ({expected})", expected != KipFinalReaction.None);

            List<KipFinalReaction> played = new List<KipFinalReaction>();
            int toldEvents = 0;
            director.ReactionPlayed += reaction => played.Add(reaction);
            director.Told += () => toldEvents++;
            float healthBefore = _march.Health.Current;

            bool began = director.BeginTell();
            Check($"{label}: INTERACTUAR cerca de Kip empieza a contarlo y bloquea a March",
                began && director.Phase == Act3LastFirePhase.Telling && director.MarchLocked && !_march.Input.enabled);
            yield return WaitForReal(() => played.Count > 0, 4f);
            Check($"{label}: la reacción registrada es la de la tabla ({expected})",
                _ok && played[0] == expected && _session.KipReaction == expected && director.Reaction == expected
                && toldEvents == 1);
            Check($"{label}: decisión Told y paso KipDecided",
                _session.KipTruthChoice == KipTruthChoice.Told && _session.Act3Step == Act3Step.KipDecided
                && director.Decided);

            switch (expected)
            {
                case KipFinalReaction.Avenges:
                    yield return WaitForReal(() => kip.HasLeft, 6f);
                    float lost = healthBefore - _march.Health.Current;
                    Check($"{label}: la trampa daña a March sin matarlo ({lost:F0})",
                        Mathf.Abs(lost - _data.KipTrapDamage) < 0.5f && _march.Health.Current > 0f && !_march.Health.IsDead);
                    Check($"{label}: Kip se marcha", _ok && !kip.gameObject.activeSelf);
                    break;

                case KipFinalReaction.Leaves:
                    yield return WaitForReal(() => kip.HasLeft, 6f);
                    Check($"{label}: Kip se marcha sin dañar a March",
                        _ok && !kip.gameObject.activeSelf && Mathf.Approximately(_march.Health.Current, healthBefore));
                    break;

                default:
                    yield return WaitForReal(() => !kip.IsMoving, 4f);
                    Check($"{label}: Kip se queda al lado de March, sin daño",
                        _ok && kip.gameObject.activeSelf && !kip.HasLeft
                        && Vector2.Distance(kip.transform.position, side.position) < 0.2f
                        && Mathf.Approximately(_march.Health.Current, healthBefore));
                    break;
            }

            yield return WaitForReal(() => director.Phase == Act3LastFirePhase.Decided && !director.MarchLocked, 3f);
            Check($"{label}: al acabar March vuelve a estar libre y no se puede repetir",
                _ok && _march.Input.enabled && !director.BeginTell());
            Check($"{label}: la salida del cráter lleva a Act3_Tessa",
                FindRoot(DevSetup.Act3LastFirePrefix + "CraterExit").GetComponent<SceneExit>().CurrentTargetSceneName
                == _data.TessaSceneName);
        }

        private static IEnumerator CaseLastFireSilent()
        {
            const string label = "LastFire callar";
            yield return LoadLastFire(3);
            Act3LastFireDirector director = Find<Act3LastFireDirector>();
            Transform exitTransform = FindRoot(DevSetup.Act3LastFirePrefix + "CraterExit");
            Check($"{label}: escena con March, director y salida", _march != null && director != null && exitTransform != null);
            if (_march == null || director == null || exitTransform == null)
            {
                yield break;
            }

            SceneExit exit = exitTransform.GetComponent<SceneExit>();
            UseFastData(director);
            int silenced = 0;
            director.Silenced += () => silenced++;
            yield return WaitReal(0.3f);
            Check($"{label}: al empezar no se decide solo",
                !director.Decided && director.Phase == Act3LastFirePhase.Free && _session.KipTruthChoice == KipTruthChoice.None);

            // Dentro del radio de «callar» pero sin tocar el trigger de la salida.
            TeleportMarch((Vector2)exitTransform.position + new Vector2(-(_data.SilentCommitRadius - 0.5f), 0f));
            yield return WaitForReal(() => director.Decided, 2f);
            Check($"{label}: acercarse a la salida sin contarlo registra Silent",
                _ok && silenced == 1 && _session.KipTruthChoice == KipTruthChoice.Silent
                && director.Phase == Act3LastFirePhase.Decided && SceneManager.GetActiveScene().name == "Act3_LastFire");
            Check($"{label}: reacción None y paso KipDecided",
                _session.KipReaction == KipFinalReaction.None && _session.Act3Step == Act3Step.KipDecided);
            Check($"{label}: ya no se puede contar", !director.BeginTell());
            Check($"{label}: la salida lleva a Act3_Tessa", exit.CurrentTargetSceneName == _data.TessaSceneName);

            // El collider de March está en los pies: se coloca su centro sobre el trigger de la salida.
            TeleportMarch((Vector2)exitTransform.position - ((Vector2)_march.GetComponent<Collider2D>().bounds.center - (Vector2)_march.transform.position));
            yield return WaitForScene("Act3_Tessa", _loopData.FadeDuration + 8f);
            Check($"{label}: tocar la salida carga Act3_Tessa", _ok);
        }

        private static IEnumerator CaseLastFireReload()
        {
            const string label = "LastFire recarga";
            ResetSession(Act3Step.KipDecided);
            _session.RecordKipTruthChoice(KipTruthChoice.Told);
            _session.RecordKipReaction(KipFinalReaction.Leaves);
            yield return LoadScene("Act3_LastFire");
            _march = Find<PlayerController>();
            Act3LastFireDirector director = Find<Act3LastFireDirector>();
            Act3KipActor kip = Find<Act3KipActor>();
            Check($"{label}: escena cargada", _march != null && director != null && kip != null);
            if (_march == null || director == null || kip == null)
            {
                yield break;
            }

            Check($"{label} (Leaves): decidido, Kip ya no está y no se puede contar",
                director.Phase == Act3LastFirePhase.Decided && !kip.gameObject.activeSelf && !director.BeginTell());

            ResetSession(Act3Step.KipDecided);
            _session.RecordKipTruthChoice(KipTruthChoice.Told);
            _session.RecordKipReaction(KipFinalReaction.Stays);
            yield return LoadScene("Act3_LastFire");
            _march = Find<PlayerController>();
            director = Find<Act3LastFireDirector>();
            kip = Find<Act3KipActor>();
            Transform side = FindRoot(DevSetup.Act3LastFirePrefix + "KipSide");
            Check($"{label} (Stays): decidido y Kip al lado de March",
                director != null && kip != null && side != null && director.Phase == Act3LastFirePhase.Decided
                && kip.gameObject.activeSelf && Vector2.Distance(kip.transform.position, side.position) < 0.3f);
        }

        // ------------------------------------------------------------------ Tessa

        private static IEnumerator CaseTessa()
        {
            const string label = "Tessa";
            ResetSession(Act3Step.KipDecided);
            yield return LoadScene("Act3_Tessa");
            _march = Find<PlayerController>();
            Act3TessaDirector director = Find<Act3TessaDirector>();
            PaleMarks marks = Find<PaleMarks>();
            Check($"{label}: escena con jugable, director y marcas pálidas", _march != null && director != null && marks != null);
            if (_march == null || director == null || marks == null)
            {
                yield break;
            }

            UseFastData(director);
            string prefix = DevSetup.Act3TessaPrefix;
            Transform[] beats =
            {
                FindRoot(prefix + "Beat_1"), FindRoot(prefix + "Beat_2"), FindRoot(prefix + "Beat_3")
            };
            Check($"{label}: tres puntos de interés", beats[0] != null && beats[1] != null && beats[2] != null
                && director.BeatCount == 3);
            if (beats[0] == null || beats[1] == null || beats[2] == null)
            {
                yield break;
            }

            List<int> reached = new List<int>();
            int ended = 0;
            director.BeatReached += index => reached.Add(index);
            director.Ended += () => ended++;
            Check($"{label}: empieza en el día 0 con solo el primer punto activo",
                director.CurrentBeat == 0 && beats[0].gameObject.activeSelf && !beats[1].gameObject.activeSelf
                && !beats[2].gameObject.activeSelf && !director.Finished);

            for (int i = 0; i < 3; i++)
            {
                TeleportMarch(beats[i].position);
                yield return WaitForReal(() => director.CurrentBeat > i, 2f);
                Check($"{label}: día {i + 1}: BeatReached({i}), marcas {_data.TessaMarksByBeat[i]:F2} y velocidad x{_data.TessaSpeedByBeat[i]:F2}",
                    _ok && reached.Count == i + 1 && reached[i] == i
                    && Mathf.Abs(marks.Intensity - _data.TessaMarksByBeat[i]) < 0.02f
                    && Mathf.Abs(_march.ExternalSpeedMultiplier - _data.TessaSpeedByBeat[i]) < 0.01f);
                if (i < 2)
                {
                    Check($"{label}: solo el punto {i + 2} queda activo", beats[i + 1].gameObject.activeSelf
                        && !beats[i].gameObject.activeSelf);
                }
            }

            Check($"{label}: los puntos se alcanzan en orden 0, 1, 2 y la escena termina",
                reached.Count == 3 && reached[0] == 0 && reached[1] == 1 && reached[2] == 2 && director.Finished);
            yield return WaitForReal(() => _session.Act3Step == Act3Step.TessaSceneDone, 4f);
            Check($"{label}: el paso pasa a TessaSceneDone", _ok);
            yield return WaitForScene("Act3_Boveda", _loopData.FadeDuration + 8f);
            Check($"{label}: tras el fundido se carga Act3_Boveda", _ok && ended == 1);
        }

        // ------------------------------------------------------------------ Bóveda: utilidades

        private sealed class VaultRefs
        {
            public Act3VaultDirector Director;
            public Act3MalenBoss Boss;
            public TrainingAttacker Malen;
            public Act3KipActor Kip;
            public readonly List<TrainingAttacker> Commons = new List<TrainingAttacker>();
            public readonly List<TrainingAttacker> Weighties = new List<TrainingAttacker>();

            public bool Ok => Director != null && Boss != null && Malen != null && Kip != null && Commons.Count == 4
                              && Weighties.Count == 2;
        }

        private static IEnumerator LoadVault(VaultRefs refs)
        {
            yield return LoadScene("Act3_Boveda");
            _march = Find<PlayerController>();
            _morality = Find<PlayerMorality>();
            refs.Director = Find<Act3VaultDirector>();
            refs.Boss = Find<Act3MalenBoss>();
            refs.Kip = Find<Act3KipActor>();
            refs.Malen = refs.Boss != null ? refs.Boss.Attacker : null;
            refs.Commons.Clear();
            refs.Weighties.Clear();
            foreach (TrainingAttacker attacker in FindAll<TrainingAttacker>())
            {
                attacker.AutoAttack = false;
                if (attacker == refs.Malen)
                {
                    continue;
                }

                (attacker.Weight == EnemyWeight.Common ? refs.Commons : refs.Weighties).Add(attacker);
            }

            refs.Weighties.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (refs.Director != null)
            {
                UseFastData(refs.Director);
            }

            if (_march != null)
            {
                HookMercy();
            }
        }

        /// <summary>Quita el azar y las variaciones de Malen para dirigir el combate desde el check.</summary>
        private static void TameMalen(VaultRefs refs)
        {
            refs.Malen.AutoAttack = false;
            refs.Boss.GuardEnabled = false;
            refs.Boss.DashEnabled = false;
            refs.Boss.ComboEnabled = false;
        }

        // ------------------------------------------------------------------ Bóveda: recarga

        private static IEnumerator CaseVaultReload()
        {
            const string label = "Bóveda recarga";
            ResetSession(Act3Step.VaultWeightyDecided);
            _session.RecordKipTruthChoice(KipTruthChoice.Told);
            _session.RecordKipReaction(KipFinalReaction.Leaves);
            _session.StoreMorality(0);
            VaultRefs refs = new VaultRefs();
            yield return LoadVault(refs);
            Check($"{label}: escena con director, jefe, Malen, Kip, 4 comunes y 2 con peso", refs.Ok && _march != null);
            if (!refs.Ok || _march == null)
            {
                yield break;
            }

            bool commonsOff = true;
            foreach (TrainingAttacker common in refs.Commons) commonsOff &= !common.gameObject.activeSelf;
            bool weightiesOff = true;
            foreach (TrainingAttacker weighty in refs.Weighties) weightiesOff &= !weighty.gameObject.activeSelf;

            Check($"{label}: enemigos comunes y con peso apagados", commonsOff && weightiesOff);
            Check($"{label}: puerta abierta y fase ToArena sin entrar en la arena",
                refs.Director.GateOpen && refs.Director.Phase == Act3VaultPhase.ToArena && !refs.Director.ArenaEntered
                && refs.Director.DecidedWeighty == 2 && !refs.Malen.gameObject.activeSelf);
            Check($"{label}: con Kip ya marchado (Leaves) no está en escena", !refs.Kip.gameObject.activeSelf);
            Check($"{label}: Malen sigue inactivo y sin poder ser rematado",
                refs.Boss.Phase == Act3MalenBossPhase.Inactive && refs.Malen.MercyLocked && !refs.Malen.AutoAttack);
        }

        // ------------------------------------------------------------------ Bóveda: incursión, descubrimiento y rematar

        private static IEnumerator CaseVaultDiscoveryAndExecute()
        {
            const string label = "Bóveda A";
            ResetSession(Act3Step.TessaSceneDone);
            _session.StoreMorality(0);
            VaultRefs refs = new VaultRefs();
            yield return LoadVault(refs);
            Check($"{label}: escena con director, jefe, Malen, Kip, 4 comunes y 2 con peso",
                refs.Ok && _march != null && _morality != null);
            if (!refs.Ok || _march == null || _morality == null)
            {
                yield break;
            }

            Act3VaultDirector director = refs.Director;
            Act3MalenBoss boss = refs.Boss;
            TrainingAttacker malen = refs.Malen;
            List<Act3VaultPhase> phases = new List<Act3VaultPhase>();
            director.PhaseChanged += phase => phases.Add(phase);
            List<KipFinalReaction> kipReactions = new List<KipFinalReaction>();
            director.KipReacted += reaction => kipReactions.Add(reaction);
            int finalStarted = 0;
            int finalOpened = 0;
            boss.FinalPhaseStarted += () => finalStarted++;
            boss.FinalParryOpened += () => finalOpened++;
            int malenDecisions = 0;
            director.MalenDecided += decision => malenDecisions++;

            Check($"{label}: empieza en incursión, puerta cerrada, enemigos con peso y Malen ocultos",
                director.Phase == Act3VaultPhase.Raid && !director.GateOpen && !director.WeightySpawned
                && !refs.Weighties[0].gameObject.activeSelf && !refs.Weighties[1].gameObject.activeSelf
                && !malen.gameObject.activeSelf && _session.RaidActive);
            Check($"{label}: Malen inactivo, bloqueado para piedad y sin atacar",
                boss.Phase == Act3MalenBossPhase.Inactive && malen.MercyLocked && !malen.AutoAttack);

            // Los enemigos con peso aparecen solo al caer los cuatro comunes.
            for (int i = 0; i < 3; i++) refs.Commons[i].Health.Kill();
            yield return WaitReal(_data.WeightySpawnDelay + 0.6f);
            Check($"{label}: con tres comunes vencidos no aparecen los pesados",
                !director.WeightySpawned && director.DefeatedCommons == 3);
            refs.Commons[3].Health.Kill();
            yield return WaitForReal(() => director.WeightySpawned, 4f);
            Check($"{label}: vencidos los comunes aparecen los dos enemigos con peso",
                _ok && director.Phase == Act3VaultPhase.Weighty && refs.Weighties[0].gameObject.activeSelf
                && refs.Weighties[1].gameObject.activeSelf);

            // Primer pesado: perdonar (+8).
            yield return StunEnemyReady(refs.Weighties[0]);
            Check($"{label}: parry perfecto sobre el primer pesado: vulnerable y cámara lenta", _ok && _march.IsInVerdict);
            int moralBefore = _morality.Value;
            bool resolved = _march.TrySpare();
            Check($"{label}: perdonar al primer pesado", resolved && refs.Weighties[0].CurrentPhase == TrainingAttacker.Phase.Spared);
            Check($"{label}: la moral sube {_moralityData.WeightySpareDelta:+#;-#}",
                _lastMercy == MercyDecision.Spare && _lastMercyDelta == _moralityData.WeightySpareDelta
                && _morality.Value == moralBefore + _moralityData.WeightySpareDelta);
            Check($"{label}: con un pesado decidido la puerta sigue cerrada y el paso sin cambiar",
                director.DecidedWeighty == 1 && !director.GateOpen && _session.Act3Step == Act3Step.TessaSceneDone
                && director.Phase == Act3VaultPhase.Weighty);

            // Segundo pesado: rematar (-15).
            yield return StunEnemyReady(refs.Weighties[1]);
            Check($"{label}: parry perfecto sobre el segundo pesado", _ok);
            moralBefore = _morality.Value;
            resolved = _march.TryExecute();
            Check($"{label}: rematar al segundo pesado", resolved && refs.Weighties[1].IsDead);
            Check($"{label}: la moral baja {_moralityData.WeightyExecuteDelta:+#;-#}",
                _lastMercy == MercyDecision.Execute && _lastMercyDelta == _moralityData.WeightyExecuteDelta
                && _morality.Value == moralBefore + _moralityData.WeightyExecuteDelta);
            Check($"{label}: ambos decididos: VaultWeightyDecided, puerta abierta y fase ToArena",
                director.DecidedWeighty == 2 && _session.Act3Step == Act3Step.VaultWeightyDecided && director.GateOpen
                && director.Phase == Act3VaultPhase.ToArena && !director.ArenaEntered);

            // Entrar a la arena sin que Kip lo sepa: descubrimiento.
            Check($"{label}: Kip no sabe la verdad (reacción None) antes de entrar",
                _session.KipReaction == KipFinalReaction.None && !malen.gameObject.activeSelf);
            KipFinalReaction expected = _data.ReactionFor(KipTruthChoice.Silent, (int)_morality.Level);
            Check($"{label}: la tabla de descubrimiento da una reacción válida ({expected})", expected != KipFinalReaction.None);
            director.EnterArena();
            Check($"{label}: EnterArena activa a Malen y pasa a Discovery (sin duelo todavía)",
                director.ArenaEntered && director.Phase == Act3VaultPhase.Discovery && malen.gameObject.activeSelf
                && boss.Phase == Act3MalenBossPhase.Inactive);
            yield return WaitForReal(() => director.Phase == Act3VaultPhase.Duel, 6f);
            Check($"{label}: se registra Silent y la reacción {expected} de la tabla",
                _ok && _session.KipTruthChoice == KipTruthChoice.Silent && _session.KipReaction == expected
                && kipReactions.Count == 1 && kipReactions[0] == expected);
            if (expected == KipFinalReaction.Leaves || expected == KipFinalReaction.Avenges)
            {
                yield return WaitForReal(() => refs.Kip.HasLeft, 6f);
                Check($"{label}: Kip se marcha", _ok && !refs.Kip.gameObject.activeSelf);
            }

            Check($"{label}: empieza el duelo: Malen activo y bloqueado para piedad",
                boss.Phase == Act3MalenBossPhase.Fighting && malen.AutoAttack && malen.MercyLocked);

            // Duelo: la piedad está bloqueada mientras pelea.
            TameMalen(refs);
            yield return ParryEnemy(malen);
            Check($"{label}: parry a Malen en pelea: aturdido pero NO vulnerable, sin cámara lenta ni decisión",
                _parried && malen.CurrentPhase == TrainingAttacker.Phase.Stunned && !malen.IsVulnerable
                && !_march.IsInVerdict && Mathf.Approximately(Time.timeScale, 1f) && finalOpened == 0
                && director.CapturedMoralLevel == 0);
            Check($"{label}: rematar y perdonar a Malen en pelea no hacen nada",
                !_march.TryExecute() && !_march.TrySpare() && boss.Phase == Act3MalenBossPhase.Fighting
                && _session.MalenOutcome == Act3MalenOutcome.None && malenDecisions == 0);
            yield return WaitForReal(() => malen.CurrentPhase != TrainingAttacker.Phase.Stunned, 5f);

            // Bajar la vida a la fracción final.
            malen.Health.ApplyDirectDamage(malen.Health.Max * 0.8f, 1f);
            yield return WaitForReal(() => boss.Phase == Act3MalenBossPhase.Final, 2f);
            Check($"{label}: con la vida bajo {_data.MalenFinalPhaseFraction:P0} entra en la fase final",
                _ok && finalStarted == 1 && !malen.MercyLocked
                && Mathf.Approximately(malen.TelegraphMultiplier, _data.MalenFinalTelegraphMultiplier)
                && director.Phase == Act3VaultPhase.Duel);

            // Parry en la fase final: se abre la decisión. Nivel 4 en el borde: la decisión lo bajará a 3.
            _morality.SetValueForDebug(_moralityData.Level4Min);
            yield return StunEnemyReady(malen);
            Check($"{label}: parry perfecto en la fase final: vulnerable y FinalParryOpened",
                _ok && finalOpened == 1 && malen.IsVulnerable);
            Check($"{label}: Veredicto con cámara lenta (escala {Time.timeScale:F2} < 1) y nivel moral capturado (4)",
                _march.IsInVerdict && Time.timeScale < 1f
                && Mathf.Abs(Time.timeScale - _march.MercyData.VerdictTimeScale) < 0.06f
                && director.CapturedMoralLevel == 4);

            resolved = _march.TryExecute();
            Check($"{label}: rematar a Malen", resolved && malen.IsDead);
            Check($"{label}: desenlace Executed con el nivel capturado (4) aunque la decisión baja la moral al {(int)_morality.Level}",
                _session.MalenOutcome == Act3MalenOutcome.Executed && _session.FinalMoralLevel == 4
                && (int)_morality.Level == 3 && director.LastMalenDecision == MercyDecision.Execute
                && malenDecisions == 1);
            Check($"{label}: paso MalenDecided, fase Decided y jefe resuelto",
                _session.Act3Step == Act3Step.MalenDecided && director.Phase == Act3VaultPhase.Decided
                && boss.Phase == Act3MalenBossPhase.Resolved);
            Check($"{label}: la cámara lenta termina y el tiempo vuelve a 1",
                !_march.IsInVerdict && Mathf.Approximately(Time.timeScale, 1f));
            Check($"{label}: las fases van en orden (Weighty, ToArena, Discovery, Duel, Decided)",
                phases.Count == 5 && phases[0] == Act3VaultPhase.Weighty && phases[1] == Act3VaultPhase.ToArena
                && phases[2] == Act3VaultPhase.Discovery && phases[3] == Act3VaultPhase.Duel
                && phases[4] == Act3VaultPhase.Decided);

            yield return WaitForScene("Act3_Epilogue", _loopData.FadeDuration + 8f);
            Check($"{label}: tras el fundido se carga Act3_Epilogue", _ok);
            VerifyEpilogue($"{label} (flujo real)", Act3MalenOutcome.Executed, 4, expected, null);
        }

        // ------------------------------------------------------------------ Bóveda: revivir y perdonar

        private static IEnumerator CaseVaultReviveAndSpare()
        {
            const string label = "Bóveda B";
            ResetSession(Act3Step.VaultWeightyDecided);
            _session.RecordKipTruthChoice(KipTruthChoice.Told);
            _session.RecordKipReaction(KipFinalReaction.Stays);
            _session.StoreMorality(ValueForLevel(4));
            VaultRefs refs = new VaultRefs();
            yield return LoadVault(refs);
            Check($"{label}: escena cargada tras decidir", refs.Ok && _march != null && _morality != null);
            if (!refs.Ok || _march == null || _morality == null)
            {
                yield break;
            }

            Act3VaultDirector director = refs.Director;
            Act3MalenBoss boss = refs.Boss;
            TrainingAttacker malen = refs.Malen;
            int kipEvents = 0;
            director.KipReacted += reaction => kipEvents++;
            Check($"{label}: Kip ya reaccionó (Stays): sigue en escena", refs.Kip.gameObject.activeSelf);

            // Entrar caminando a la arena: sin descubrimiento, directo al duelo.
            Transform entry = FindRoot(DevSetup.Act3VaultPrefix + "ArenaEntry");
            TeleportMarch(entry.position);
            yield return WaitForReal(() => director.ArenaEntered, 2f);
            Check($"{label}: entrar en el punto de la arena empieza el duelo sin descubrimiento",
                _ok && director.Phase == Act3VaultPhase.Duel && kipEvents == 0 && malen.gameObject.activeSelf
                && boss.Phase == Act3MalenBossPhase.Fighting);
            TameMalen(refs);
            malen.AutoAttack = false;

            // Muere sin decisión: revive en la fase final.
            malen.Health.Kill();
            yield return WaitForReal(() => boss.Phase == Act3MalenBossPhase.Final, 2f);
            Check($"{label}: si Malen muere sin decisión revive en la fase final con la vida llena",
                _ok && !malen.IsDead && malen.Health.Current >= malen.Health.Max - 0.01f
                && _session.MalenOutcome == Act3MalenOutcome.None && _session.Act3Step == Act3Step.VaultWeightyDecided
                && director.Phase == Act3VaultPhase.Duel);
            yield return WaitForReal(() => !malen.MercyLocked && malen.CurrentPhase != TrainingAttacker.Phase.Stunned, 5f);
            Check($"{label}: tras el aturdimiento de reincorporarse queda desbloqueado", _ok);

            // Parry: perdonar. Nivel 4 en el borde: perdonar (+8) lo sube a 5.
            _morality.SetValueForDebug(_moralityData.Level5Min - 5);
            Check($"{label}: la moral está en el nivel 4 antes del parry", (int)_morality.Level == 4);
            yield return StunEnemyReady(malen);
            Check($"{label}: parry perfecto: vulnerable y cámara lenta (escala < 1)",
                _ok && _march.IsInVerdict && Time.timeScale < 1f && director.CapturedMoralLevel == 4);
            bool resolved = _march.TrySpare();
            Check($"{label}: perdonar a Malen", resolved && malen.CurrentPhase == TrainingAttacker.Phase.Spared);
            Check($"{label}: desenlace Spared con el nivel capturado (4) aunque la decisión sube la moral al {(int)_morality.Level}",
                _session.MalenOutcome == Act3MalenOutcome.Spared && _session.FinalMoralLevel == 4
                && (int)_morality.Level == 5 && director.LastMalenDecision == MercyDecision.Spare);
            Check($"{label}: paso MalenDecided y fase Decided",
                _session.Act3Step == Act3Step.MalenDecided && director.Phase == Act3VaultPhase.Decided);

            yield return WaitForScene("Act3_Epilogue", _loopData.FadeDuration + 8f);
            Check($"{label}: tras el fundido se carga Act3_Epilogue", _ok);
            VerifyEpilogue($"{label} (flujo real)", Act3MalenOutcome.Spared, 4, KipFinalReaction.Stays, Act3KipSeat.Side);
        }

        // ------------------------------------------------------------------ Epílogo

        private static IEnumerator LoadEpilogue(Act3MalenOutcome outcome, int level, KipFinalReaction reaction)
        {
            ResetSession(Act3Step.MalenDecided);
            _session.RecordKipTruthChoice(reaction == KipFinalReaction.None ? KipTruthChoice.Silent : KipTruthChoice.Told);
            if (reaction != KipFinalReaction.None)
            {
                _session.RecordKipReaction(reaction);
            }

            _session.RecordMalenOutcome(outcome, level);
            _session.StoreMorality(ValueForLevel(level));
            yield return LoadScene("Act3_Epilogue");
            _march = Find<PlayerController>();
        }

        private static IEnumerator CaseEpilogue()
        {
            // Compasivo, perdona y Kip se queda: fuego cálido, brotes, Kip al lado.
            yield return LoadEpilogue(Act3MalenOutcome.Spared, 5, KipFinalReaction.Stays);
            VerifyEpilogue("Epílogo 1", Act3MalenOutcome.Spared, 5, KipFinalReaction.Stays, Act3KipSeat.Side);
            Act3Ending first = default;
            _data.TryGetEnding(Act3MoralBand.Compassionate, Act3MalenOutcome.Spared, out first);
            Check("Epílogo 1: fuego cálido, brotes y Malen presente (compasivo + perdonar)",
                first.fire == Act3FireState.Warm && first.sprouts && first.malenInEpilogue
                && Find<Act3EpilogueDirector>().FireState == Act3FireState.Warm && Find<Act3EpilogueDirector>().SproutsActive);

            // Despiadado, remata y Kip se venga: fuego muerto y esparcido, Kip ausente.
            yield return LoadEpilogue(Act3MalenOutcome.Executed, 1, KipFinalReaction.Avenges);
            VerifyEpilogue("Epílogo 2", Act3MalenOutcome.Executed, 1, KipFinalReaction.Avenges, Act3KipSeat.Absent);
            Check("Epílogo 2: fuego Dead, fuego disperso, ceniza y Kip ausente",
                Find<Act3EpilogueDirector>().FireState == Act3FireState.Dead && Find<Act3EpilogueDirector>().WhiteAshActive
                && FindRoot("Epilogue_ScatteredFire").gameObject.activeSelf
                && Find<Act3EpilogueDirector>().KipSeat == Act3KipSeat.Absent);

            // Kip se va: ausente y deja una pieza rota.
            yield return LoadEpilogue(Act3MalenOutcome.Executed, 3, KipFinalReaction.Leaves);
            VerifyEpilogue("Epílogo 3", Act3MalenOutcome.Executed, 3, KipFinalReaction.Leaves, Act3KipSeat.Absent);
            Check("Epílogo 3: Kip ausente y pieza rota en escena",
                Find<Act3EpilogueDirector>().KipSeat == Act3KipSeat.Absent && FindRoot("Epilogue_BrokenPiece").gameObject.activeSelf);

            // Nivel 3 y Kip se queda: enfrente.
            yield return LoadEpilogue(Act3MalenOutcome.Executed, 3, KipFinalReaction.Stays);
            VerifyEpilogue("Epílogo 4", Act3MalenOutcome.Executed, 3, KipFinalReaction.Stays, Act3KipSeat.Across);
            Check("Epílogo 4: nivel 3 y Kip se queda → enfrente del fuego",
                Find<Act3EpilogueDirector>().KipSeat == Act3KipSeat.Across);

            // Despiadado que perdona y Kip se queda: ceniza blanca, Malen presente, Kip enfrente.
            yield return LoadEpilogue(Act3MalenOutcome.Spared, 1, KipFinalReaction.Stays);
            VerifyEpilogue("Epílogo 5", Act3MalenOutcome.Spared, 1, KipFinalReaction.Stays, Act3KipSeat.Across);

            // Sin reacción registrada (abierto sin pasar por el último fuego): usa la tabla de descubrimiento.
            yield return LoadEpilogue(Act3MalenOutcome.Spared, 4, KipFinalReaction.None);
            KipFinalReaction discovered = _data.ReactionFor(KipTruthChoice.Silent, 4);
            VerifyEpilogue("Epílogo 6 (sin reacción registrada)", Act3MalenOutcome.Spared, 4, discovered, null);

            // Cierre: llegar al fuego (Compasivo + perdona + Kip se queda).
            yield return LoadEpilogue(Act3MalenOutcome.Spared, 5, KipFinalReaction.Stays);
            Act3EpilogueDirector director = Find<Act3EpilogueDirector>();
            ClosingSubtitle endCard = FindRoot("Epilogue_EndCard").GetComponent<ClosingSubtitle>();
            Check("Epílogo cierre: director y cartel presentes", director != null && endCard != null);
            if (director == null || endCard == null)
            {
                yield break;
            }

            UseFastData(director);
            Check("Epílogo cierre: aún no ha terminado", !director.HasEnded && _session.Act3Step == Act3Step.MalenDecided);
            Check("Epílogo cierre: ReachFire arranca el cierre y no se repite", director.ReachFire() && !director.ReachFire());
            yield return WaitForReal(() => endCard.CurrentText.Length > 0, 4f);
            Check("Epílogo cierre: aparece el cartel final del desenlace",
                _ok && endCard.CurrentText == director.AppliedEnding.endCardText);
            yield return WaitForReal(() => _session.Act3Step == Act3Step.Closed, 4f);
            Check("Epílogo cierre: AdvanceAct3(Closed)", _ok && director.HasEnded);
            yield return WaitForScene(CampSceneName, _loopData.FadeDuration + 8f);
            Check("Epílogo cierre: tras el fundido se carga Camp", _ok);
            SceneExit exit = Find<SceneExit>();
            Check("Epílogo cierre: con el Acto III cerrado la salida de Camp vuelve a la escena de CampLoopData",
                exit != null && exit.CurrentTargetSceneName == _loopData.RaidSceneName);
        }

        /// <summary>
        /// Comprueba la escena de epílogo ya cargada contra Act3Data.TryGetEnding y la reacción de Kip.
        /// expectedSeat (opcional) fija además la posición esperada de Kip.
        /// </summary>
        private static void VerifyEpilogue(string label, Act3MalenOutcome outcome, int level, KipFinalReaction reaction,
            Act3KipSeat? expectedSeat)
        {
            Act3EpilogueDirector director = Find<Act3EpilogueDirector>();
            Transform fire = FindRoot(DevSetup.Act3EpiloguePrefix + "Fire");
            Act3KipActor kip = Find<Act3KipActor>();
            bool refs = director != null && fire != null && kip != null;
            Check($"{label}: escena con director, fuego y Kip", refs);
            if (!refs)
            {
                return;
            }

            Act3MoralBand band = Act3Rules.BandFor(level);
            bool found = _data.TryGetEnding(band, outcome, out Act3Ending ending);
            bool avenged = reaction == KipFinalReaction.Avenges;
            Act3FireState expectedFire = avenged ? Act3FireState.Dead : ending.fire;
            Act3KipSeat seat = reaction == KipFinalReaction.Stays
                ? (band == Act3MoralBand.Compassionate ? Act3KipSeat.Side : Act3KipSeat.Across)
                : Act3KipSeat.Absent;

            Check($"{label}: el final aplicado es el de TryGetEnding ({band} x {outcome})",
                found && director.AppliedEnding.band == band && director.AppliedEnding.outcome == outcome
                && director.AppliedEnding.endCardText == ending.endCardText
                && director.AppliedEnding.malenLine == ending.malenLine);
            Check($"{label}: estado del fuego {expectedFire}",
                director.FireState == expectedFire
                && fire.Find("FireWarm").gameObject.activeSelf == (expectedFire == Act3FireState.Warm)
                && fire.Find("FireAustere").gameObject.activeSelf == (expectedFire == Act3FireState.Austere)
                && fire.Find("FireDead").gameObject.activeSelf == (expectedFire == Act3FireState.Dead));
            Check($"{label}: brotes {ending.sprouts}, ceniza {ending.whiteAsh}, Malen {ending.malenInEpilogue}",
                director.SproutsActive == ending.sprouts && director.WhiteAshActive == ending.whiteAsh
                && director.MalenPresent == ending.malenInEpilogue
                && FindRoot(DevSetup.Act3EpiloguePrefix + "Sprouts").gameObject.activeSelf == ending.sprouts
                && FindRoot(DevSetup.Act3EpiloguePrefix + "WhiteAsh").gameObject.activeSelf == ending.whiteAsh
                && FindRoot(DevSetup.Act3EpiloguePrefix + "MalenWounded").gameObject.activeSelf == ending.malenInEpilogue);
            Check($"{label}: Kip en el asiento {seat}",
                director.KipSeat == seat && kip.gameObject.activeSelf == (seat != Act3KipSeat.Absent)
                && (!expectedSeat.HasValue || expectedSeat.Value == director.KipSeat));
            Check($"{label}: fuego esparcido solo si Kip se venga ({avenged}) y pieza rota solo si se va",
                FindRoot(DevSetup.Act3EpiloguePrefix + "ScatteredFire").gameObject.activeSelf == avenged
                && FindRoot(DevSetup.Act3EpiloguePrefix + "BrokenPiece").gameObject.activeSelf
                == (reaction == KipFinalReaction.Leaves));
        }
    }
}

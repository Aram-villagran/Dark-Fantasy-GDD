using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode de la moralidad en combate y del Veredicto (rematar, perdonar, topes, cámara lenta del
    /// Veredicto, recompensas, bestias y estilos).
    /// Misma infraestructura que <see cref="ParryPlaymodeChecks"/>: estado en SessionState y espera a que
    /// el editor se asiente antes de entrar en Play Mode.
    /// </summary>
    public static class MoralityPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.MoralityPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.MoralityPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.MoralityPlay.PendingEnter";
        private const double TimeoutSeconds = 300.0;
        private const double SettleSeconds = 10.0;

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;
        private static float _originalTimeScale = 1f;
        private static float _originalFixedDeltaTime = 0.02f;

        private static PlayerController _player;
        private static PlayerMorality _morality;
        private static TrainingAttacker _attacker;
        private static TrainingAttackerData _commonData;
        private static TrainingAttackerData _weightyData;
        private static int _decisionEvents;
        private static int _lastDelta;
        private static int _ramHits;
        private static int _ramConnected;
        private static int _mercyEvents;
        private static int _radianceUses;
        private static int _verdictStarts;
        private static int _verdictEnds;
        private static VerdictOutcome _lastOutcome;
        private static float _verdictStartReal;
        private static float _verdictEndReal;
        private static int _vulnerabilityStarts;
        private static Keyboard _keyboard;
        private static InputSettings.EditorInputBehaviorInPlayMode _savedEditorBehavior;
        private static InputSettings.BackgroundBehavior _savedBackground;
        private static bool _settingsSaved;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);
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
            _originalTimeScale = Time.timeScale;
            _originalFixedDeltaTime = Time.fixedDeltaTime;
            _player = null;
            _attacker = null;
            _morality = null;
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
                Check("excepción en la prueba: " + exception.Message, false);
                Finish();
            }
        }

        private static void Finish()
        {
            _running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;

            // Restaura siempre el tiempo y el teclado virtual, pase lo que pase.
            Time.timeScale = _originalTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime;
            TeardownKeyboard();

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[MoralityChecks] Fallos (morality playmode): {_failures}");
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
            Debug.Log($"[MoralityChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            while (!condition())
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }
        }

        private static bool PlayerFree()
        {
            return _player.CurrentState == _player.IdleState || _player.CurrentState == _player.MoveState;
        }

        /// <summary>Deja al enemigo a la izquierda de March a la distancia dada, quieto.</summary>
        private static void PlaceAttacker(Vector2 offset)
        {
            Rigidbody2D body = _attacker.GetComponent<Rigidbody2D>();
            Vector2 position = (Vector2)_player.transform.position + offset;
            body.position = position;
            body.linearVelocity = Vector2.zero;
            _attacker.transform.position = position;
            Physics2D.SyncTransforms();
        }

        /// <summary>Repone enemigo, moral y jugador para un caso nuevo.</summary>
        private static IEnumerator Prepare(TrainingAttackerData data, int moralValue)
        {
            _attacker.SetDataForTest(data);
            _attacker.ResetForTest();
            _morality.SetValueForDebug(moralValue);
            _morality.BeginRaid();
            yield return WaitUntil(PlayerFree);
            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            PlaceAttacker(Vector2.left * 1.4f);
            _player.SetFacingDirection(Vector2.left);
        }

        // ------------------------------------------------------------------ Teclado virtual

        private static void SetupKeyboard()
        {
            if (_keyboard != null)
            {
                return;
            }

            InputSettings settings = InputSystem.settings;
            _savedEditorBehavior = settings.editorInputBehaviorInPlayMode;
            _savedBackground = settings.backgroundBehavior;
            _settingsSaved = true;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

            _keyboard = InputSystem.AddDevice<Keyboard>("MoralityTestKeyboard");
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

        /// <summary>Pulsa y suelta una tecla dejando pasar dos frames (pulsación + suelta).</summary>
        private static IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return null;
            Hold();
            yield return null;
        }

        /// <summary>Rutas de binding de una acción privada de PlayerInputReader (para comprobar los controles).</summary>
        private static List<string> BindingPaths(string actionField)
        {
            List<string> paths = new List<string>();
            System.Reflection.FieldInfo field = typeof(PlayerInputReader).GetField(
                actionField, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            InputAction action = field != null ? field.GetValue(_player.Input) as InputAction : null;
            if (action == null)
            {
                return paths;
            }

            foreach (InputBinding binding in action.bindings)
            {
                paths.Add(binding.path);
            }

            return paths;
        }

        // ------------------------------------------------------------------ Utilidades del Veredicto

        /// <summary>Parry perfecto: deja al enemigo aturdido (vulnerable) y abre el Veredicto.</summary>
        private static IEnumerator Stun()
        {
            yield return WaitUntil(PlayerFree);
            PlaceAttacker(Vector2.left * 1.4f);
            _player.SetFacingDirection(Vector2.left);
            bool parry = _player.TryStartParry();
            if (!parry)
            {
                yield return Wait(0.6f);
                parry = _player.TryStartParry();
            }

            _attacker.StrikeNow();
            Check("parry perfecto aturde al enemigo", parry && _attacker.IsVulnerable);
            Check("el parry perfecto a un consciente abre el Veredicto",
                _player.IsInVerdict && _player.VerdictTarget == _attacker);
        }

        /// <summary>Espera (tiempo sin escalar) a que pase el bloqueo de entrada del Veredicto.</summary>
        private static IEnumerator PassInputLock()
        {
            yield return WaitUnscaled(_player.MercyData.VerdictInputLock + 0.05f);
        }

        /// <summary>Parry perfecto y bloqueo de entrada superado: listo para decidir con TryExecute/TrySpare.</summary>
        private static IEnumerator StunReady()
        {
            yield return Stun();
            yield return PassInputLock();
        }

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            Scene scene = SceneManager.GetActiveScene();
            TestSceneRestarter restarter = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (_player == null) _player = root.GetComponentInChildren<PlayerController>(true);
                if (_attacker == null) _attacker = root.GetComponentInChildren<TrainingAttacker>(true);
                if (_morality == null) _morality = root.GetComponentInChildren<PlayerMorality>(true);
                if (restarter == null) restarter = root.GetComponentInChildren<TestSceneRestarter>(true);
                foreach (TrainingDummy dummy in root.GetComponentsInChildren<TrainingDummy>(true))
                {
                    // El muñeco de la escena queda a mano de la sonda de la embestida y recibiría el golpe en lugar del enemigo.
                    dummy.gameObject.SetActive(false);
                }
            }

            bool present = _player != null && _attacker != null && _morality != null
                && _morality.Meter != null && _player.MercyData != null && _player.RadianceData != null;
            Check("jugador, enemigo y moralidad presentes", present);
            if (!present)
            {
                yield break;
            }

            // El restarter recargaría la escena al morir el enemigo.
            if (restarter != null) restarter.enabled = false;

            _commonData = _attacker.Data;
            _weightyData = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.WeightyTrainingAttackerAssetPath);
            Check("asset WeightyTrainingAttacker con peso", _weightyData != null && _weightyData.Weight == EnemyWeight.Weighty);
            Check("enemigo inicial común", _attacker.Weight == EnemyWeight.Common);
            if (_weightyData == null)
            {
                yield break;
            }

            _attacker.AutoAttack = false;
            _morality.DecisionApplied += (decision, weight, delta) => { _decisionEvents++; _lastDelta = delta; };
            _player.DashRamHit += hits => { _ramHits++; _ramConnected = hits; };
            _player.RadianceUsed += (damage, selfDamage, hits) => _radianceUses++;
            _player.MercyDecisionMade += (decision, weight, delta) => _mercyEvents++;
            _player.VerdictStarted += attacker =>
            {
                _verdictStarts++;
                _verdictStartReal = Time.unscaledTime;
            };
            _player.VerdictEnded += (attacker, outcome) =>
            {
                _verdictEnds++;
                _lastOutcome = outcome;
                _verdictEndReal = Time.unscaledTime;
            };
            _attacker.VulnerabilityStarted += attacker => _vulnerabilityStarts++;

            yield return CaseData();
            yield return CaseA();
            yield return CaseB();
            yield return CaseC();
            yield return CaseD();
            yield return CaseInput();
            yield return CaseRewards();
            yield return CaseBeast();
            yield return CaseInterrupt();
            yield return CaseE();
        }

        // Datos y controles del Veredicto.
        private static IEnumerator CaseData()
        {
            PlayerMercyData mercy = _player.MercyData;
            Check("datos: Veredicto dura 1.2 s, bloqueo 0.15 s, escala 0.3",
                Mathf.Approximately(mercy.VerdictDuration, 1.2f) && Mathf.Approximately(mercy.VerdictInputLock, 0.15f)
                && Mathf.Approximately(mercy.VerdictTimeScale, 0.3f));
            Check("datos: guardia baja de perdonar 0.3 s y chatarra de remate scrap_iron",
                Mathf.Approximately(mercy.SpareGuardDelay, 0.3f) && mercy.ExecuteScrapTypeId == "scrap_iron"
                && mercy.ExecuteScrapAmount > 0 && mercy.ExecuteHealAmount > 0f);

            List<string> attack = BindingPaths("_attackAction");
            List<string> parry = BindingPaths("_parryAction");
            List<string> radiance = BindingPaths("_radianceAction");
            List<string> dash = BindingPaths("_dashAction");
            List<string> execute = BindingPaths("_verdictExecuteAction");
            List<string> spare = BindingPaths("_verdictSpareAction");
            Check("controles: ataque = clic izquierdo (sin J)",
                attack.Contains("<Mouse>/leftButton") && !attack.Contains("<Keyboard>/j"));
            Check("controles: parry = F y clic derecho (sin K)",
                parry.Contains("<Keyboard>/f") && parry.Contains("<Mouse>/rightButton") && !parry.Contains("<Keyboard>/k"));
            Check("controles: Resplandor = V y clic central (sin Q ni L)",
                radiance.Contains("<Keyboard>/v") && radiance.Contains("<Mouse>/middleButton")
                && !radiance.Contains("<Keyboard>/q") && !radiance.Contains("<Keyboard>/l"));
            Check("controles: dash = Espacio; Veredicto: Q rematar y R perdonar",
                dash.Contains("<Keyboard>/space") && execute.Contains("<Keyboard>/q") && spare.Contains("<Keyboard>/r"));
            yield return null;
        }

        // a) Sin decisión, el Veredicto se agota y el enemigo se recupera; sin contraataque.
        private static IEnumerator CaseA()
        {
            yield return Prepare(_commonData, 0);
            _decisionEvents = 0;
            _mercyEvents = 0;
            _verdictStarts = 0;
            _verdictEnds = 0;
            PlayerMercyData mercy = _player.MercyData;
            yield return Stun();
            Check("Veredicto: VerdictStarted emitido una vez", _verdictStarts == 1);
            Check($"Veredicto: cámara lenta a escala {mercy.VerdictTimeScale:F1}",
                Mathf.Abs(Time.timeScale - mercy.VerdictTimeScale) < 0.01f && Time.fixedDeltaTime < _originalFixedDeltaTime);
            Check("Veredicto: March quieto, sin atacar ni parry",
                _player.CurrentState == _player.VerdictState && !_player.TryStartAttack() && !_player.TryStartParry());
            Check("Veredicto: el enemigo sigue aturdido mientras dura", _attacker.StunHeld && _attacker.IsVulnerable);

            yield return WaitUntil(() => !_player.IsInVerdict);
            float real = _verdictEndReal - _verdictStartReal;
            Check($"Veredicto: dura ~{mercy.VerdictDuration:F1} s sin escalar ({real:F2} s)",
                Mathf.Abs(real - mercy.VerdictDuration) < 0.25f);
            Check("Veredicto sin decisión termina como Lapsed", _verdictEnds == 1 && _lastOutcome == VerdictOutcome.Lapsed);
            Check("Veredicto: restaura timeScale y fixedDeltaTime",
                Mathf.Approximately(Time.timeScale, 1f) && Mathf.Approximately(Time.fixedDeltaTime, _originalFixedDeltaTime));
            Check("sin hacer nada el enemigo se recupera", !_attacker.IsVulnerable && !_attacker.IsDead
                && _attacker.CurrentPhase != TrainingAttacker.Phase.Spared
                && _attacker.CurrentPhase != TrainingAttacker.Phase.Stunned);
            Check("la moral no cambia y no hay decisión", _morality.Value == 0 && _decisionEvents == 0 && _mercyEvents == 0);
            Check("tras agotarse, TryExecute y TrySpare no hacen nada", !_player.TryExecute() && !_player.TrySpare());

            // Sin contraataque: el primer ataque tras el parry hace el daño normal (no el doble).
            yield return WaitUntil(PlayerFree);
            PlaceAttacker(Vector2.left * 0.9f);
            _player.SetFacingDirection(Vector2.left);
            float before = _attacker.DamageTaken;
            Check("el ataque tras el parry se inicia", _player.TryStartAttack());
            yield return Wait(0.5f);
            float dealt = _attacker.DamageTaken - before;
            float expected = _player.AttackData.Damage * _player.Style.DamageMultiplier;
            Check($"sin contraataque: el daño es el normal (recibido {dealt}, esperado {expected})",
                Mathf.Abs(dealt - expected) < 0.01f);
        }

        // b) Común: rematar y perdonar.
        private static IEnumerator CaseB()
        {
            yield return Prepare(_commonData, 0);
            _verdictEnds = 0;
            yield return StunReady();
            bool executed = _player.TryExecute();
            Check("TryExecute remata al enemigo común", executed && _attacker.IsDead);
            Check("rematar común: Value -1", _morality.Value == -1);
            Check("rematar: el Veredicto termina como Executed y vuelve el tiempo",
                _verdictEnds == 1 && _lastOutcome == VerdictOutcome.Executed && Mathf.Approximately(Time.timeScale, 1f));
            Check("rematar: March recupera el control al instante", PlayerFree() && !_player.IsInVerdict);

            yield return Prepare(_commonData, 0);
            yield return StunReady();
            bool spared = _player.TrySpare();
            float spareTime = Time.time;
            Check("TrySpare perdona al enemigo común", spared && _attacker.CurrentPhase == TrainingAttacker.Phase.Spared);
            Check("perdonar común: Value +1", _morality.Value == 1);
            Check("perdonar: el Veredicto termina como Spared y vuelve el tiempo",
                _lastOutcome == VerdictOutcome.Spared && Mathf.Approximately(Time.timeScale, 1f) && !_player.IsInVerdict);

            // Guardia baja: no hay parry hasta pasado spareGuardDelay.
            float guard = _player.MercyData.SpareGuardDelay;
            yield return WaitUntil(PlayerFree);
            bool insideGuard = Time.time - spareTime < guard - 0.03f;
            bool blocked = !_player.TryStartParry();
            Check($"perdonar: sin parry durante {guard:F1} s (guardia baja)", !insideGuard || blocked);
            yield return Wait(guard + 0.1f);
            Check("perdonar: el parry vuelve pasado el retardo de guardia", _player.TryStartParry());
            yield return WaitUntil(PlayerFree);

            int hitsBefore = _attacker.HitCount;
            PlaceAttacker(Vector2.left * 0.9f);
            _player.SetFacingDirection(Vector2.left);
            Check("el ataque se inicia contra el perdonado", _player.TryStartAttack());
            yield return Wait(0.5f);
            Check("el enemigo perdonado ignora golpes", _attacker.HitCount == hitsBefore);
            yield return null;
        }

        // c) Tope de incursión con seis perdones comunes reales.
        private static IEnumerator CaseC()
        {
            yield return Prepare(_commonData, 0);
            int last = 0;
            for (int i = 0; i < 6; i++)
            {
                _attacker.ResetForTest();
                yield return WaitUntil(PlayerFree);
                yield return StunReady();
                _player.TrySpare();
                last = _lastDelta;
                yield return WaitUntil(PlayerFree);
            }

            Check("seis perdones: neto +5 y Value 5", _morality.Meter.RaidCommonNet == 5 && _morality.Value == 5);
            Check("el sexto perdón no suma", last == 0);
        }

        // d) Enemigo con peso: la cámara lenta del Veredicto es la misma que para un común.
        private static IEnumerator CaseD()
        {
            PlayerMercyData mercy = _player.MercyData;
            yield return Prepare(_weightyData, 0);
            yield return Stun();
            Check("cámara lenta: timeScale < 1", Time.timeScale < 1f);
            Check("cámara lenta activa (Veredicto abierto)", _player.IsInVerdict);
            yield return WaitUnscaled(mercy.VerdictDuration + 0.3f);
            Check($"tras {mercy.VerdictDuration:F1} s sin escalar el timeScale vuelve a 1",
                Mathf.Approximately(Time.timeScale, 1f) && !_player.IsInVerdict);
            yield return WaitUntil(() => !_attacker.IsVulnerable);

            yield return Prepare(_weightyData, 0);
            yield return StunReady();
            Check("cámara lenta activa otra vez", _player.IsInVerdict && Time.timeScale < 1f);
            bool executed = _player.TryExecute();
            Check("rematar con peso: Value -15", executed && _morality.Value == -15);
            Check("al resolver vuelve la escala de tiempo", Mathf.Approximately(Time.timeScale, 1f) && !_player.IsInVerdict);

            yield return Prepare(_weightyData, 0);
            yield return StunReady();
            bool spared = _player.TrySpare();
            Check("perdonar con peso: Value +8", spared && _morality.Value == 8);
            Check("tras perdonar la escala de tiempo es 1", Mathf.Approximately(Time.timeScale, 1f));
            Check("el timeScale nunca llega a 0", Time.timeScale > 0f);
        }

        // f) Entrada real (teclado virtual): bloqueo de 0.15 s, Q rematar, R perdonar, F parry, sin J/K.
        private static IEnumerator CaseInput()
        {
            SetupKeyboard();
            yield return Prepare(_commonData, 0);
            _mercyEvents = 0;
            _radianceUses = 0;
            yield return Stun();

            Check("entrada bloqueada al inicio del Veredicto", _player.IsVerdictInputLocked);
            Check("TryExecute/TrySpare directos también se descartan durante el bloqueo",
                !_player.TryExecute() && !_player.TrySpare());
            // Q y R juntos en el mismo frame: así ambas caen dentro del bloqueo aunque el editor vaya lento.
            Hold(Key.Q, Key.R);
            yield return null;
            Hold();
            yield return null;
            Check("Q y R durante el bloqueo de 0.15 s no rematan ni perdonan",
                _player.IsInVerdict && !_attacker.IsDead && _mercyEvents == 0
                && _attacker.CurrentPhase == TrainingAttacker.Phase.Stunned);

            yield return PassInputLock();
            Check("lo pulsado durante el bloqueo no se encola: sigue abierto sin decisión",
                _player.IsInVerdict && !_player.IsVerdictInputLocked && _mercyEvents == 0 && !_attacker.IsDead);

            yield return Tap(Key.Q);
            Check("Q pasado el bloqueo remata", _attacker.IsDead && _mercyEvents == 1 && _lastOutcome == VerdictOutcome.Executed);

            yield return Prepare(_commonData, 0);
            yield return StunReady();
            _mercyEvents = 0;
            yield return Tap(Key.R);
            Check("R pasado el bloqueo perdona",
                _attacker.CurrentPhase == TrainingAttacker.Phase.Spared && _mercyEvents == 1
                && _lastOutcome == VerdictOutcome.Spared);

            // Fuera del Veredicto, Q y R no hacen nada (ni Resplandor ni reinicio).
            yield return Prepare(_commonData, 0);
            _mercyEvents = 0;
            _radianceUses = 0;
            yield return Tap(Key.Q);
            yield return Tap(Key.R);
            Check("Q y R fuera del Veredicto no hacen nada",
                !_player.IsInVerdict && _mercyEvents == 0 && _radianceUses == 0 && !_attacker.IsDead);
            yield return Tap(Key.J);
            yield return Tap(Key.K);
            Check("J y K ya no hacen nada",
                _player.CurrentState != _player.AttackState && !_player.IsParryWindowActive && _radianceUses == 0);

            // V lanza el Resplandor; F para.
            yield return WaitUntil(PlayerFree);
            yield return Tap(Key.V);
            Check("V lanza el Resplandor", _radianceUses == 1);
            yield return Wait(_player.RadianceData.Cooldown + 0.1f);
            yield return WaitUntil(PlayerFree);
            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            yield return Tap(Key.F);
            Check("F inicia el parry", _player.CurrentState == _player.ParryState);
            yield return WaitUntil(PlayerFree);
            TeardownKeyboard();
        }

        // g) Recompensas: rematar da chatarra y vida; perdonar nada.
        private static IEnumerator CaseRewards()
        {
            PlayerMercyData mercy = _player.MercyData;
            RunSession session = ScriptableObject.CreateInstance<RunSession>();
            SerializedObject moralityObject = new SerializedObject(_morality);
            moralityObject.FindProperty("session").objectReferenceValue = session;
            moralityObject.ApplyModifiedPropertiesWithoutUndo();

            Health health = _player.Health;
            yield return Prepare(_commonData, 0);
            health.ApplyDirectDamage(20f, 1f);
            float hpBefore = health.Current;
            int scrapBefore = session.RaidScrapOf(mercy.ExecuteScrapTypeId);
            yield return StunReady();
            bool executed = _player.TryExecute();
            Check("rematar da chatarra de remate a la bolsa de la incursión",
                executed && session.RaidScrapOf(mercy.ExecuteScrapTypeId) == scrapBefore + mercy.ExecuteScrapAmount);
            Check($"rematar cura {mercy.ExecuteHealAmount:F1} de vida",
                Mathf.Abs(health.Current - (hpBefore + mercy.ExecuteHealAmount)) < 0.01f);

            // Tope en la vida máxima.
            yield return Prepare(_commonData, 0);
            health.ResetHealth();
            health.ApplyDirectDamage(2f, 1f);
            yield return StunReady();
            bool cappedExecute = _player.TryExecute();
            Check("la cura tiene tope en la vida máxima", cappedExecute && Mathf.Approximately(health.Current, health.Max));

            // Perdonar: nada.
            yield return Prepare(_commonData, 0);
            health.ApplyDirectDamage(20f, 1f);
            hpBefore = health.Current;
            scrapBefore = session.RaidScrapOf(mercy.ExecuteScrapTypeId);
            int totalBefore = session.RaidScrap;
            yield return StunReady();
            bool spared = _player.TrySpare();
            Check("perdonar no da chatarra ni cura",
                spared && session.RaidScrapOf(mercy.ExecuteScrapTypeId) == scrapBefore && session.RaidScrap == totalBefore
                && Mathf.Approximately(health.Current, hpBefore));

            moralityObject.FindProperty("session").objectReferenceValue = null;
            moralityObject.ApplyModifiedPropertiesWithoutUndo();
            UnityEngine.Object.DestroyImmediate(session);
            health.ResetHealth();
            yield return WaitUntil(PlayerFree);
        }

        // h) Bestia: el parry solo aturde.
        private static IEnumerator CaseBeast()
        {
            TrainingAttackerData beast = ScriptableObject.CreateInstance<TrainingAttackerData>();
            EditorUtility.CopySerialized(_commonData, beast);
            beast.SetConscious(false);

            yield return Prepare(beast, 0);
            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            _verdictStarts = 0;
            _vulnerabilityStarts = 0;
            _mercyEvents = 0;
            int parriedBefore = _attacker.ParriedCount;
            yield return WaitUntil(PlayerFree);
            PlaceAttacker(Vector2.left * 0.9f);
            _player.SetFacingDirection(Vector2.left);
            bool parry = _player.TryStartParry();
            if (!parry)
            {
                // Puede haber guardia baja del perdón anterior (spareGuardDelay).
                yield return Wait(0.6f);
                PlaceAttacker(Vector2.left * 0.9f);
                parry = _player.TryStartParry();
            }

            float stunStart = Time.time;
            _attacker.StrikeNow();
            Check("parry a bestia: queda aturdida", parry && _attacker.CurrentPhase == TrainingAttacker.Phase.Stunned
                && _attacker.ParriedCount == parriedBefore + 1);
            Check("parry a bestia: sin vulnerabilidad ni Veredicto ni cámara lenta",
                !_attacker.IsVulnerable && !_player.IsInVerdict && _verdictStarts == 0 && _vulnerabilityStarts == 0
                && Mathf.Approximately(Time.timeScale, 1f));
            Check("bestia: no se puede rematar ni perdonar", !_player.TryExecute() && !_player.TrySpare() && _mercyEvents == 0);

            // March ataca normal, con su cooldown normal.
            yield return WaitUntil(PlayerFree);
            float before = _attacker.DamageTaken;
            bool attack = _player.TryStartAttack();
            Check("bestia: March ataca con normalidad y respeta su cooldown", attack && !_player.TryStartAttack());
            yield return Wait(0.5f);
            Check("bestia: el ataque hace el daño normal",
                Mathf.Abs((_attacker.DamageTaken - before) - _player.AttackData.Damage * _player.Style.DamageMultiplier) < 0.01f);

            yield return WaitUntil(() => _attacker.CurrentPhase != TrainingAttacker.Phase.Stunned);
            float stunned = Time.time - stunStart;
            Check($"bestia: el aturdimiento expira solo (~{beast.StunOnParry:F1} s, medido {stunned:F2} s)",
                Mathf.Abs(stunned - beast.StunOnParry) < 0.4f);
            UnityEngine.Object.DestroyImmediate(beast);
        }

        // i) Interrupciones: un golpe de otro enemigo o la muerte del objetivo cierran el Veredicto sin decisión.
        private static IEnumerator CaseInterrupt()
        {
            yield return Prepare(_commonData, 0);
            _mercyEvents = 0;
            _verdictEnds = 0;
            yield return Stun();
            float hpBefore = _player.Health.Current;
            HitInfo other = new HitInfo(_attacker.transform, 5f, Vector2.right);
            HitResult result = _player.ReceiveHit(in other);
            Check("golpe de otro enemigo durante el Veredicto: March lo recibe", result == HitResult.Hit
                && _player.Health.Current < hpBefore);
            Check("el golpe interrumpe el Veredicto sin decisión",
                !_player.IsInVerdict && _verdictEnds == 1 && _lastOutcome == VerdictOutcome.Interrupted && _mercyEvents == 0);
            Check("interrumpido: vuelve la escala de tiempo y el enemigo se recupera",
                Mathf.Approximately(Time.timeScale, 1f) && !_attacker.IsVulnerable
                && _attacker.CurrentPhase != TrainingAttacker.Phase.Stunned);

            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            yield return WaitUntil(PlayerFree);
            yield return Prepare(_commonData, 0);
            _verdictEnds = 0;
            yield return Stun();
            _attacker.Health.Kill();
            yield return WaitUntil(() => !_player.IsInVerdict);
            Check("si el objetivo muere, el Veredicto se interrumpe sin decisión",
                _verdictEnds == 1 && _lastOutcome == VerdictOutcome.Interrupted && _mercyEvents == 0
                && Mathf.Approximately(Time.timeScale, 1f));
            yield return WaitUntil(PlayerFree);
        }

        // e) Estilos por nivel.
        private static IEnumerator CaseE()
        {
            float baseSpeed = _player.MovementData.MoveSpeed;
            bool sameSpeed = true;
            int[] values = { -80, -40, 0, 40, 80 };
            MoralLevel[] levels =
            {
                MoralLevel.WhiteLight, MoralLevel.RustedIron, MoralLevel.WarmAsh, MoralLevel.SereneEmber, MoralLevel.DawnVigil
            };
            for (int i = 0; i < values.Length; i++)
            {
                _morality.SetValueForDebug(values[i]);
                Check($"valor {values[i]} -> nivel {levels[i]}", _morality.Level == levels[i]);
                sameSpeed &= Mathf.Approximately(_player.MovementData.MoveSpeed, baseSpeed);
            }

            Check("moveSpeed idéntico en los 5 niveles", sameSpeed);

            // Nivel 1: daño x1.35, Resplandor con autodaño y embestida.
            yield return Prepare(_commonData, -80);
            Check("nivel 1: Style.DamageMultiplier 1.35", Mathf.Approximately(_player.Style.DamageMultiplier, 1.35f));
            PlaceAttacker(Vector2.left * 0.9f);
            float damageBefore = _attacker.DamageTaken;
            Check("nivel 1: TryStartAttack", _player.TryStartAttack());
            yield return Wait(0.5f);
            float dealt = _attacker.DamageTaken - damageBefore;
            float expected = _player.AttackData.Damage * 1.35f;
            Check($"nivel 1: el ataque inflige daño x1.35 (recibido {dealt}, esperado {expected})", Mathf.Abs(dealt - expected) < 0.01f);

            yield return WaitUntil(PlayerFree);
            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            float healthBefore = _player.Health.Current;
            Check("nivel 1: TryUseRadiance", _player.TryUseRadiance(1f));
            Check("nivel 1: el Resplandor baja la vida de March", _player.Health.Current < healthBefore);

            yield return Wait(1.7f);
            yield return Prepare(_commonData, -80);
            yield return WaitUntil(PlayerFree);
            PlaceAttacker(Vector2.right * 1.1f);
            _ramHits = 0;
            float ramBefore = _attacker.DamageTaken;
            int ramHitCountBefore = _attacker.HitCount;
            Vector2 ramStart = _attacker.transform.position;

            _player.SetFacingDirection(Vector2.right);
            _player.ChangeState(_player.DashState);
            yield return Wait(0.1f);
            yield return WaitUntil(PlayerFree);
            Check("nivel 1: el dash embiste (DashRamHit)", _ramHits == 1);
            Check($"nivel 1: la embestida inflige su daño (recibido {_attacker.DamageTaken - ramBefore}, esperado {_player.Style.DashRamDamage}; fase {_attacker.CurrentPhase}, invulnerable {_attacker.Health.IsInvulnerable}, ramHits {_ramHits}, connected {_ramConnected}, vida {_attacker.Health.Current}, HitCount +{_attacker.HitCount - ramHitCountBefore}, enemigo {ramStart}->{(Vector2)_attacker.transform.position}, March {(Vector2)_player.transform.position}, estilo {_player.Style.DashRamDamage})",
                Mathf.Abs((_attacker.DamageTaken - ramBefore) - _player.Style.DashRamDamage) < 0.01f);

            // Duración del dash: nivel 1 más corto que nivel 5.
            _attacker.ResetForTest();
            yield return WaitUntil(() => !_player.IsInvulnerable);
            _morality.SetValueForDebug(-80);
            float shortDash = 0f;
            yield return MeasureDash(value => shortDash = value);
            yield return Wait(_player.MovementData.DashCooldown);

            // Nivel 3 y 5: sin autodaño.
            yield return Wait(1.7f);
            _morality.SetValueForDebug(0);
            yield return WaitUntil(PlayerFree);
            healthBefore = _player.Health.Current;
            Check("nivel 3: TryUseRadiance (modulado)", _player.TryUseRadiance(0.5f));
            Check("nivel 3: el Resplandor no baja la vida de March", Mathf.Approximately(_player.Health.Current, healthBefore));

            yield return Wait(1.7f);
            _morality.SetValueForDebug(80);
            yield return WaitUntil(PlayerFree);
            healthBefore = _player.Health.Current;
            Check("nivel 5: TryUseRadiance", _player.TryUseRadiance(1f));
            Check("nivel 5: el Resplandor no baja la vida de March", Mathf.Approximately(_player.Health.Current, healthBefore));

            float longDash = 0f;
            yield return MeasureDash(value => longDash = value);
            Check("dash: nivel 1 más corto que nivel 5", shortDash > 0f && shortDash < longDash);
            Check("nivel 5: invulnerabilidad extra tras el dash", _extraInvulnerableAfterDash);

            // Nivel 5: daño recibido x0.7.
            yield return WaitUntil(PlayerFree);
            yield return WaitUntil(() => !_player.IsInvulnerable && !_player.Health.IsInvulnerable);
            _attacker.ResetForTest();
            PlaceAttacker(Vector2.left * 1.4f);
            _player.SetFacingDirection(Vector2.left);
            healthBefore = _player.Health.Current;
            _attacker.StrikeNow();
            float taken = healthBefore - _player.Health.Current;
            Check("nivel 5: daño recibido x0.7", Mathf.Abs(taken - _commonData.Damage * 0.7f) < 0.01f);
        }

        private static bool _extraInvulnerableAfterDash;

        /// <summary>Hace un dash sin obstáculos y devuelve su duración; anota si queda invulnerabilidad extra.</summary>
        private static IEnumerator MeasureDash(Action<float> result)
        {
            yield return WaitUntil(PlayerFree);
            _attacker.ResetForTest();
            _player.SetFacingDirection(Vector2.down);
            float start = Time.time;
            _player.ChangeState(_player.DashState);
            yield return null;
            yield return WaitUntil(() => _player.CurrentState != _player.DashState);
            result(Time.time - start);
            _extraInvulnerableAfterDash = _player.IsInvulnerable;
        }
    }
}

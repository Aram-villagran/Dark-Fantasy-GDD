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
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode de la moralidad en combate (rematar, perdonar, topes, cámara lenta y estilos).
    /// Misma infraestructura que <see cref="ParryPlaymodeChecks"/>: estado en SessionState y espera a que
    /// el editor se asiente antes de entrar en Play Mode.
    /// </summary>
    public static class MoralityPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.MoralityPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.MoralityPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.MoralityPlay.PendingEnter";
        private const double TimeoutSeconds = 180.0;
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
        private static WeightyMercySlowMotion _slowMotion;
        private static TrainingAttackerData _commonData;
        private static TrainingAttackerData _weightyData;
        private static int _decisionEvents;
        private static int _lastDelta;
        private static int _ramHits;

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
            _slowMotion = null;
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

            // Restaura siempre el tiempo, pase lo que pase.
            Time.timeScale = _originalTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime;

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

        /// <summary>Parry perfecto: deja al enemigo aturdido (vulnerable).</summary>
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
                if (_slowMotion == null) _slowMotion = root.GetComponentInChildren<WeightyMercySlowMotion>(true);
                if (_morality == null) _morality = root.GetComponentInChildren<PlayerMorality>(true);
                if (restarter == null) restarter = root.GetComponentInChildren<TestSceneRestarter>(true);
            }

            bool present = _player != null && _attacker != null && _slowMotion != null && _morality != null
                && _morality.Meter != null && _player.MercyData != null && _player.RadianceData != null;
            Check("jugador, enemigo, moralidad y cámara lenta presentes", present);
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
            _player.DashRamHit += hits => _ramHits++;

            yield return CaseA();
            yield return CaseB();
            yield return CaseC();
            yield return CaseD();
            yield return CaseE();
        }

        // a) Sin decisión, el enemigo se recupera y la moral no cambia.
        private static IEnumerator CaseA()
        {
            yield return Prepare(_commonData, 0);
            _decisionEvents = 0;
            yield return Stun();
            yield return WaitUntil(() => !_attacker.IsVulnerable);
            Check("sin hacer nada el enemigo se recupera", !_attacker.IsVulnerable && !_attacker.IsDead
                && _attacker.CurrentPhase != TrainingAttacker.Phase.Spared);
            Check("la moral no cambia", _morality.Value == 0 && _decisionEvents == 0);
        }

        // b) Común: rematar y perdonar.
        private static IEnumerator CaseB()
        {
            yield return Prepare(_commonData, 0);
            yield return Stun();
            bool executed = _player.TryExecute();
            Check("TryExecute remata al enemigo común", executed && _attacker.IsDead);
            Check("rematar común: Value -1", _morality.Value == -1);

            yield return Prepare(_commonData, 0);
            yield return Stun();
            bool spared = _player.TrySpare();
            Check("TrySpare perdona al enemigo común", spared && _attacker.CurrentPhase == TrainingAttacker.Phase.Spared);
            Check("perdonar común: Value +1", _morality.Value == 1);
            int hitsBefore = _attacker.HitCount;
            PlaceAttacker(Vector2.left * 0.9f);
            yield return WaitUntil(PlayerFree);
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
                yield return Stun();
                _player.TrySpare();
                last = _lastDelta;
                yield return WaitUntil(PlayerFree);
            }

            Check("seis perdones: neto +5 y Value 5", _morality.Meter.RaidCommonNet == 5 && _morality.Value == 5);
            Check("el sexto perdón no suma", last == 0);
        }

        // d) Enemigo con peso.
        private static IEnumerator CaseD()
        {
            yield return Prepare(_weightyData, 0);
            yield return Stun();
            Check("cámara lenta: timeScale < 1", Time.timeScale < 1f);
            Check("cámara lenta activa", _slowMotion.IsActive);
            yield return WaitUnscaled(1.3f);
            Check("tras 1 s sin escalar el timeScale vuelve a 1", Mathf.Approximately(Time.timeScale, 1f) && !_slowMotion.IsActive);
            yield return WaitUntil(() => !_attacker.IsVulnerable);

            yield return Prepare(_weightyData, 0);
            yield return Stun();
            Check("cámara lenta activa otra vez", _slowMotion.IsActive && Time.timeScale < 1f);
            bool executed = _player.TryExecute();
            Check("rematar con peso: Value -15", executed && _morality.Value == -15);
            Check("al resolver vuelve la escala de tiempo", Mathf.Approximately(Time.timeScale, 1f) && !_slowMotion.IsActive);

            yield return Prepare(_weightyData, 0);
            yield return Stun();
            bool spared = _player.TrySpare();
            Check("perdonar con peso: Value +8", spared && _morality.Value == 8);
            Check("tras perdonar la escala de tiempo es 1", Mathf.Approximately(Time.timeScale, 1f));
            Check("el timeScale nunca llega a 0", Time.timeScale > 0f);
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
            // La ventana de contraataque del último parry duplicaría el daño: se espera a que cierre.
            yield return WaitUntil(() => !_player.IsCounterWindowOpen);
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
            _player.SetFacingDirection(Vector2.right);
            _player.ChangeState(_player.DashState);
            yield return Wait(0.1f);
            yield return WaitUntil(PlayerFree);
            Check("nivel 1: el dash embiste (DashRamHit)", _ramHits == 1);
            Check("nivel 1: la embestida inflige su daño",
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

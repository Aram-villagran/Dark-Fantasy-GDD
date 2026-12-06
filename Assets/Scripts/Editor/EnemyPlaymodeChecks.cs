using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del enemigo de prueba (acercarse, telegrafiar, golpear, parry, 360 y esquiva).
    /// Misma infraestructura que <see cref="ParryPlaymodeChecks"/>: estado en SessionState y espera a que
    /// el editor se asiente antes de entrar en Play Mode.
    /// </summary>
    public static class EnemyPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.EnemyPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.EnemyPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.EnemyPlay.PendingEnter";
        private const double TimeoutSeconds = 60.0;
        private const double SettleSeconds = 10.0;

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;

        private static PlayerController _player;
        private static TrainingAttacker _attacker;

        // Registro de eventos del enemigo y del jugador.
        private static int _strikeCount;
        private static HitResult _lastStrike;
        private static float _lastStrikeTime;
        private static int _telegraphCount;
        private static float _telegraphStartTime;
        private static float _firstTelegraphDistance;
        private static int _playerHitCount;
        private static HitResult _lastPlayerHit;

        /// <summary>Abre la escena y entra en Play Mode; la prueba continúa al entrar.</summary>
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
            _strikeCount = 0;
            _telegraphCount = 0;
            _playerHitCount = 0;
            _player = null;
            _attacker = null;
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
                Check("timeout global de 60 s", false);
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

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[CombatChecks] Fallos (enemy playmode): {_failures}");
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
            Debug.Log($"[CombatChecks] {(passed ? "PASS" : "FAIL")} {name}");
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

        private static float Distance()
        {
            return Vector2.Distance(_player.transform.position, _attacker.transform.position);
        }

        private static bool PlayerFree()
        {
            return !_player.IsExposed
                && (_player.CurrentState == _player.IdleState || _player.CurrentState == _player.MoveState);
        }

        private static void TeleportPlayer(Vector2 position)
        {
            _player.Body.position = position;
            _player.Body.linearVelocity = Vector2.zero;
            _player.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            Scene scene = SceneManager.GetActiveScene();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (_player == null) _player = root.GetComponentInChildren<PlayerController>(true);
                if (_attacker == null) _attacker = root.GetComponentInChildren<TrainingAttacker>(true);
            }

            Check("jugador y enemigo presentes en Play Mode", _player != null && _attacker != null);
            if (_player == null || _attacker == null)
            {
                yield break;
            }

            TrainingAttackerData data = _attacker.Data;
            PlayerParryData parryData = _player.ParryData;
            Rigidbody2D attackerBody = _attacker.GetComponent<Rigidbody2D>();

            _attacker.StrikeResolved += result =>
            {
                _strikeCount++;
                _lastStrike = result;
                _lastStrikeTime = Time.time;
            };
            _attacker.PhaseChanged += phase =>
            {
                if (phase == TrainingAttacker.Phase.Telegraph)
                {
                    _telegraphCount++;
                    _telegraphStartTime = Time.time;
                    if (_telegraphCount == 1)
                    {
                        _firstTelegraphDistance = Distance();
                    }
                }
            };
            _player.HitReceived += (hit, result) =>
            {
                _playerHitCount++;
                _lastPlayerHit = result;
            };

            // Posiciones de partida: jugador en (0,0), enemigo en diagonal.
            TeleportPlayer(Vector2.zero);
            Vector2 start = new Vector2(3f, -3f);
            attackerBody.position = start;
            attackerBody.linearVelocity = Vector2.zero;
            _attacker.transform.position = start;
            Physics2D.SyncTransforms();
            _attacker.AutoAttack = true;

            // 1) Se acerca y avisa.
            yield return WaitUntil(() => _attacker.CurrentPhase == TrainingAttacker.Phase.Approach);
            float distanceStart = Distance();
            yield return Wait(0.3f);
            Check("fase Approach y la distancia baja", Distance() < distanceStart - 0.2f);

            yield return WaitUntil(() => _telegraphCount >= 1);
            Check("entra en Telegraph a <= attackRange + tolerancia",
                _firstTelegraphDistance <= data.AttackRange + 0.15f);
            Vector2 firstDirection = _attacker.LockedDirection;
            yield return null;
            Check("indicadores activos durante el aviso",
                _attacker.CurrentPhase == TrainingAttacker.Phase.Telegraph && _attacker.IndicatorsActive);

            // 2) Sin parry: el aviso dura lo configurado y el golpe conecta.
            int playerHitsBefore = _playerHitCount;
            yield return WaitUntil(() => _strikeCount >= 1);
            Check("tiempo aviso->golpe >= telegraphDuration - tolerancia",
                _lastStrikeTime - _telegraphStartTime >= data.TelegraphDuration - 0.05f);
            Check("sin parry: StrikeResolved Hit", _lastStrike == HitResult.Hit);
            Check("el jugador emite HitReceived con Hit",
                _playerHitCount == playerHitsBefore + 1 && _lastPlayerHit == HitResult.Hit);

            // 3) Parry a tiempo: aturde, abre el Veredicto y NO da contraataque.
            yield return WaitUntil(() => _attacker.CurrentPhase == TrainingAttacker.Phase.Telegraph && PlayerFree());
            _player.SetFacingDirection((Vector2)_attacker.transform.position - (Vector2)_player.transform.position);
            yield return WaitUntil(() => _attacker.TelegraphRemaining > 0f && _attacker.TelegraphRemaining <= 0.08f);
            Check("TryStartParry en el aviso", _player.TryStartParry());
            int strikesBefore = _strikeCount;
            yield return WaitUntil(() => _strikeCount > strikesBefore);
            Check("parry a tiempo: StrikeResolved Parried", _lastStrike == HitResult.Parried);
            Check("el enemigo queda Stunned", _attacker.CurrentPhase == TrainingAttacker.Phase.Stunned);
            Check("ParriedCount es 1", _attacker.ParriedCount == 1);

            Check("el parry abre el Veredicto (cámara lenta)", _player.IsInVerdict && Time.timeScale < 1f);
            yield return WaitUntil(() => !_player.IsInVerdict);
            Check("sin decidir, el Veredicto se agota y el enemigo se recupera",
                Mathf.Approximately(Time.timeScale, 1f) && !_attacker.IsVulnerable
                && _attacker.CurrentPhase != TrainingAttacker.Phase.Stunned);

            // Sin contraataque: el daño del ataque tras el parry lo cubren ParryPlaymodeChecks y MoralityPlaymodeChecks;
            // aquí no se golpea al enemigo para que su knockback no altere el resto de la secuencia.
            yield return WaitUntil(PlayerFree);

            // 4) Parry demasiado pronto: el golpe cae en la recuperación.
            yield return WaitUntil(() => _attacker.CurrentPhase == TrainingAttacker.Phase.Telegraph && PlayerFree());
            _player.SetFacingDirection((Vector2)_attacker.transform.position - (Vector2)_player.transform.position);
            yield return WaitUntil(() => _attacker.TelegraphRemaining > 0f && _attacker.TelegraphRemaining <= 0.3f);
            Check("TryStartParry temprano", _player.TryStartParry());
            strikesBefore = _strikeCount;
            yield return WaitUntil(() => _strikeCount > strikesBefore);
            Check("parry temprano: StrikeResolved Hit", _lastStrike == HitResult.Hit);
            Check("parry temprano: March queda expuesto", _player.IsExposed);

            // 5) 360 grados: el jugador pasa al lado opuesto del enemigo (tras acabar el knockback).
            yield return Wait(0.2f);
            Vector2 enemyPosition = _attacker.transform.position;
            Vector2 oldOffset = (Vector2)_player.transform.position - enemyPosition;
            Vector2 oppositeOffset = -oldOffset.normalized * 1.4f;
            TeleportPlayer(enemyPosition + oppositeOffset);
            int telegraphsBefore = _telegraphCount;
            yield return WaitUntil(() => _telegraphCount > telegraphsBefore);
            Vector2 oppositeDirection = _attacker.LockedDirection;
            Check("el aviso bloquea otra dirección (> 90 grados)",
                Vector2.Angle(firstDirection, oppositeDirection) > 90f);
            strikesBefore = _strikeCount;
            playerHitsBefore = _playerHitCount;
            yield return WaitUntil(() => _strikeCount > strikesBefore);
            Check("golpe por el lado opuesto conecta",
                _lastStrike == HitResult.Hit && _playerHitCount == playerHitsBefore + 1);

            // 6) Esquiva: sale del cono durante el aviso.
            yield return WaitUntil(() => _attacker.CurrentPhase == TrainingAttacker.Phase.Telegraph);
            Vector2 locked = _attacker.LockedDirection;
            Vector2 perpendicular = new Vector2(-locked.y, locked.x);
            TeleportPlayer((Vector2)_attacker.transform.position + perpendicular * 1.4f);
            strikesBefore = _strikeCount;
            playerHitsBefore = _playerHitCount;
            yield return WaitUntil(() => _strikeCount > strikesBefore);
            Check("esquiva fuera del cono: StrikeResolved Ignored", _lastStrike == HitResult.Ignored);
            Check("esquiva: el jugador no recibe golpe", _playerHitCount == playerHitsBefore);
            Check("March sigue vivo tras los golpes", !_player.Health.IsDead);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode de vida, i-frames, knockback, muerte y reinicio de escena.
    /// Dos ciclos: (1) golpes sobre March hasta morir y recarga por el restarter; (2) matar al enemigo.
    /// Misma infraestructura que <see cref="EnemyPlaymodeChecks"/>.
    /// </summary>
    public static class HealthPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.HealthPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.HealthPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.HealthPlay.PendingEnter";
        private const double TimeoutSeconds = 90.0;
        private const double SettleSeconds = 10.0;
        private const float MeleeDistance = 1.4f;

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;

        private static PlayerController _player;
        private static TrainingAttacker _attacker;
        private static TestSceneRestarter _restarter;
        private static int _playerDiedCount;
        private static int _enemyDiedCount;
        private static bool _enemyReachedDead;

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
            _playerDiedCount = 0;
            _enemyDiedCount = 0;
            _enemyReachedDead = false;
            _player = null;
            _attacker = null;
            _restarter = null;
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
                Check("timeout global de 90 s", false);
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

            // Evita una recarga de escena mientras se sale de Play Mode.
            if (_restarter != null)
            {
                _restarter.enabled = false;
            }

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[CombatChecks] Fallos (health playmode): {_failures}");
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

        /// <summary>Golpe directo a un objetivo; helper no-iterador para poder usar parámetros "in".</summary>
        private static HitResult SendHit(IDamageable target, float damage, Vector2 direction)
        {
            HitInfo hit = new HitInfo(_attacker.transform, damage, direction);
            return target.ReceiveHit(in hit);
        }

        /// <summary>Coloca a March en el origen y al enemigo a su izquierda, ambos quietos.</summary>
        private static void PlaceFighters()
        {
            Teleport(_player.Body, Vector2.zero);
            Teleport(_attacker.GetComponent<Rigidbody2D>(), Vector2.left * MeleeDistance);
            Physics2D.SyncTransforms();
        }

        private static void PlaceAttacker()
        {
            Teleport(_attacker.GetComponent<Rigidbody2D>(), (Vector2)_player.transform.position + Vector2.left * MeleeDistance);
            Physics2D.SyncTransforms();
        }

        private static void Teleport(Rigidbody2D body, Vector2 position)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
            body.transform.position = position;
        }

        /// <summary>Busca jugador, enemigo y restarter en la escena activa y engancha los contadores.</summary>
        private static void FindReferences()
        {
            _player = null;
            _attacker = null;
            _restarter = null;

            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (_player == null) _player = root.GetComponentInChildren<PlayerController>(true);
                if (_attacker == null) _attacker = root.GetComponentInChildren<TrainingAttacker>(true);
                if (_restarter == null) _restarter = root.GetComponentInChildren<TestSceneRestarter>(true);
            }

            _playerDiedCount = 0;
            _enemyDiedCount = 0;
            _enemyReachedDead = false;

            if (_player != null && _player.Health != null)
            {
                _player.Health.Died += () => _playerDiedCount++;
            }

            if (_attacker != null)
            {
                if (_attacker.Health != null)
                {
                    _attacker.Health.Died += () => _enemyDiedCount++;
                }

                _attacker.PhaseChanged += phase =>
                {
                    if (phase == TrainingAttacker.Phase.Dead) _enemyReachedDead = true;
                };

                _attacker.AutoAttack = false;
            }

            UseClassicRestart();
        }

        /// <summary>
        /// En TestLighting la muerte de March la gestiona RaidDeathLoop (rescate de Kip y carga de Camp).
        /// Este check prueba el reinicio clásico por recarga de escena, así que lo restituye y apaga el bucle.
        /// </summary>
        private static void UseClassicRestart()
        {
            if (_restarter != null)
            {
                SerializedObject so = new SerializedObject(_restarter);
                SerializedProperty reload = so.FindProperty("reloadOnPlayerDeath");
                if (reload != null)
                {
                    reload.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (DarkFantasyGD.Raid.RaidDeathLoop loop in root.GetComponentsInChildren<DarkFantasyGD.Raid.RaidDeathLoop>(true))
                {
                    loop.enabled = false;
                }
            }
        }

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            FindReferences();
            bool present = _player != null && _attacker != null && _restarter != null
                && _player.Health != null && _attacker.Health != null;
            Check("jugador, enemigo, vidas y restarter presentes", present);
            if (!present)
            {
                yield break;
            }

            // El restarter queda apagado hasta el golpe final de March para no recargar la escena antes de tiempo.
            _restarter.enabled = false;
            PlaceFighters();
            yield return WaitUntil(PlayerFree);

            float maxHealth = _player.Health.Max;
            Check("March empieza con la vida completa", Mathf.Approximately(_player.Health.Current, maxHealth));

            // (a) Dos golpes en el mismo frame: el segundo cae en la invulnerabilidad.
            float damage = _attacker.Data.Damage;
            float distanceBefore = Distance();
            HitResult first = SendHit(_player, damage, Vector2.right);
            HitResult second = SendHit(_player, damage, Vector2.right);
            Check("primer golpe: Hit", first == HitResult.Hit);
            Check("segundo golpe en el mismo frame: Ignored", second == HitResult.Ignored);
            Check("la vida baja una sola vez",
                Mathf.Approximately(_player.Health.Current, maxHealth - damage));
            Check("March pasa a PlayerHurtState", _player.CurrentState == _player.HurtState);

            // (b) Knockback de March: se aleja del atacante y vuelve a locomoción.
            yield return WaitUntil(() => _player.CurrentState != _player.HurtState);
            Check("tras el knockback March vuelve a locomoción", PlayerFree());
            Check("March se aleja del atacante", Distance() > distanceBefore + 0.3f);

            // (b) Knockback del enemigo: golpeado por el ataque real de March, se aleja sin cambiar de fase.
            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            PlaceFighters();
            yield return null;
            _player.SetFacingDirection(Vector2.left);
            float enemyDistanceBefore = Distance();
            TrainingAttacker.Phase phaseBefore = _attacker.CurrentPhase;
            Check("TryStartAttack del jugador", _player.TryStartAttack());
            yield return WaitUntil(() => _attacker.HitCount >= 1);
            yield return Wait(0.3f);
            Check("el enemigo se aleja de March", Distance() > enemyDistanceBefore + 0.3f);
            Check("el enemigo conserva su fase", _attacker.CurrentPhase == phaseBefore);
            Check("el enemigo pierde vida",
                Mathf.Approximately(_attacker.Health.Current, _attacker.Health.Max - _player.AttackData.Damage));
            yield return WaitUntil(PlayerFree);

            // (d) Matar a March con golpes del enemigo, respetando los i-frames.
            int guard = 0;
            while (!_player.Health.IsDead && guard++ < 20)
            {
                yield return WaitUntil(() => !_player.Health.IsInvulnerable);
                yield return WaitUntil(() => _player.CurrentState != _player.HurtState);
                PlaceAttacker();
                if (_player.Health.Current <= damage)
                {
                    // Golpe mortal: a partir de aquí el restarter programará la recarga.
                    _restarter.enabled = true;
                }

                _attacker.StrikeNow();
                yield return null;
            }

            Check("March muere", _player.Health.IsDead);
            Check("March en PlayerDeadState", _player.IsDead && _player.CurrentState == _player.DeadState);
            Check("Died de March se dispara una vez", _playerDiedCount == 1);
            Check("vida de March a 0", Mathf.Approximately(_player.Health.Current, 0f));
            Check("muerto: TryStartAttack ignorado", !_player.TryStartAttack());
            Check("muerto: TryStartParry ignorado", !_player.TryStartParry());
            Check("muerto: ReceiveHit Ignored", SendHit(_player, damage, Vector2.right) == HitResult.Ignored);
            yield return Wait(0.2f);
            Check("muerto: velocidad cero", _player.Body.linearVelocity.sqrMagnitude < 0.0001f);
            Check("Died de March sigue siendo uno", _playerDiedCount == 1);

            // (e) El restarter recarga la escena: jugador y enemigo nuevos con vida completa.
            PlayerController oldPlayer = _player;
            TrainingAttacker oldAttacker = _attacker;
            yield return WaitUntil(() => oldPlayer == null);
            yield return null;
            yield return null;

            FindReferences();
            present = _player != null && _attacker != null && _restarter != null
                && _player.Health != null && _attacker.Health != null;
            Check("tras la recarga hay jugador y enemigo", present);
            if (!present)
            {
                yield break;
            }

            Check("jugador nuevo (no el anterior)", !ReferenceEquals(_player, oldPlayer) && oldPlayer == null);
            Check("enemigo nuevo (no el anterior)", !ReferenceEquals(_attacker, oldAttacker) && oldAttacker == null);
            Check("March nuevo con vida completa",
                !_player.IsDead && Mathf.Approximately(_player.Health.Current, _player.Health.Max));
            Check("enemigo nuevo con vida completa",
                Mathf.Approximately(_attacker.Health.Current, _attacker.Health.Max)
                && _attacker.CurrentPhase != TrainingAttacker.Phase.Dead);

            // (c) Ciclo 2: matar al enemigo con ataques del jugador.
            _restarter.enabled = false;
            PlaceFighters();
            yield return WaitUntil(PlayerFree);
            _player.SetFacingDirection(Vector2.left);

            guard = 0;
            while (!_attacker.Health.IsDead && guard++ < 20)
            {
                yield return WaitUntil(() => !_attacker.Health.IsInvulnerable && PlayerFree());
                PlaceFighters();
                yield return null;
                _player.SetFacingDirection(Vector2.left);
                int attempts = 0;
                while (!_player.TryStartAttack() && attempts++ < 120)
                {
                    yield return null;
                }

                yield return WaitUntil(() => _player.CurrentState == _player.AttackState);
                yield return WaitUntil(PlayerFree);
            }

            Check("el enemigo muere", _attacker.Health.IsDead);
            Check("fase Dead", _attacker.CurrentPhase == TrainingAttacker.Phase.Dead && _enemyReachedDead);
            Check("Died del enemigo se dispara una vez", _enemyDiedCount == 1);

            bool collidersOff = true;
            foreach (Collider2D collider in _attacker.GetComponents<Collider2D>())
            {
                collidersOff &= !collider.enabled;
            }

            Check("colliders del enemigo desactivados", collidersOff);
            Check("indicadores del enemigo ocultos", !_attacker.IndicatorsActive);

            int hitsBefore = _attacker.HitCount;
            Check("enemigo muerto: ReceiveHit Ignored", SendHit(_attacker, damage, Vector2.left) == HitResult.Ignored);
            Check("enemigo muerto: HitCount no cambia", _attacker.HitCount == hitsBefore);
            yield return Wait(0.3f);
            Check("Died del enemigo sigue siendo uno", _enemyDiedCount == 1);
            Check("March sigue vivo", !_player.Health.IsDead);
        }
    }
}

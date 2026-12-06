using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Smoke test del parry en Play Mode. Entrar en Play Mode recarga el dominio, por eso el estado
    /// de la prueba se guarda en SessionState y se reanuda desde InitializeOnLoadMethod.
    /// </summary>
    public static class ParryPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.ParryPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.ParryPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.ParryPlay.PendingEnter";
        private const double TimeoutSeconds = 30.0;
        private const double SettleSeconds = 10.0;

        private static double _enterDeadline;

        private static readonly System.Collections.Generic.Stack<IEnumerator> RoutineStack =
            new System.Collections.Generic.Stack<IEnumerator>();
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;

        // Datos de la prueba.
        private static PlayerController _player;
        private static TrainingAttacker _attacker;
        private static HitResult _lastStrike;

        /// <summary>Abre la escena y entra en Play Mode; la prueba continúa tras la recarga de dominio.</summary>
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
            // Con "Reload Domain" desactivado no se ejecuta InitializeOnLoadMethod al entrar en Play Mode,
            // por eso Begin() también llama a este método.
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

        /// <summary>
        /// En batchmode el editor aún hace trabajo de arranque (indexado, recarga de dominio) cuando corre
        /// -executeMethod. Entrar en Play Mode antes rompe los objetos vivos, así que se espera a que se asiente.
        /// Si hay una recarga durante la espera, Resume() reinicia el temporizador.
        /// </summary>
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
                Check("timeout global de 30 s", false);
                Finish();
                return;
            }

            try
            {
                // Avanza la pila de subrutinas: cada MoveNext consume como máximo un frame.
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
            Debug.Log($"[CombatChecks] Fallos (parry playmode): {_failures}");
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

        private static IEnumerator Sequence()
        {
            // Dos frames para que Awake/OnEnable de la escena terminen.
            yield return null;
            yield return null;

            Scene scene = SceneManager.GetActiveScene();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (_player == null) _player = root.GetComponentInChildren<PlayerController>(true);
                if (_attacker == null) _attacker = root.GetComponentInChildren<TrainingAttacker>(true);
            }

            Check("jugador y atacante presentes en Play Mode", _player != null && _attacker != null);
            if (_player == null || _attacker == null)
            {
                yield break;
            }

            _attacker.AutoAttack = false;

            // El enemigo ya no está pegado al jugador: lo coloca a 1.4 a la izquierda para que esté en alcance.
            Rigidbody2D attackerBody = _attacker.GetComponent<Rigidbody2D>();
            Vector2 attackerPosition = (Vector2)_player.transform.position + Vector2.left * 1.4f;
            attackerBody.position = attackerPosition;
            attackerBody.linearVelocity = Vector2.zero;
            _attacker.transform.position = attackerPosition;
            Physics2D.SyncTransforms();

            _attacker.StrikeResolved += result => _lastStrike = result;
            PlayerParryData data = _player.ParryData;

            // 1) Parry a tiempo y de frente.
            _player.SetFacingDirection(Vector2.left);
            yield return WaitUntil(() => _player.CurrentState == _player.IdleState);
            bool started = _player.TryStartParry();
            Check("TryStartParry inicia el parry", started && _player.IsParryWindowActive);
            _lastStrike = HitResult.Ignored;
            _attacker.StrikeNow();
            Check("golpe frontal en ventana devuelve Parried", _lastStrike == HitResult.Parried);
            Check("el parry perfecto a un consciente abre el Veredicto", _player.IsInVerdict && _player.VerdictTarget == _attacker);
            Check("ParriedCount es 1", _attacker.ParriedCount == 1);
            Check("el jugador no queda expuesto", !_player.IsExposed);

            // 2) Durante el Veredicto no hay contraataque ni ataque libre: solo rematar o perdonar.
            Check("no se puede atacar durante el Veredicto (sin contraataque)", !_player.TryStartAttack());

            // 3) Sin decidir, la ventana se agota (tiempo real) y el parry deja de dar ventaja: no hay multiplicador x2.
            yield return WaitUntil(() => !_player.IsInVerdict);
            yield return WaitUntil(() =>
                _player.CurrentState == _player.IdleState || _player.CurrentState == _player.MoveState);
            Check("el ataque tras el parry respeta el cooldown normal (sin salto de cooldown)",
                _player.TryStartAttack() && !_player.TryStartAttack());
            Check("sin multiplicador de contraataque",
                Mathf.Approximately(_player.CurrentAttackDamageMultiplier, _player.Style.DamageMultiplier));
            yield return WaitUntil(() =>
                _player.CurrentState == _player.IdleState || _player.CurrentState == _player.MoveState);
            yield return Wait(data.ParryCooldown + 0.1f);

            // 4) Parry fuera de ventana.
            Check("segundo TryStartParry", _player.TryStartParry());
            yield return WaitUntil(() => !_player.IsParryWindowActive);
            Check("tras la ventana sigue en postura de recuperación", _player.IsParryRecovery);
            // El knockback y la invulnerabilidad existen: recoloca al enemigo en alcance antes del golpe.
            PlaceAttackerLeftOfPlayer();
            _lastStrike = HitResult.Ignored;
            _attacker.StrikeNow();
            Check("golpe fuera de ventana devuelve Hit", _lastStrike == HitResult.Hit);
            Check("March queda expuesto", _player.IsExposed);
            Check("no se puede atacar expuesto", !_player.TryStartAttack());
            Check("no se puede parry expuesto", !_player.TryStartParry());

            // 5) Recuperación tras exposición.
            yield return WaitUntil(() => !_player.IsExposed);
            Check("tras exponerse vuelve a Idle/Move",
                _player.CurrentState == _player.IdleState || _player.CurrentState == _player.MoveState);
            Check("el ataque vuelve a funcionar", _player.TryStartAttack());
            yield return WaitUntil(() =>
                _player.CurrentState == _player.IdleState || _player.CurrentState == _player.MoveState);
            yield return Wait(data.ParryCooldown + 0.1f);

            // 6) Parry de espaldas al atacante.
            yield return WaitUntil(() => !_player.Health.IsInvulnerable);
            PlaceAttackerLeftOfPlayer();
            _player.SetFacingDirection(Vector2.right);
            Check("TryStartParry de espaldas", _player.TryStartParry());
            _lastStrike = HitResult.Ignored;
            _attacker.StrikeNow();
            Check("golpe por la espalda dentro de ventana devuelve Hit", _lastStrike == HitResult.Hit);
            Check("March queda expuesto por dirección", _player.IsExposed);
            yield return WaitUntil(() => !_player.IsExposed);
            Check("March sigue vivo tras los golpes", !_player.Health.IsDead);
        }

        /// <summary>Deja al enemigo a 1.4 a la izquierda de March, quieto y dentro del alcance del golpe.</summary>
        private static void PlaceAttackerLeftOfPlayer()
        {
            Rigidbody2D attackerBody = _attacker.GetComponent<Rigidbody2D>();
            Vector2 position = (Vector2)_player.transform.position + Vector2.left * 1.4f;
            attackerBody.position = position;
            attackerBody.linearVelocity = Vector2.zero;
            _attacker.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }
    }
}

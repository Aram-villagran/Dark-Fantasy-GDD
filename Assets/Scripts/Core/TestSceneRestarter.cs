using DarkFantasyGD.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Reinicio placeholder de la escena de prueba: al morir March o el enemigo muestra un mensaje y
    /// recarga la escena tras un retardo. La tecla R reinicia en cualquier momento.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TestSceneRestarter : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Health playerHealth;
        [SerializeField] private Health enemyHealth;

        [Header("Reinicio")]
        [SerializeField, Min(0f)] private float restartDelay = 2.5f;
        [Tooltip("Si es false, la muerte del jugador no programa recarga (la gestiona RaidDeathLoop).")]
        [SerializeField] private bool reloadOnPlayerDeath = true;

        private InputAction _restartAction;
        private string _message;
        private float _restartTime;
        private bool _pending;
        private bool _restarting;
        private GUIStyle _style;

        /// <summary>True mientras hay un reinicio programado o en curso.</summary>
        public bool IsRestartPending => _pending || _restarting;

        private void Awake()
        {
            if (playerHealth == null || enemyHealth == null)
            {
                Debug.LogError("[TestSceneRestarter] Faltan referencias de Health.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            playerHealth.Died += HandlePlayerDied;
            enemyHealth.Died += HandleEnemyDied;

            _restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            _restartAction.performed += HandleRestartPressed;
            _restartAction.Enable();
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.Died -= HandlePlayerDied;
            if (enemyHealth != null) enemyHealth.Died -= HandleEnemyDied;

            if (_restartAction != null)
            {
                _restartAction.performed -= HandleRestartPressed;
                _restartAction.Disable();
                _restartAction.Dispose();
                _restartAction = null;
            }
        }

        private void Update()
        {
            if (_pending && !_restarting && Time.time >= _restartTime)
            {
                Restart();
            }
        }

        private void OnGUI()
        {
            if (!_pending || string.IsNullOrEmpty(_message))
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 28,
                    fontStyle = FontStyle.Bold
                };
                _style.normal.textColor = Color.white;
            }

            GUI.Label(
                new Rect(0f, Screen.height * 0.3f, Screen.width, 120f),
                _message + "\nReiniciando... (R para reiniciar ya)",
                _style);
        }

        private void HandlePlayerDied()
        {
            if (!reloadOnPlayerDeath)
            {
                return;
            }

            Schedule("March ha caído");
        }

        private void HandleEnemyDied()
        {
            Schedule("Enemigo derrotado");
        }

        private void Schedule(string message)
        {
            if (_pending || _restarting)
            {
                return;
            }

            _message = message;
            _pending = true;
            _restartTime = Time.time + restartDelay;
        }

        private void HandleRestartPressed(InputAction.CallbackContext context)
        {
            Restart();
        }

        private void Restart()
        {
            if (_restarting)
            {
                return;
            }

            _restarting = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

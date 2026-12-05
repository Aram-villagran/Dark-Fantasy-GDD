using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Flashback jugable (Act1_Flashback): March y Malen pelean juntos contra unos pocos enemigos comunes.
    /// Aplica el tinte del flashback (distinto al del presente, pero nítido). La moral no cambia aquí porque la
    /// escena NO tiene PlayerMorality: PlayerController funciona igual pero sin mover la moral (ver su campo
    /// opcional "morality"). Si March cae se recarga esta misma escena (sin pérdida de chatarra). Al vencer
    /// a todos (muertos o perdonados) avanza a FlashbackDone, funde a negro y carga el cierre.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlashbackDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act1Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private Health marchHealth;
        [SerializeField] private TrainingAttacker[] enemies = new TrainingAttacker[0];
        [SerializeField] private ScreenFadePlaceholder fade;
        [Tooltip("Luz global 2D con el tinte del flashback (color e intensidad salen de Act1Data).")]
        [SerializeField] private Light2D tintLight;

        private bool _ending;

        /// <summary>True una vez decidido el final de esta escena (victoria o reinicio).</summary>
        public bool IsEnding => _ending;

        /// <summary>True si el final decidido es la victoria.</summary>
        public bool Won { get; private set; }

        /// <summary>True si el final decidido es el reinicio por la muerte de March.</summary>
        public bool Restarting { get; private set; }

        public int EnemyCount => enemies != null ? enemies.Length : 0;

        /// <summary>Enemigos vencidos (muertos o perdonados).</summary>
        public int DefeatedCount
        {
            get
            {
                int count = 0;
                if (enemies != null)
                {
                    foreach (TrainingAttacker enemy in enemies)
                    {
                        if (IsDefeated(enemy))
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        /// <summary>Se emite cuando se vence a todos los enemigos.</summary>
        public event Action Victory;

        /// <summary>Se emite cuando cae March y se programa el reinicio.</summary>
        public event Action MarchFell;

        private void Awake()
        {
            if (session == null || data == null || loopData == null || marchHealth == null
                || enemies == null || enemies.Length == 0 || fade == null || tintLight == null)
            {
                Debug.LogError("[FlashbackDirector] Faltan referencias (session, data, loopData, marchHealth, enemies, fade, tintLight).", this);
                enabled = false;
                return;
            }

            tintLight.color = data.FlashbackTintColor;
            tintLight.intensity = data.FlashbackTintIntensity;
        }

        private void OnEnable()
        {
            marchHealth.Died += HandleMarchDied;
            foreach (TrainingAttacker enemy in enemies)
            {
                if (enemy != null)
                {
                    enemy.PhaseChanged += HandleEnemyPhaseChanged;
                }
            }
        }

        private void OnDisable()
        {
            if (marchHealth != null)
            {
                marchHealth.Died -= HandleMarchDied;
            }

            foreach (TrainingAttacker enemy in enemies)
            {
                if (enemy != null)
                {
                    enemy.PhaseChanged -= HandleEnemyPhaseChanged;
                }
            }
        }

        private static bool IsDefeated(TrainingAttacker enemy)
        {
            return enemy != null && (enemy.IsDead || enemy.CurrentPhase == TrainingAttacker.Phase.Spared);
        }

        private void HandleEnemyPhaseChanged(TrainingAttacker.Phase phase)
        {
            if (_ending || (phase != TrainingAttacker.Phase.Dead && phase != TrainingAttacker.Phase.Spared))
            {
                return;
            }

            if (DefeatedCount < enemies.Length)
            {
                return;
            }

            _ending = true;
            Won = true;
            Victory?.Invoke();
            StartCoroutine(VictoryRoutine());
        }

        private void HandleMarchDied()
        {
            if (_ending)
            {
                return;
            }

            _ending = true;
            Restarting = true;
            MarchFell?.Invoke();
            StartCoroutine(RestartRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            yield return new WaitForSeconds(data.FlashbackVictoryDelay);
            session.AdvanceAct1(Act1Step.FlashbackDone);
            yield return FadeOut();

            string target = data.ClosingSceneName;
            if (!Application.CanStreamedLevelBeLoaded(target))
            {
                // Salvaguarda mientras la escena no esté en Build Settings: vuelve al campamento.
                target = loopData.CampSceneName;
            }

            SceneManager.LoadScene(target);
        }

        private IEnumerator RestartRoutine()
        {
            yield return new WaitForSeconds(data.FlashbackRestartDelay);
            yield return FadeOut();
            // Recarga esta misma escena. No toca la sesión: no hay pérdida de chatarra ni de progreso.
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private IEnumerator FadeOut()
        {
            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }
        }
    }
}

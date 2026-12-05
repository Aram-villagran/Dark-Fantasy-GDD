using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Raid
{
    /// <summary>
    /// Bucle de muerte: cuando cae March, Kip lo arrastra, se funde a negro, se pierde parte de la chatarra
    /// y se carga el campamento con un rescate pendiente. Con este componente, TestSceneRestarter debe
    /// tener reloadOnPlayerDeath = false.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaidDeathLoop : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private Health marchHealth;
        [SerializeField] private KipCompanion kip;
        [SerializeField] private ScreenFadePlaceholder fade;
        [Tooltip("Dirección (mundo) en la que Kip arrastra a March, hacia el campamento.")]
        [SerializeField] private Vector2 dragDirection = Vector2.left;

        public bool IsRunning { get; private set; }

        /// <summary>Se dispara cuando Kip empieza el rescate.</summary>
        public event Action RescueStarted;

        private void Awake()
        {
            if (session == null || loopData == null || marchHealth == null || kip == null || fade == null)
            {
                Debug.LogError("[RaidDeathLoop] Faltan referencias (session, loopData, marchHealth, kip, fade).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            marchHealth.Died += HandleMarchDied;
        }

        private void OnDisable()
        {
            if (marchHealth != null)
            {
                marchHealth.Died -= HandleMarchDied;
            }
        }

        private void HandleMarchDied()
        {
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            StartCoroutine(RescueRoutine());
        }

        private IEnumerator RescueRoutine()
        {
            yield return new WaitForSeconds(loopData.DeathDelay);

            // HOOK FUTURO: aquí el rescate podría cambiar según el estado de March o de la moral
            // (tardar más, dejarlo en el suelo...). Por ahora es siempre igual.
            kip.BeginRescue(dragDirection);
            RescueStarted?.Invoke();

            // Espera a que Kip llegue hasta March y empiece a arrastrarlo (con tope por si se atasca).
            float approachLimit = Time.time + 10f;
            while (!kip.IsDraggingMarch && Time.time < approachLimit)
            {
                yield return null;
            }

            yield return new WaitForSeconds(loopData.DragDuration);

            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }

            session.EndRaidByDeath(loopData.DeathLossFraction);
            session.MarkPendingRescue();
            SceneManager.LoadScene(loopData.CampSceneName);
        }
    }
}

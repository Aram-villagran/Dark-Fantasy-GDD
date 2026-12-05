using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Primera incursión del Acto I (Act1_Raid). Abre la incursión (BeginRaid) y orquesta el encuentro:
    /// primero un enemigo común y, al derrotarlo, aparece el enemigo con peso. Su rematar o perdonar (la decisión
    /// explícita del jugador, vía TrainingAttacker.MercyResolved) se registra como primer resultado con peso y
    /// avanza el acto a WeightyDecided; solo entonces se activa la salida neutra hacia el flashback.
    /// No hacer nada no cuenta: el enemigo se recupera y el encuentro sigue.
    /// Si al cargar el acto ya está en WeightyDecided o más allá, el enemigo con peso no aparece y la salida está activa.
    /// Sin texto en pantalla: la incursión del Acto I solo muestra los textos de historia.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act1RaidDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act1Data data;
        [Tooltip("Opcional: se le reinicia el tope de comunes de la incursión (como hace RaidDirector).")]
        [SerializeField] private PlayerMorality playerMorality;
        [SerializeField] private TrainingAttacker commonEnemy;
        [SerializeField] private TrainingAttacker weightyEnemy;
        [Tooltip("Salida neutra hacia el flashback (objeto inactivo hasta que se decide).")]
        [SerializeField] private SceneExit flashbackExit;

        private bool _decided;
        private bool _weightySpawned;
        private bool _spawnScheduled;
        private int _weightyDeathFrame = -1;

        /// <summary>True si la decisión con peso ya está tomada (en esta escena o antes).</summary>
        public bool Decided => _decided;

        /// <summary>True una vez que el enemigo con peso está activo en la escena.</summary>
        public bool WeightySpawned => _weightySpawned;

        public bool ExitActive => flashbackExit != null && flashbackExit.gameObject.activeSelf;

        /// <summary>Se emite al aparecer el enemigo con peso.</summary>
        public event Action WeightyAppeared;

        /// <summary>Se emite al registrar la decisión (con el resultado de esta decisión).</summary>
        public event Action<Act1WeightyOutcome> DecisionMade;

        private void Awake()
        {
            if (session == null || data == null || commonEnemy == null || weightyEnemy == null || flashbackExit == null)
            {
                Debug.LogError("[Act1RaidDirector] Faltan referencias (session, data, commonEnemy, weightyEnemy, flashbackExit).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            commonEnemy.PhaseChanged += HandleCommonPhaseChanged;
            weightyEnemy.MercyResolved += HandleWeightyMercy;
            if (weightyEnemy.Health != null)
            {
                weightyEnemy.Health.Died += HandleWeightyDied;
            }
        }

        private void OnDisable()
        {
            if (commonEnemy != null)
            {
                commonEnemy.PhaseChanged -= HandleCommonPhaseChanged;
            }

            if (weightyEnemy != null)
            {
                weightyEnemy.MercyResolved -= HandleWeightyMercy;
                if (weightyEnemy.Health != null)
                {
                    weightyEnemy.Health.Died -= HandleWeightyDied;
                }
            }
        }

        private void Start()
        {
            // Como una incursión normal: botín a cero y presupuesto de comunes reiniciado.
            session.BeginRaid();
            if (playerMorality != null)
            {
                playerMorality.BeginRaid();
            }

            flashbackExit.SetSceneOverride(data.FlashbackSceneName);

            // Prevención: el daño común no mata al enemigo con peso (solo el remate). El revivir de Update es la red de seguridad.
            weightyEnemy.ProtectFromUnresolvedDeath = true;

            if (session.Act1Step >= Act1Step.WeightyDecided)
            {
                // Recarga tras decidir: no hay enemigo con peso y la salida está lista.
                _decided = true;
                weightyEnemy.gameObject.SetActive(false);
                flashbackExit.gameObject.SetActive(true);
            }
            else
            {
                flashbackExit.gameObject.SetActive(false);
                weightyEnemy.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Red de seguridad: si el enemigo con peso muere sin remate ni perdón no hay decisión, y se reincorpora suplicando.
            // Se espera un fotograma porque Died se emite antes que MercyResolved en un remate.
            if (_weightyDeathFrame >= 0 && Time.frameCount > _weightyDeathFrame)
            {
                _weightyDeathFrame = -1;
                if (!_decided)
                {
                    weightyEnemy.ReviveAfterUnresolvedDeath();
                }
            }
        }

        private void HandleCommonPhaseChanged(TrainingAttacker.Phase phase)
        {
            if (_decided || _weightySpawned || _spawnScheduled)
            {
                return;
            }

            if (phase == TrainingAttacker.Phase.Dead || phase == TrainingAttacker.Phase.Spared)
            {
                _spawnScheduled = true;
                StartCoroutine(SpawnWeightyRoutine());
            }
        }

        private IEnumerator SpawnWeightyRoutine()
        {
            yield return new WaitForSeconds(data.WeightySpawnDelay);
            SpawnWeighty();
        }

        /// <summary>Activa al enemigo con peso (sin esperas). Lo usan la rutina de aparición y los checks.</summary>
        public void SpawnWeighty()
        {
            if (_decided || _weightySpawned)
            {
                return;
            }

            _weightySpawned = true;
            weightyEnemy.gameObject.SetActive(true);
            WeightyAppeared?.Invoke();
        }

        private void HandleWeightyDied()
        {
            _weightyDeathFrame = Time.frameCount;
        }

        private void HandleWeightyMercy(MercyDecision decision)
        {
            if (_decided)
            {
                return;
            }

            Act1WeightyOutcome outcome = decision == MercyDecision.Execute
                ? Act1WeightyOutcome.Executed
                : Act1WeightyOutcome.Spared;

            _decided = true;
            session.RecordFirstWeightyOutcome(outcome);
            session.AdvanceAct1(Act1Step.WeightyDecided);
            flashbackExit.gameObject.SetActive(true);
            DecisionMade?.Invoke(outcome);
        }
    }
}

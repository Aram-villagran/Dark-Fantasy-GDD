using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Incursión del Acto II (Grieta de Chatarra, Monasterio del Alba Pálida): generaliza Act1RaidDirector a N enemigos
    /// comunes. Al vencer a todos (muertos o perdonados) aparece, tras un retardo, el enemigo con peso suplicando y se
    /// muestra su nombre un momento. Su rematar o perdonar (TrainingAttacker.MercyResolved) avanza el Acto II al paso
    /// de la zona y activa la salida. No hacer nada no cuenta: el enemigo se reincorpora y el encuentro sigue.
    /// Si al cargar el acto ya está en ese paso o más allá, el enemigo con peso no aparece y la salida está activa.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act2RaidDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act2Data act2Data;
        [SerializeField] private Act2RaidZoneData zone;
        [Tooltip("Opcional: se le reinicia el tope de comunes de la incursión (como hace RaidDirector).")]
        [SerializeField] private PlayerMorality playerMorality;
        [SerializeField] private TrainingAttacker[] commonEnemies = new TrainingAttacker[0];
        [SerializeField] private TrainingAttacker weightyEnemy;
        [Tooltip("Salida de la zona (objeto inactivo hasta que se decide).")]
        [SerializeField] private SceneExit exit;
        [Tooltip("Opcional: muestra el nombre del enemigo con peso al aparecer.")]
        [SerializeField] private ClosingSubtitle nameSubtitle;
        [Tooltip("Opcional: en Start recibe el color e intensidad de la zona.")]
        [SerializeField] private Light2D zoneLight;

        private bool _decided;
        private bool _weightySpawned;
        private bool _spawnScheduled;
        private int _weightyDeathFrame = -1;

        /// <summary>True si la decisión con peso ya está tomada (en esta escena o antes).</summary>
        public bool Decided => _decided;

        /// <summary>Última decisión tomada en esta escena (solo válida si <see cref="Decided"/> y se decidió aquí).</summary>
        public MercyDecision LastDecision { get; private set; }

        /// <summary>True una vez que el enemigo con peso está activo en la escena.</summary>
        public bool WeightySpawned => _weightySpawned;

        public bool ExitActive => exit != null && exit.gameObject.activeSelf;

        public int CommonCount => commonEnemies != null ? commonEnemies.Length : 0;

        /// <summary>Comunes vencidos (muertos o perdonados).</summary>
        public int DefeatedCommons
        {
            get
            {
                int count = 0;
                if (commonEnemies != null)
                {
                    foreach (TrainingAttacker enemy in commonEnemies)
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

        public Act2RaidZoneData Zone => zone;

        /// <summary>Se emite al aparecer el enemigo con peso.</summary>
        public event Action WeightyAppeared;

        /// <summary>Se emite al registrar la decisión.</summary>
        public event Action<MercyDecision> DecisionMade;

        private void Awake()
        {
            bool missing = session == null || act2Data == null || zone == null || weightyEnemy == null || exit == null
                           || commonEnemies == null || commonEnemies.Length == 0;
            if (!missing)
            {
                foreach (TrainingAttacker enemy in commonEnemies)
                {
                    if (enemy == null)
                    {
                        missing = true;
                        break;
                    }
                }
            }

            if (missing)
            {
                Debug.LogError("[Act2RaidDirector] Faltan referencias (session, act2Data, zone, commonEnemies, weightyEnemy, exit).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            foreach (TrainingAttacker enemy in commonEnemies)
            {
                enemy.PhaseChanged += HandleCommonPhaseChanged;
            }

            weightyEnemy.MercyResolved += HandleWeightyMercy;
            if (weightyEnemy.Health != null)
            {
                weightyEnemy.Health.Died += HandleWeightyDied;
            }
        }

        private void OnDisable()
        {
            if (commonEnemies != null)
            {
                foreach (TrainingAttacker enemy in commonEnemies)
                {
                    if (enemy != null)
                    {
                        enemy.PhaseChanged -= HandleCommonPhaseChanged;
                    }
                }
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
            Act2EntryGuard.EnsureAct1Closed(session, act2Data);

            // Como una incursión normal: botín a cero y presupuesto de comunes reiniciado.
            session.BeginRaid();
            if (playerMorality != null)
            {
                playerMorality.BeginRaid();
            }

            if (zoneLight != null)
            {
                zoneLight.color = zone.ZoneLightColor;
                zoneLight.intensity = zone.ZoneLightIntensity;
            }

            exit.SetSceneOverride(zone.NextSceneName);

            // Prevención: el daño común no mata al enemigo con peso (solo el remate). El revivir de Update es la red de seguridad.
            weightyEnemy.ProtectFromUnresolvedDeath = true;

            // Recarga tras decidir (p. ej. tras morir): no hay enemigo con peso y la salida está lista.
            _decided = session.Act2Step >= zone.CompletesStep;
            weightyEnemy.gameObject.SetActive(false);
            exit.gameObject.SetActive(_decided);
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

        private static bool IsDefeated(TrainingAttacker enemy)
        {
            return enemy != null && (enemy.IsDead || enemy.CurrentPhase == TrainingAttacker.Phase.Spared);
        }

        private void HandleCommonPhaseChanged(TrainingAttacker.Phase phase)
        {
            if (_decided || _weightySpawned || _spawnScheduled)
            {
                return;
            }

            if (phase != TrainingAttacker.Phase.Dead && phase != TrainingAttacker.Phase.Spared)
            {
                return;
            }

            if (DefeatedCommons < CommonCount)
            {
                return;
            }

            _spawnScheduled = true;
            StartCoroutine(SpawnWeightyRoutine());
        }

        private IEnumerator SpawnWeightyRoutine()
        {
            yield return new WaitForSeconds(zone.WeightySpawnDelay);
            SpawnWeighty();
        }

        /// <summary>Activa al enemigo con peso (sin esperas) y muestra su nombre. Lo usan la rutina de aparición y los checks.</summary>
        public void SpawnWeighty()
        {
            if (_decided || _weightySpawned)
            {
                return;
            }

            _weightySpawned = true;
            weightyEnemy.gameObject.SetActive(true);
            if (nameSubtitle != null && !string.IsNullOrEmpty(zone.WeightyName))
            {
                nameSubtitle.Show(zone.WeightyName, zone.WeightyNameDuration);
            }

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

            _decided = true;
            LastDecision = decision;
            session.AdvanceAct2(zone.CompletesStep);
            exit.gameObject.SetActive(true);
            DecisionMade?.Invoke(decision);
        }
    }
}

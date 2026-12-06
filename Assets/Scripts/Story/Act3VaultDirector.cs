using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Director de la Bóveda Abierta (Acto III): incursión con comunes y enemigos con peso, entrada a la arena,
    /// descubrimiento de Kip (si March calló), duelo con Malen y paso al epílogo. El nivel moral se captura al abrirse
    /// la decisión final (antes de que la decisión lo cambie) y decide el final. Usa tiempo sin escalar en textos y fundidos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act3VaultDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act3Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerMorality playerMorality;
        [SerializeField] private PlayerController march;
        [SerializeField] private Health marchHealth;
        [SerializeField] private TrainingAttacker[] commonEnemies = new TrainingAttacker[0];
        [Tooltip("Enemigos con peso de la incursión (inactivos hasta vencer a los comunes).")]
        [SerializeField] private TrainingAttacker[] weightyEnemies = new TrainingAttacker[0];
        [Tooltip("Bloqueo físico de la arena: activo hasta decidir a todos los enemigos con peso.")]
        [SerializeField] private GameObject arenaGate;
        [SerializeField] private Transform arenaEntryPoint;
        [SerializeField, Min(0f)] private float arenaEntryRadius = 1.5f;
        [SerializeField] private TrainingAttacker malen;
        [SerializeField] private Act3MalenBoss malenBoss;
        [Tooltip("Opcional: Kip. Se desactiva si ya se fue (reacción Leaves o Avenges).")]
        [SerializeField] private Act3KipActor kip;
        [Tooltip("Destino de Kip cuando se marcha.")]
        [SerializeField] private Transform kipLeaveMarker;

        [Header("Textos, fundido y luz")]
        [Tooltip("Opcional: nombres de los enemigos con peso y de Malen.")]
        [SerializeField] private ClosingSubtitle nameSubtitle;
        [Tooltip("Opcional: líneas de Malen, de Kip y del desenlace.")]
        [SerializeField] private ClosingSubtitle lineSubtitle;
        [SerializeField] private ScreenFadePlaceholder fade;
        [Tooltip("Opcional: en Start recibe el color e intensidad de la Bóveda.")]
        [SerializeField] private Light2D zoneLight;

        private Action[] _weightyDeathHandlers;
        private Action<MercyDecision>[] _weightyMercyHandlers;
        private bool[] _weightyDecided;
        private int[] _weightyDeathFrames;
        private bool _spawnScheduled;
        private bool _subscribed;

        public Act3VaultPhase Phase { get; private set; } = Act3VaultPhase.Raid;

        /// <summary>True si la puerta de la arena está abierta (bloqueo desactivado).</summary>
        public bool GateOpen => arenaGate != null && !arenaGate.activeSelf;

        public bool WeightySpawned { get; private set; }

        public bool ArenaEntered { get; private set; }

        /// <summary>Enemigos con peso ya decididos (rematados o perdonados).</summary>
        public int DecidedWeighty { get; private set; }

        /// <summary>Nivel moral (1..5) guardado al abrirse la decisión final; 0 si aún no se ha abierto.</summary>
        public int CapturedMoralLevel { get; private set; }

        /// <summary>Última decisión sobre Malen (solo válida si Phase es Decided).</summary>
        public MercyDecision LastMalenDecision { get; private set; }

        public int CommonCount => commonEnemies != null ? commonEnemies.Length : 0;

        public int WeightyCount => weightyEnemies != null ? weightyEnemies.Length : 0;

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

        public event Action<Act3VaultPhase> PhaseChanged;

        /// <summary>Se emite al aparecer los enemigos con peso.</summary>
        public event Action WeightyAppeared;

        /// <summary>Se emite al registrarse y reproducirse la reacción de Kip.</summary>
        public event Action<KipFinalReaction> KipReacted;

        /// <summary>Se emite al decidir sobre Malen.</summary>
        public event Action<MercyDecision> MalenDecided;

        private void Awake()
        {
            bool missing = session == null || data == null || loopData == null || playerMorality == null
                           || march == null || marchHealth == null || arenaGate == null || arenaEntryPoint == null
                           || malen == null || malenBoss == null || fade == null
                           || commonEnemies == null || commonEnemies.Length == 0
                           || weightyEnemies == null || weightyEnemies.Length == 0;
            if (!missing)
            {
                foreach (TrainingAttacker enemy in commonEnemies)
                {
                    missing |= enemy == null;
                }

                foreach (TrainingAttacker enemy in weightyEnemies)
                {
                    missing |= enemy == null;
                }
            }

            if (missing)
            {
                Debug.LogError("[Act3VaultDirector] Faltan referencias (session, data, loopData, playerMorality, march, marchHealth, commonEnemies, weightyEnemies, arenaGate, arenaEntryPoint, malen, malenBoss, fade).", this);
                enabled = false;
                return;
            }

            int count = weightyEnemies.Length;
            _weightyDecided = new bool[count];
            _weightyDeathFrames = new int[count];
            _weightyDeathHandlers = new Action[count];
            _weightyMercyHandlers = new Action<MercyDecision>[count];
            for (int i = 0; i < count; i++)
            {
                int index = i;
                _weightyDeathFrames[i] = -1;
                _weightyDeathHandlers[i] = () => _weightyDeathFrames[index] = Time.frameCount;
                _weightyMercyHandlers[i] = decision => HandleWeightyMercy(index);
            }
        }

        private void OnEnable()
        {
            foreach (TrainingAttacker enemy in commonEnemies)
            {
                enemy.PhaseChanged += HandleCommonPhaseChanged;
            }

            for (int i = 0; i < weightyEnemies.Length; i++)
            {
                weightyEnemies[i].MercyResolved += _weightyMercyHandlers[i];
                if (weightyEnemies[i].Health != null)
                {
                    weightyEnemies[i].Health.Died += _weightyDeathHandlers[i];
                }
            }

            malen.MercyResolved += HandleMalenMercy;
            malenBoss.FinalParryOpened += HandleFinalParryOpened;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed)
            {
                return;
            }

            _subscribed = false;
            foreach (TrainingAttacker enemy in commonEnemies)
            {
                if (enemy != null)
                {
                    enemy.PhaseChanged -= HandleCommonPhaseChanged;
                }
            }

            for (int i = 0; i < weightyEnemies.Length; i++)
            {
                if (weightyEnemies[i] == null)
                {
                    continue;
                }

                weightyEnemies[i].MercyResolved -= _weightyMercyHandlers[i];
                if (weightyEnemies[i].Health != null)
                {
                    weightyEnemies[i].Health.Died -= _weightyDeathHandlers[i];
                }
            }

            if (malen != null)
            {
                malen.MercyResolved -= HandleMalenMercy;
            }

            if (malenBoss != null)
            {
                malenBoss.FinalParryOpened -= HandleFinalParryOpened;
            }
        }

        private void Start()
        {
            Act3EntryGuard.EnsureAct2Closed(session, data);

            // Abierta directa: se da por hecha la escena de Tessa.
            if (session.Act3Step < Act3Step.TessaSceneDone)
            {
                session.AdvanceAct3(Act3Step.TessaSceneDone);
            }

            session.BeginRaid();
            playerMorality.BeginRaid();

            if (zoneLight != null)
            {
                zoneLight.color = data.VaultLightColor;
                zoneLight.intensity = data.VaultLightIntensity;
            }

            foreach (TrainingAttacker weighty in weightyEnemies)
            {
                weighty.ProtectFromUnresolvedDeath = true;
            }

            malenBoss.ApplyInactive();

            if (kip != null
                && (session.KipReaction == KipFinalReaction.Leaves || session.KipReaction == KipFinalReaction.Avenges))
            {
                kip.gameObject.SetActive(false);
            }

            if (session.Act3Step >= Act3Step.VaultWeightyDecided)
            {
                // Recarga tras decidir (p. ej. tras morir): sin incursión, puerta abierta.
                foreach (TrainingAttacker enemy in commonEnemies)
                {
                    enemy.gameObject.SetActive(false);
                }

                foreach (TrainingAttacker weighty in weightyEnemies)
                {
                    weighty.gameObject.SetActive(false);
                }

                DecidedWeighty = weightyEnemies.Length;
                arenaGate.SetActive(false);
                SetPhase(Act3VaultPhase.ToArena);
                return;
            }

            foreach (TrainingAttacker weighty in weightyEnemies)
            {
                weighty.gameObject.SetActive(false);
            }

            arenaGate.SetActive(true);
        }

        private void Update()
        {
            // Red de seguridad: un enemigo con peso muerto sin decisión se reincorpora suplicando.
            // Se espera un fotograma porque Died se emite antes que MercyResolved en un remate.
            for (int i = 0; i < weightyEnemies.Length; i++)
            {
                if (_weightyDeathFrames[i] >= 0 && Time.frameCount > _weightyDeathFrames[i])
                {
                    _weightyDeathFrames[i] = -1;
                    if (!_weightyDecided[i])
                    {
                        weightyEnemies[i].ReviveAfterUnresolvedDeath();
                    }
                }
            }

            if (Phase == Act3VaultPhase.ToArena && !ArenaEntered
                && Vector2.Distance(march.transform.position, arenaEntryPoint.position) <= arenaEntryRadius)
            {
                EnterArena();
            }
        }

        private static bool IsDefeated(TrainingAttacker enemy)
        {
            return enemy != null && (enemy.IsDead || enemy.CurrentPhase == TrainingAttacker.Phase.Spared);
        }

        private void SetPhase(Act3VaultPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        private void HandleCommonPhaseChanged(TrainingAttacker.Phase phase)
        {
            if (WeightySpawned || _spawnScheduled || Phase != Act3VaultPhase.Raid)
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
            yield return new WaitForSeconds(data.WeightySpawnDelay);
            SpawnWeighty();
        }

        /// <summary>Activa a los enemigos con peso (sin esperas) y muestra sus nombres. Lo usan la rutina de aparición y los checks.</summary>
        public void SpawnWeighty()
        {
            if (WeightySpawned || Phase != Act3VaultPhase.Raid)
            {
                return;
            }

            WeightySpawned = true;
            foreach (TrainingAttacker weighty in weightyEnemies)
            {
                weighty.gameObject.SetActive(true);
            }

            SetPhase(Act3VaultPhase.Weighty);
            if (nameSubtitle != null)
            {
                StartCoroutine(ShowWeightyNamesRoutine());
            }

            WeightyAppeared?.Invoke();
        }

        private IEnumerator ShowWeightyNamesRoutine()
        {
            string[] names = data.WeightyNames;
            for (int i = 0; names != null && i < names.Length; i++)
            {
                if (string.IsNullOrEmpty(names[i]))
                {
                    continue;
                }

                nameSubtitle.Show(names[i], data.WeightyNameDuration);
                yield return new WaitForSecondsRealtime(data.WeightyNameDuration);
            }
        }

        private void HandleWeightyMercy(int index)
        {
            if (_weightyDecided[index])
            {
                return;
            }

            _weightyDecided[index] = true;
            DecidedWeighty++;
            if (DecidedWeighty < weightyEnemies.Length)
            {
                return;
            }

            session.AdvanceAct3(Act3Step.VaultWeightyDecided);
            arenaGate.SetActive(false);
            SetPhase(Act3VaultPhase.ToArena);
        }

        /// <summary>Entra en la arena (sin esperas): activa a Malen y arranca el descubrimiento o el duelo. Solo válido en ToArena.</summary>
        public void EnterArena()
        {
            if (ArenaEntered || Phase != Act3VaultPhase.ToArena)
            {
                return;
            }

            ArenaEntered = true;
            malen.gameObject.SetActive(true);
            if (nameSubtitle != null && !string.IsNullOrEmpty(data.MalenName))
            {
                nameSubtitle.Show(data.MalenName, data.WeightyNameDuration);
            }

            if (session.KipReaction == KipFinalReaction.None)
            {
                SetPhase(Act3VaultPhase.Discovery);
                StartCoroutine(DiscoveryRoutine());
            }
            else
            {
                StartDuel();
            }
        }

        private IEnumerator DiscoveryRoutine()
        {
            ShowLine(data.DiscoveryLine, data.LineDuration);
            yield return new WaitForSecondsRealtime(data.DiscoveryReactionDelay);

            int level = (int)playerMorality.Level;
            KipFinalReaction reaction = data.ReactionFor(KipTruthChoice.Silent, level);
            session.RecordKipTruthChoice(KipTruthChoice.Silent);
            session.RecordKipReaction(reaction);

            switch (reaction)
            {
                case KipFinalReaction.Stays:
                    ShowLine(data.KipStaysLine, data.LineDuration);
                    break;

                case KipFinalReaction.Leaves:
                    ShowLine(data.KipLeavesLine, data.LineDuration);
                    KipLeave();
                    break;

                case KipFinalReaction.Avenges:
                    ShowLine(data.KipAvengesLine, data.LineDuration);
                    if (kip != null)
                    {
                        kip.ThrowTrap(marchHealth, data.KipTrapDamage);
                    }

                    KipLeave();
                    break;
            }

            KipReacted?.Invoke(reaction);
            yield return new WaitForSecondsRealtime(data.LineDuration);
            StartDuel();
        }

        private void KipLeave()
        {
            if (kip != null && kipLeaveMarker != null)
            {
                kip.LeaveTo(kipLeaveMarker.position, data.KipWalkSpeed);
            }
        }

        private void ShowLine(string text, float duration)
        {
            if (lineSubtitle != null && !string.IsNullOrEmpty(text))
            {
                lineSubtitle.Show(text, duration);
            }
        }

        private void StartDuel()
        {
            SetPhase(Act3VaultPhase.Duel);
            malenBoss.Activate();
        }

        private void HandleFinalParryOpened()
        {
            // Nivel antes de que la decisión lo cambie.
            CapturedMoralLevel = (int)playerMorality.Level;
        }

        private void HandleMalenMercy(MercyDecision decision)
        {
            if (Phase == Act3VaultPhase.Decided)
            {
                return;
            }

            int level = CapturedMoralLevel > 0 ? CapturedMoralLevel : (int)playerMorality.Level;
            CapturedMoralLevel = level;
            LastMalenDecision = decision;

            Act3MalenOutcome outcome = decision == MercyDecision.Execute ? Act3MalenOutcome.Executed : Act3MalenOutcome.Spared;
            session.RecordMalenOutcome(outcome, level);
            session.AdvanceAct3(Act3Step.MalenDecided);
            SetPhase(Act3VaultPhase.Decided);

            if (data.TryGetEnding(Act3Rules.BandFor(level), outcome, out Act3Ending ending))
            {
                ShowLine(ending.malenLine, data.DecisionLineDuration);
            }

            MalenDecided?.Invoke(decision);
            StartCoroutine(ToEpilogueRoutine());
        }

        private IEnumerator ToEpilogueRoutine()
        {
            yield return new WaitForSecondsRealtime(data.ToEpilogueDelay);

            // El texto se muestra antes del fundido: el fundido (OnGUI) taparía el subtítulo.
            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }

            string sceneName = data.EpilogueSceneName;
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                sceneName = loopData.CampSceneName;
            }

            SceneManager.LoadScene(sceneName);
        }
    }
}

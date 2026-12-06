using System;
using System.Collections;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Epílogo del Acto III (Act3_Epilogue): el campamento tras el final, sin narrador ni subtítulos de narración.
    /// Monta la escena según el final (banda moral x desenlace de Malen) y la reacción de Kip: estado del fuego,
    /// brotes, ceniza blanca, Malen herido, dónde está Kip y lo que deja si se fue. March camina libre; al llegar
    /// al fuego Kip reacciona sin palabras, pasa un tiempo y aparece solo el cartel final.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act3EpilogueDirector : MonoBehaviour
    {
        private const int DefaultLevel = 3;

        [SerializeField] private RunSession session;
        [SerializeField] private Act3Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerController march;
        [Tooltip("Opcional: nivel moral si el epílogo se abre directamente sin desenlace registrado.")]
        [SerializeField] private PlayerMorality morality;
        [SerializeField] private Act3KipActor kip;
        [SerializeField] private Transform kipSideMarker;
        [SerializeField] private Transform kipAcrossMarker;
        [SerializeField] private Transform fireCenter;

        [Header("Estados de la escena")]
        [SerializeField] private GameObject fireWarm;
        [SerializeField] private GameObject fireAustere;
        [SerializeField] private GameObject fireDead;
        [SerializeField] private GameObject sproutsRoot;
        [SerializeField] private GameObject whiteAshRoot;
        [Tooltip("Lo que Kip deja al irse (si se marcha por la verdad).")]
        [SerializeField] private GameObject brokenPieceRoot;
        [Tooltip("Fuego roto, esparcido, si Kip se vengó.")]
        [SerializeField] private GameObject scatteredFireRoot;
        [SerializeField] private GameObject malenWounded;

        [Header("Cartel final y luz")]
        [SerializeField] private ClosingSubtitle endCard;
        [SerializeField] private ScreenFadePlaceholder fade;
        [Tooltip("Opcional: luz del fuego; su intensidad se toma del estado del fuego.")]
        [SerializeField] private Light2D fireLight;

        private bool _reached;

        public Act3Ending AppliedEnding { get; private set; }
        public Act3FireState FireState { get; private set; }
        public Act3KipSeat KipSeat { get; private set; } = Act3KipSeat.Absent;
        public bool SproutsActive { get; private set; }
        public bool WhiteAshActive { get; private set; }
        public bool MalenPresent { get; private set; }

        /// <summary>True cuando el cartel final ya se mostró y se cerró el Acto III.</summary>
        public bool HasEnded { get; private set; }

        /// <summary>Se emite al cerrar el Acto III, justo antes del fundido final.</summary>
        public event Action Ended;

        private void Awake()
        {
            bool missing = session == null || data == null || loopData == null || march == null || kip == null
                           || kipSideMarker == null || kipAcrossMarker == null || fireCenter == null
                           || fireWarm == null || fireAustere == null || fireDead == null
                           || sproutsRoot == null || whiteAshRoot == null || brokenPieceRoot == null
                           || scatteredFireRoot == null || malenWounded == null || endCard == null || fade == null;
            if (missing)
            {
                Debug.LogError("[Act3EpilogueDirector] Faltan referencias.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            Act3EntryGuard.EnsureAct2Closed(session, data);

            // Abierta directamente: se perdona a Malen con el nivel moral actual (o 3).
            Act3MalenOutcome outcome = session.MalenOutcome == Act3MalenOutcome.None
                ? Act3MalenOutcome.Spared
                : session.MalenOutcome;
            int level = session.FinalMoralLevel > 0
                ? session.FinalMoralLevel
                : (morality != null ? (int)morality.Level : DefaultLevel);
            Act3MoralBand band = Act3Rules.BandFor(level);

            Act3Ending ending;
            data.TryGetEnding(band, outcome, out ending);
            AppliedEnding = ending;

            KipFinalReaction reaction = session.KipReaction != KipFinalReaction.None
                ? session.KipReaction
                : data.ReactionFor(KipTruthChoice.Silent, level);

            ApplyFire(ending.fire, reaction == KipFinalReaction.Avenges);
            SproutsActive = ending.sprouts;
            WhiteAshActive = ending.whiteAsh;
            MalenPresent = ending.malenInEpilogue;
            sproutsRoot.SetActive(SproutsActive);
            whiteAshRoot.SetActive(WhiteAshActive);
            malenWounded.SetActive(MalenPresent);

            ApplyKip(reaction, band);
        }

        private void ApplyFire(Act3FireState state, bool avenged)
        {
            // Si Kip se vengó el fuego está roto y muerto, diga lo que diga el final.
            FireState = avenged ? Act3FireState.Dead : state;
            fireWarm.SetActive(FireState == Act3FireState.Warm);
            fireAustere.SetActive(FireState == Act3FireState.Austere);
            fireDead.SetActive(FireState == Act3FireState.Dead);
            scatteredFireRoot.SetActive(avenged);

            if (fireLight != null)
            {
                switch (FireState)
                {
                    case Act3FireState.Warm:
                        fireLight.intensity = data.FireLightWarmIntensity;
                        break;
                    case Act3FireState.Austere:
                        fireLight.intensity = data.FireLightAustereIntensity;
                        break;
                    default:
                        fireLight.intensity = data.FireLightDeadIntensity;
                        break;
                }
            }
        }

        private void ApplyKip(KipFinalReaction reaction, Act3MoralBand band)
        {
            brokenPieceRoot.SetActive(false);

            if (reaction == KipFinalReaction.Stays)
            {
                bool side = band == Act3MoralBand.Compassionate;
                KipSeat = side ? Act3KipSeat.Side : Act3KipSeat.Across;
                kip.gameObject.SetActive(true);
                kip.PlaceAt((side ? kipSideMarker : kipAcrossMarker).position);
                kip.FaceTowards(fireCenter.position);
                return;
            }

            KipSeat = Act3KipSeat.Absent;
            kip.gameObject.SetActive(false);
            if (reaction == KipFinalReaction.Leaves)
            {
                brokenPieceRoot.SetActive(true);
            }
        }

        private void Update()
        {
            if (_reached)
            {
                return;
            }

            if (Vector2.Distance(march.transform.position, fireCenter.position) <= data.FireReachRadius)
            {
                ReachFire();
            }
        }

        /// <summary>Equivale a que March llegue al fuego. Devuelve false si ya ocurrió.</summary>
        public bool ReachFire()
        {
            if (_reached || !enabled)
            {
                return false;
            }

            _reached = true;
            StartCoroutine(EndSequence());
            return true;
        }

        private IEnumerator EndSequence()
        {
            float half = data.EpilogueHoldSeconds * 0.5f;

            // Kip reacciona sin palabras.
            if (KipSeat == Act3KipSeat.Side)
            {
                kip.FaceTowards(march.transform.position);
                yield return new WaitForSecondsRealtime(data.EpilogueHoldSeconds);
            }
            else if (KipSeat == Act3KipSeat.Across)
            {
                kip.FaceTowards(march.transform.position);
                yield return new WaitForSecondsRealtime(half);
                kip.FaceTowards(fireCenter.position);
                yield return new WaitForSecondsRealtime(half);
            }
            else
            {
                yield return new WaitForSecondsRealtime(data.EpilogueHoldSeconds);
            }

            // El cartel va antes del fundido: el fundido (OnGUI) taparía el texto.
            endCard.Show(AppliedEnding.endCardText, data.EndCardDuration);
            yield return new WaitForSecondsRealtime(data.EndCardDuration);

            session.AdvanceAct3(Act3Step.Closed);
            HasEnded = true;
            Ended?.Invoke();

            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }

            SceneManager.LoadScene(loopData.CampSceneName);
        }
    }
}

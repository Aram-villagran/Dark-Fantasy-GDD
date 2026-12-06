using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Último fuego del Acto III (Act3_LastFire), en el borde del cráter. Kip se coloca según la moral de March.
    /// March puede contarle la verdad (INTERACTUAR cerca de Kip) o callar (acercarse a la salida sin contarlo).
    /// Contar bloquea a March, muestra las líneas y reproduce la reacción final de Kip (se queda, se va o se venga
    /// con una trampa de chatarra no letal). Callar no provoca reacción: Kip no lo sabe. Usa tiempo sin escalar en textos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act3LastFireDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act3Data data;
        [SerializeField] private PlayerController march;
        [SerializeField] private Health marchHealth;
        [SerializeField] private PlayerMorality morality;
        [SerializeField] private Act3KipActor kip;

        [Header("Puntos de la escena")]
        [SerializeField] private Transform kipSideMarker;
        [SerializeField] private Transform kipAcrossMarker;
        [SerializeField] private Transform kipApartMarker;
        [SerializeField] private Transform kipLeaveMarker;
        [SerializeField] private SceneExit exit;

        [Header("Texto")]
        [SerializeField] private ClosingSubtitle subtitle;

        private GUIStyle _promptStyle;
        private bool _interactWasHeld;

        public Act3LastFirePhase Phase { get; private set; } = Act3LastFirePhase.Free;

        /// <summary>True una vez registrada la decisión (contó o calló).</summary>
        public bool Decided => session != null && session.Act3Step >= Act3Step.KipDecided;

        /// <summary>Decisión registrada sobre la verdad.</summary>
        public KipTruthChoice Choice => session != null ? session.KipTruthChoice : KipTruthChoice.None;

        /// <summary>Reacción registrada de Kip.</summary>
        public KipFinalReaction Reaction => session != null ? session.KipReaction : KipFinalReaction.None;

        /// <summary>True mientras el control de March está bloqueado.</summary>
        public bool MarchLocked { get; private set; }

        /// <summary>True mientras se muestra el aviso de contárselo a Kip.</summary>
        public bool PromptVisible { get; private set; }

        /// <summary>March se lo ha contado a Kip (tras registrar la decisión).</summary>
        public event Action Told;

        /// <summary>March ha callado (decisión registrada).</summary>
        public event Action Silenced;

        /// <summary>Se emite al empezar a reproducirse la reacción de Kip.</summary>
        public event Action<KipFinalReaction> ReactionPlayed;

        private void Awake()
        {
            bool missing = session == null || data == null || march == null || marchHealth == null
                           || morality == null || kip == null || kipSideMarker == null || kipAcrossMarker == null
                           || kipApartMarker == null || kipLeaveMarker == null || exit == null || subtitle == null;
            if (missing)
            {
                Debug.LogError("[Act3LastFireDirector] Faltan referencias.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            Act3EntryGuard.EnsureAct2Closed(session, data);
            exit.SetSceneOverride(data.TessaSceneName);

            if (Decided)
            {
                // Recarga: no hay decisión que tomar.
                Phase = Act3LastFirePhase.Decided;
                KipFinalReaction reaction = session.KipReaction;
                if (reaction == KipFinalReaction.Leaves || reaction == KipFinalReaction.Avenges)
                {
                    kip.gameObject.SetActive(false);
                }
                else
                {
                    PlaceKip(kipSideMarker);
                }

                return;
            }

            int level = (int)morality.Level;
            Transform marker = level >= 4 ? kipSideMarker : (level == 3 ? kipAcrossMarker : kipApartMarker);
            PlaceKip(marker);
        }

        private void PlaceKip(Transform marker)
        {
            kip.PlaceAt(marker.position);
            kip.FaceTowards(march.transform.position);
        }

        private void Update()
        {
            bool held = march.Input != null && march.Input.IsInteractHeld;
            bool pressed = held && !_interactWasHeld;
            _interactWasHeld = held;

            if (Phase != Act3LastFirePhase.Free || Decided)
            {
                PromptVisible = false;
                return;
            }

            PromptVisible = IsNearKip();
            if (pressed && PromptVisible)
            {
                BeginTell();
                return;
            }

            if (Vector2.Distance(march.transform.position, exit.transform.position) <= data.SilentCommitRadius)
            {
                CommitSilence();
            }
        }

        private bool IsNearKip()
        {
            return kip != null && kip.gameObject.activeInHierarchy
                   && Vector2.Distance(march.transform.position, kip.transform.position) <= data.TellRadius;
        }

        /// <summary>Equivale a pulsar INTERACTUAR cerca de Kip. Devuelve false si no es posible.</summary>
        public bool BeginTell()
        {
            if (!enabled || Phase != Act3LastFirePhase.Free || Decided || !IsNearKip())
            {
                return false;
            }

            Phase = Act3LastFirePhase.Telling;
            PromptVisible = false;
            LockMarch(kip.transform.position);
            StartCoroutine(TellSequence());
            return true;
        }

        private void CommitSilence()
        {
            session.RecordKipTruthChoice(KipTruthChoice.Silent);
            session.AdvanceAct3(Act3Step.KipDecided);
            Phase = Act3LastFirePhase.Decided;
            PromptVisible = false;
            Silenced?.Invoke();
        }

        private IEnumerator TellSequence()
        {
            string[] lines = data.TellLines;
            for (int i = 0; lines != null && i < lines.Length; i++)
            {
                subtitle.Show(lines[i], data.LineDuration);
                yield return new WaitForSecondsRealtime(data.LineDuration);
            }

            // El nivel para la reacción es el de antes de aplicar el cambio de moral de contarlo.
            KipFinalReaction reaction = data.ReactionFor(KipTruthChoice.Told, (int)morality.Level);

            if (data.TellMoralityDelta != 0)
            {
                // Única API pública para fijar el valor; el delta se suma al valor actual.
                morality.SetValueForDebug(morality.Value + data.TellMoralityDelta);
            }

            session.RecordKipTruthChoice(KipTruthChoice.Told);
            session.RecordKipReaction(reaction);
            session.AdvanceAct3(Act3Step.KipDecided);
            Told?.Invoke();

            Phase = Act3LastFirePhase.Reacting;
            ReactionPlayed?.Invoke(reaction);

            switch (reaction)
            {
                case KipFinalReaction.Stays:
                    subtitle.Show(data.KipStaysLine, data.LineDuration);
                    kip.WalkTo(kipSideMarker.position, data.KipWalkSpeed);
                    break;

                case KipFinalReaction.Leaves:
                    subtitle.Show(data.KipLeavesLine, data.LineDuration);
                    kip.LeaveTo(kipLeaveMarker.position, data.KipWalkSpeed);
                    break;

                case KipFinalReaction.Avenges:
                    subtitle.Show(data.KipAvengesLine, data.LineDuration);
                    kip.ThrowTrap(marchHealth, data.KipTrapDamage);
                    kip.LeaveTo(kipLeaveMarker.position, data.KipWalkSpeed);
                    break;
            }

            yield return new WaitForSecondsRealtime(data.LineDuration);

            Phase = Act3LastFirePhase.Decided;
            UnlockMarch();
        }

        private void LockMarch(Vector2 lookAt)
        {
            MarchLocked = true;
            if (march.Input != null)
            {
                march.Input.enabled = false;
            }

            if (march.Body != null)
            {
                march.Body.linearVelocity = Vector2.zero;
            }

            march.SetFacingDirection(lookAt - (Vector2)march.transform.position);
        }

        private void UnlockMarch()
        {
            MarchLocked = false;
            if (march.Input != null)
            {
                march.Input.enabled = true;
            }
        }

        // Aviso placeholder, igual que el resto de textos del proyecto.
        private void OnGUI()
        {
            if (!PromptVisible || data == null)
            {
                return;
            }

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18
                };
                _promptStyle.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            }

            float height = 40f;
            GUI.Label(new Rect(0f, Screen.height - height - 130f, Screen.width, height), data.TellPrompt, _promptStyle);
        }
    }
}

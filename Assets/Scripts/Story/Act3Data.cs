using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Datos del Acto III: escenas, Kip y la verdad, la escena de Tessa, la Bóveda, el duelo con Malen y los finales.
    /// Todo valor marcado como PROPUESTA no está cerrado en el GDD v1.7.
    /// </summary>
    [CreateAssetMenu(fileName = "Act3Data", menuName = "DarkFantasyGD/Story/Act 3 Data")]
    public sealed class Act3Data : ScriptableObject
    {
        private const int LevelCount = 5;

        private static readonly KipFinalReaction[] DefaultToldReactions =
        {
            KipFinalReaction.Avenges, KipFinalReaction.Leaves, KipFinalReaction.Stays,
            KipFinalReaction.Stays, KipFinalReaction.Stays
        };

        private static readonly KipFinalReaction[] DefaultDiscoveredReactions =
        {
            KipFinalReaction.Avenges, KipFinalReaction.Leaves, KipFinalReaction.Leaves,
            KipFinalReaction.Stays, KipFinalReaction.Stays
        };

        [Header("Escenas del Acto III")]
        [SerializeField] private string lastFireSceneName = "Act3_LastFire";
        [SerializeField] private string tessaSceneName = "Act3_Tessa";
        [SerializeField] private string vaultSceneName = "Act3_Boveda";
        [SerializeField] private string epilogueSceneName = "Act3_Epilogue";

        [Header("Depuración")]
        [Tooltip("DEPURACIÓN: si se abre una escena del Acto III directamente en el editor con el Acto II sin cerrar, " +
                 "el director da por cerrados el Acto I y el II para poder probar el acto suelto.")]
        [SerializeField] private bool assumeAct2ClosedOnDirectOpen = true;

        [Header("Kip y la verdad (PROPUESTA)")]
        [Tooltip("Reacción de Kip si March se lo cuenta. Índice = nivel moral - 1 (1 = despiadado ... 5 = compasivo).")]
        [SerializeField] private KipFinalReaction[] toldReactionByLevel =
        {
            KipFinalReaction.Avenges, KipFinalReaction.Leaves, KipFinalReaction.Stays,
            KipFinalReaction.Stays, KipFinalReaction.Stays
        };
        [Tooltip("Reacción de Kip si lo descubre en la Bóveda. Índice = nivel moral - 1.")]
        [SerializeField] private KipFinalReaction[] discoveredReactionByLevel =
        {
            KipFinalReaction.Avenges, KipFinalReaction.Leaves, KipFinalReaction.Leaves,
            KipFinalReaction.Stays, KipFinalReaction.Stays
        };
        [Tooltip("Cambio de moralidad al contárselo a Kip (0 = ninguno).")]
        [SerializeField] private int tellMoralityDelta = 0;
        [Tooltip("Distancia de March a Kip a la que se puede contárselo.")]
        [SerializeField, Min(0f)] private float tellRadius = 1.6f;
        [Tooltip("Distancia al punto de salida a la que March se compromete a callar.")]
        [SerializeField, Min(0f)] private float silentCommitRadius = 2.2f;
        [SerializeField] private string tellPrompt = "INTERACTUAR: contárselo a Kip";
        [SerializeField] private string[] tellLines = { "Tessa no murió por la fiebre.", "Yo firmé. Yo la dejé allí." };
        [SerializeField, Min(0f)] private float lineDuration = 2.6f;
        [SerializeField] private string kipStaysLine = "…Sigo aquí.";
        [SerializeField] private string kipLeavesLine = "No puedo mirarte.";
        [SerializeField] private string kipAvengesLine = "Ella confiaba en ti.";
        [Tooltip("Lo que Malen le dice a March delante de Kip en la Bóveda si calló.")]
        [SerializeField] private string discoveryLine = "¿Todavía no se lo has contado? Tú firmaste su nombre.";
        [SerializeField, Min(0f)] private float kipWalkSpeed = 3f;
        [Tooltip("Daño no letal de la trampa de Kip (nunca deja a March en 0).")]
        [SerializeField, Min(0)] private int kipTrapDamage = 12;

        [Header("Escena de Tessa (PROPUESTA)")]
        [Tooltip("Una línea por día, en primera persona.")]
        [SerializeField]
        private string[] tessaBeatLines =
        {
            "Han brotado dos hojas junto al muro. Hoy no he tosido al verlas.",
            "El pañuelo vuelve manchado de luz. Lo guardo antes de que March lo vea.",
            "March duerme. Me cubro los brazos: las marcas ya no se esconden solas."
        };
        [Tooltip("Intensidad de las marcas pálidas de Tessa en cada día (0..1).")]
        [SerializeField] private float[] tessaMarksByBeat = { 0.35f, 0.65f, 0.95f };
        [Tooltip("Multiplicador de velocidad de Tessa en cada día.")]
        [SerializeField] private float[] tessaSpeedByBeat = { 1f, 0.75f, 0.5f };
        [SerializeField, Min(0f)] private float tessaBeatRadius = 1.2f;
        [SerializeField] private Color tessaLightColor = new Color(1f, 0.93f, 0.8f, 1f);
        [SerializeField, Min(0f)] private float tessaLightIntensity = 1f;
        [Tooltip("Segundos tras el último día antes del fundido.")]
        [SerializeField, Min(0f)] private float tessaEndDelay = 2.5f;

        [Header("Bóveda (PROPUESTA)")]
        [SerializeField] private Color vaultLightColor = new Color(0.55f, 0.62f, 0.8f, 1f);
        [SerializeField, Min(0f)] private float vaultLightIntensity = 0.55f;
        [SerializeField] private string[] weightyNames = { "El Custodio de la Bóveda", "La Hermana de Ceniza" };
        [SerializeField, Min(0f)] private float weightySpawnDelay = 1f;
        [SerializeField, Min(0f)] private float weightyNameDuration = 2.5f;
        [SerializeField] private string malenName = "Malen";
        [Tooltip("Segundos entre la línea de descubrimiento de Malen y la reacción de Kip.")]
        [SerializeField, Min(0f)] private float discoveryReactionDelay = 1.5f;

        [Header("Jefe Malen (PROPUESTA, estilo de March)")]
        [Tooltip("Fracción de vida por debajo de la cual Malen entra en su fase final.")]
        [SerializeField, Range(0f, 1f)] private float malenFinalPhaseFraction = 0.3f;
        [SerializeField, Min(1)] private int malenComboLength = 3;
        [SerializeField, Min(0f)] private float malenComboGap = 0.25f;
        [SerializeField, Min(0f)] private float malenDashTriggerDistance = 4f;
        [SerializeField, Min(0f)] private float malenDashSpeed = 12f;
        [SerializeField, Min(0f)] private float malenDashDuration = 0.18f;
        [SerializeField, Min(0f)] private float malenDashCooldown = 2.5f;
        [SerializeField, Range(0f, 1f)] private float malenGuardChance = 0.35f;
        [SerializeField, Min(0f)] private float malenGuardDuration = 0.6f;
        [Tooltip("Multiplicador del aviso de ataque en la fase final (más lento = más legible).")]
        [SerializeField, Min(0.1f)] private float malenFinalTelegraphMultiplier = 1.6f;
        [SerializeField] private Color malenFinalTint = new Color(1f, 0.82f, 0.82f, 1f);

        [Header("Desenlace y epílogo (PROPUESTA)")]
        [SerializeField, Min(0f)] private float decisionLineDuration = 3f;
        [SerializeField, Min(0f)] private float toEpilogueDelay = 2.5f;
        [Tooltip("Finales: banda moral x desenlace. Si falta alguno se usa el valor por defecto interno.")]
        [SerializeField] private Act3Ending[] endings = CreateDefaultEndings();
        [SerializeField, Min(0f)] private float epilogueHoldSeconds = 4f;
        [SerializeField, Min(0f)] private float endCardDuration = 3f;
        [Tooltip("Distancia de March al fuego a la que se da por llegado.")]
        [SerializeField, Min(0f)] private float fireReachRadius = 1.5f;

        [Header("Luz del fuego en el epílogo (PROPUESTA)")]
        [SerializeField, Min(0f)] private float fireLightWarmIntensity = 1.2f;
        [SerializeField, Min(0f)] private float fireLightAustereIntensity = 0.7f;
        [SerializeField, Min(0f)] private float fireLightDeadIntensity = 0.2f;

        public float FireLightWarmIntensity => fireLightWarmIntensity;
        public float FireLightAustereIntensity => fireLightAustereIntensity;
        public float FireLightDeadIntensity => fireLightDeadIntensity;

        public string LastFireSceneName => lastFireSceneName;
        public string TessaSceneName => tessaSceneName;
        public string VaultSceneName => vaultSceneName;
        public string EpilogueSceneName => epilogueSceneName;

        public bool AssumeAct2ClosedOnDirectOpen => assumeAct2ClosedOnDirectOpen;

        public KipFinalReaction[] ToldReactionByLevel => toldReactionByLevel;
        public KipFinalReaction[] DiscoveredReactionByLevel => discoveredReactionByLevel;
        public int TellMoralityDelta => tellMoralityDelta;
        public float TellRadius => tellRadius;
        public float SilentCommitRadius => silentCommitRadius;
        public string TellPrompt => tellPrompt;
        public string[] TellLines => tellLines;
        public float LineDuration => lineDuration;
        public string KipStaysLine => kipStaysLine;
        public string KipLeavesLine => kipLeavesLine;
        public string KipAvengesLine => kipAvengesLine;
        public string DiscoveryLine => discoveryLine;
        public float KipWalkSpeed => kipWalkSpeed;
        public int KipTrapDamage => kipTrapDamage;

        public string[] TessaBeatLines => tessaBeatLines;
        public float[] TessaMarksByBeat => tessaMarksByBeat;
        public float[] TessaSpeedByBeat => tessaSpeedByBeat;
        public float TessaBeatRadius => tessaBeatRadius;
        public Color TessaLightColor => tessaLightColor;
        public float TessaLightIntensity => tessaLightIntensity;
        public float TessaEndDelay => tessaEndDelay;

        public Color VaultLightColor => vaultLightColor;
        public float VaultLightIntensity => vaultLightIntensity;
        public string[] WeightyNames => weightyNames;
        public float WeightySpawnDelay => weightySpawnDelay;
        public float WeightyNameDuration => weightyNameDuration;
        public string MalenName => malenName;
        public float DiscoveryReactionDelay => discoveryReactionDelay;

        public float MalenFinalPhaseFraction => malenFinalPhaseFraction;
        public int MalenComboLength => malenComboLength;
        public float MalenComboGap => malenComboGap;
        public float MalenDashTriggerDistance => malenDashTriggerDistance;
        public float MalenDashSpeed => malenDashSpeed;
        public float MalenDashDuration => malenDashDuration;
        public float MalenDashCooldown => malenDashCooldown;
        public float MalenGuardChance => malenGuardChance;
        public float MalenGuardDuration => malenGuardDuration;
        public float MalenFinalTelegraphMultiplier => malenFinalTelegraphMultiplier;
        public Color MalenFinalTint => malenFinalTint;

        public float DecisionLineDuration => decisionLineDuration;
        public float ToEpilogueDelay => toEpilogueDelay;
        public Act3Ending[] Endings => endings;
        public float EpilogueHoldSeconds => epilogueHoldSeconds;
        public float EndCardDuration => endCardDuration;
        public float FireReachRadius => fireReachRadius;

        /// <summary>
        /// Reacción final de Kip: Told usa toldReactionByLevel, Silent usa discoveredReactionByLevel
        /// (nivel acotado a 1..5). None si la decisión es None. Con arrays vacíos o mal dimensionados usa los valores por defecto.
        /// </summary>
        public KipFinalReaction ReactionFor(KipTruthChoice choice, int moralLevel)
        {
            if (choice == KipTruthChoice.None)
            {
                return KipFinalReaction.None;
            }

            int index = Mathf.Clamp(moralLevel, 1, LevelCount) - 1;
            KipFinalReaction[] table = choice == KipTruthChoice.Told ? toldReactionByLevel : discoveredReactionByLevel;
            if (table == null || table.Length != LevelCount)
            {
                table = choice == KipTruthChoice.Told ? DefaultToldReactions : DefaultDiscoveredReactions;
            }

            return table[index];
        }

        /// <summary>
        /// Busca el final de una banda y un desenlace. Si no está en el array serializado usa el valor por defecto.
        /// Devuelve false solo si outcome es None.
        /// </summary>
        public bool TryGetEnding(Act3MoralBand band, Act3MalenOutcome outcome, out Act3Ending ending)
        {
            ending = default;
            if (outcome == Act3MalenOutcome.None)
            {
                return false;
            }

            if (TryFind(endings, band, outcome, out ending))
            {
                return true;
            }

            return TryFind(CreateDefaultEndings(), band, outcome, out ending);
        }

        private static bool TryFind(Act3Ending[] source, Act3MoralBand band, Act3MalenOutcome outcome, out Act3Ending ending)
        {
            if (source != null)
            {
                for (int i = 0; i < source.Length; i++)
                {
                    if (source[i].band == band && source[i].outcome == outcome)
                    {
                        ending = source[i];
                        return true;
                    }
                }
            }

            ending = default;
            return false;
        }

        private static Act3Ending[] CreateDefaultEndings()
        {
            return new[]
            {
                // Final A: compasivo y perdona. Fuego vivo, brotes, Malen herido en el epílogo.
                Make(Act3MoralBand.Compassionate, Act3MalenOutcome.Spared, string.Empty, Act3FireState.Warm, true, false, true),
                // Rematar como piedad.
                Make(Act3MoralBand.Compassionate, Act3MalenOutcome.Executed, "Gracias… por no dejarme así.", Act3FireState.Warm, false, false, false),
                // Final B: centro y remata.
                Make(Act3MoralBand.Center, Act3MalenOutcome.Executed, string.Empty, Act3FireState.Austere, false, false, false),
                Make(Act3MoralBand.Center, Act3MalenOutcome.Spared, string.Empty, Act3FireState.Austere, false, false, true),
                Make(Act3MoralBand.Ruthless, Act3MalenOutcome.Executed, string.Empty, Act3FireState.Dead, false, true, false),
                // Perdonar como crueldad: Malen sobrevive consumido.
                Make(Act3MoralBand.Ruthless, Act3MalenOutcome.Spared, "Déjame morir, March.", Act3FireState.Dead, false, true, true)
            };
        }

        private static Act3Ending Make(Act3MoralBand band, Act3MalenOutcome outcome, string malenLine,
            Act3FireState fire, bool sprouts, bool whiteAsh, bool malenInEpilogue)
        {
            return new Act3Ending
            {
                band = band,
                outcome = outcome,
                malenLine = malenLine,
                fire = fire,
                sprouts = sprouts,
                whiteAsh = whiteAsh,
                malenInEpilogue = malenInEpilogue,
                endCardText = "Fin"
            };
        }
    }
}

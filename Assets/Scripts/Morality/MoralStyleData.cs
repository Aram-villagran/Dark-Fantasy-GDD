using UnityEngine;

namespace DarkFantasyGD.Morality
{
    /// <summary>Un perfil de estilo de combate por nivel moral.</summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Morality/Moral Style Data", fileName = "MoralStyleData")]
    public sealed class MoralStyleData : ScriptableObject
    {
        [Tooltip("Nivel 1: Luz Blanca (despiadado).")]
        [SerializeField] private MoralStyleProfile whiteLight =
            new MoralStyleProfile(1.35f, 1f, 0.75f, 8f, 0f, 1.6f, 8f, false, 1f, 1f);
        [Tooltip("Nivel 2: Hierro Oxidado.")]
        [SerializeField] private MoralStyleProfile rustedIron =
            new MoralStyleProfile(1.15f, 1f, 0.9f, 4f, 0f, 1.3f, 4f, false, 1f, 1f);
        [Tooltip("Nivel 3: Ceniza Tibia (neutral; puede modular el Resplandor).")]
        [SerializeField] private MoralStyleProfile warmAsh =
            new MoralStyleProfile(1f, 1f, 1f, 0f, 0f, 1f, 0f, true, 0.4f, 1.2f);
        [Tooltip("Nivel 4: Rescoldo Sereno.")]
        [SerializeField] private MoralStyleProfile sereneEmber =
            new MoralStyleProfile(0.9f, 0.85f, 1.15f, 0f, 0.1f, 0.6f, 0f, false, 1f, 1f);
        [Tooltip("Nivel 5: Vigilia del Alba (compasivo).")]
        [SerializeField] private MoralStyleProfile dawnVigil =
            new MoralStyleProfile(0.75f, 0.7f, 1.3f, 0f, 0.2f, 0.4f, 0f, false, 1f, 1f);

        /// <summary>Perfil del nivel indicado.</summary>
        public MoralStyleProfile GetProfile(MoralLevel level)
        {
            switch (level)
            {
                case MoralLevel.WhiteLight: return whiteLight;
                case MoralLevel.RustedIron: return rustedIron;
                case MoralLevel.WarmAsh: return warmAsh;
                case MoralLevel.SereneEmber: return sereneEmber;
                case MoralLevel.DawnVigil: return dawnVigil;
                default: return MoralStyleProfile.Neutral;
            }
        }

        private void OnValidate()
        {
            whiteLight.Sanitize();
            rustedIron.Sanitize();
            warmAsh.Sanitize();
            sereneEmber.Sanitize();
            dawnVigil.Sanitize();
        }
    }
}

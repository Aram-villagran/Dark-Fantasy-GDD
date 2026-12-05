using System;
using UnityEngine;

namespace DarkFantasyGD.Morality
{
    /// <summary>Perfil de estilo de combate de un nivel moral. Cambia el estilo, no la potencia global.</summary>
    [Serializable]
    public struct MoralStyleProfile
    {
        [Tooltip("Multiplicador del daño que inflige March.")]
        [SerializeField] private float damageMultiplier;
        [Tooltip("Multiplicador del daño que recibe March.")]
        [SerializeField] private float damageTakenMultiplier;
        [Tooltip("Multiplicador de la duración (alcance) del dash.")]
        [SerializeField] private float dashDurationMultiplier;
        [Tooltip("Daño que inflige el dash al embestir (0 = no embiste).")]
        [SerializeField] private float dashRamDamage;
        [Tooltip("Segundos extra de invulnerabilidad durante el dash.")]
        [SerializeField] private float dashExtraInvulnerability;
        [Tooltip("Multiplicador de poder del Resplandor.")]
        [SerializeField] private float radianceDamageMultiplier;
        [Tooltip("Autodaño al usar el Resplandor.")]
        [SerializeField] private float radianceSelfDamage;
        [Tooltip("Si el jugador puede modular la intensidad del Resplandor.")]
        [SerializeField] private bool radianceModulates;
        [Tooltip("Factor mínimo de modulación del Resplandor.")]
        [SerializeField] private float radianceModulationMin;
        [Tooltip("Factor máximo de modulación del Resplandor.")]
        [SerializeField] private float radianceModulationMax;

        public MoralStyleProfile(
            float damageMultiplier,
            float damageTakenMultiplier,
            float dashDurationMultiplier,
            float dashRamDamage,
            float dashExtraInvulnerability,
            float radianceDamageMultiplier,
            float radianceSelfDamage,
            bool radianceModulates,
            float radianceModulationMin,
            float radianceModulationMax)
        {
            this.damageMultiplier = damageMultiplier;
            this.damageTakenMultiplier = damageTakenMultiplier;
            this.dashDurationMultiplier = dashDurationMultiplier;
            this.dashRamDamage = dashRamDamage;
            this.dashExtraInvulnerability = dashExtraInvulnerability;
            this.radianceDamageMultiplier = radianceDamageMultiplier;
            this.radianceSelfDamage = radianceSelfDamage;
            this.radianceModulates = radianceModulates;
            this.radianceModulationMin = radianceModulationMin;
            this.radianceModulationMax = radianceModulationMax;
        }

        /// <summary>Perfil sin efecto (multiplicadores 1, sin embestida ni autodaño).</summary>
        public static MoralStyleProfile Neutral => new MoralStyleProfile(1f, 1f, 1f, 0f, 0f, 1f, 0f, false, 1f, 1f);

        public float DamageMultiplier => damageMultiplier;
        public float DamageTakenMultiplier => damageTakenMultiplier;
        public float DashDurationMultiplier => dashDurationMultiplier;
        public float DashRamDamage => dashRamDamage;
        public float DashExtraInvulnerability => dashExtraInvulnerability;
        public float RadianceDamageMultiplier => radianceDamageMultiplier;
        public float RadianceSelfDamage => radianceSelfDamage;
        public bool RadianceModulates => radianceModulates;
        public float RadianceModulationMin => radianceModulationMin;
        public float RadianceModulationMax => radianceModulationMax;

        /// <summary>Corrige valores fuera de rango (lo llama el OnValidate del asset).</summary>
        public void Sanitize()
        {
            damageMultiplier = Mathf.Max(0f, damageMultiplier);
            damageTakenMultiplier = Mathf.Max(0f, damageTakenMultiplier);
            dashDurationMultiplier = Mathf.Max(0.1f, dashDurationMultiplier);
            dashRamDamage = Mathf.Max(0f, dashRamDamage);
            dashExtraInvulnerability = Mathf.Max(0f, dashExtraInvulnerability);
            radianceDamageMultiplier = Mathf.Max(0f, radianceDamageMultiplier);
            radianceSelfDamage = Mathf.Max(0f, radianceSelfDamage);
            radianceModulationMin = Mathf.Max(0f, radianceModulationMin);
            radianceModulationMax = Mathf.Max(radianceModulationMin, radianceModulationMax);
        }
    }
}

using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>Datos de diseño de vida, invulnerabilidad y knockback de un personaje.</summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Combat/Health Data", fileName = "HealthData")]
    public sealed class HealthData : ScriptableObject
    {
        [Header("Vida")]
        [Tooltip("Vida máxima del personaje.")]
        [SerializeField, Min(1f)] private float maxHealth = 50f;
        [Tooltip("Segundos de invulnerabilidad tras recibir daño.")]
        [SerializeField, Min(0f)] private float invulnerabilityDuration = 0.5f;

        [Header("Knockback")]
        [Tooltip("Velocidad del empuje al recibir un golpe (unidades por segundo).")]
        [SerializeField, Min(0f)] private float knockbackSpeed = 6f;
        [Tooltip("Segundos que dura el empuje.")]
        [SerializeField, Min(0f)] private float knockbackDuration = 0.1f;

        public float MaxHealth => maxHealth;
        public float InvulnerabilityDuration => invulnerabilityDuration;
        public float KnockbackSpeed => knockbackSpeed;
        public float KnockbackDuration => knockbackDuration;

        /// <summary>Aplica los valores de diseño (usado por las herramientas de editor al crear el asset).</summary>
        public void Configure(float newMaxHealth, float newInvulnerability, float newKnockbackSpeed, float newKnockbackDuration)
        {
            maxHealth = newMaxHealth;
            invulnerabilityDuration = newInvulnerability;
            knockbackSpeed = newKnockbackSpeed;
            knockbackDuration = newKnockbackDuration;
            OnValidate();
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            invulnerabilityDuration = Mathf.Max(0f, invulnerabilityDuration);
            knockbackSpeed = Mathf.Max(0f, knockbackSpeed);
            knockbackDuration = Mathf.Max(0f, knockbackDuration);
        }
    }
}

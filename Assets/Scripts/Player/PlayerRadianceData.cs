using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>Datos de diseño del Resplandor y de la sonda de la embestida del dash.</summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Radiance Data", fileName = "PlayerRadianceData")]
    public sealed class PlayerRadianceData : ScriptableObject
    {
        [Header("Resplandor")]
        [Tooltip("Daño base del Resplandor antes de aplicar el estilo moral.")]
        [SerializeField, Min(0f)] private float baseDamage = 15f;
        [Tooltip("Radio del pulso alrededor de March.")]
        [SerializeField, Min(0f)] private float radius = 2.2f;
        [Tooltip("Segundos mínimos entre usos.")]
        [SerializeField, Min(0f)] private float cooldown = 1.5f;
        [Tooltip("Segundos de carga (no escalados) para el pulso máximo cuando el estilo permite modularlo.")]
        [SerializeField, Min(0f)] private float maxChargeTime = 0.6f;
        [Tooltip("Segundos que se ve el anillo placeholder.")]
        [SerializeField, Min(0f)] private float visualDuration = 0.15f;

        [Header("Embestida del dash")]
        [Tooltip("Radio de la sonda que detecta enemigos durante el dash.")]
        [SerializeField, Min(0f)] private float ramProbeRadius = 0.45f;
        [Tooltip("Distancia de la sonda por delante de March, en la dirección del dash.")]
        [SerializeField, Min(0f)] private float ramProbeOffset = 0.35f;

        public float BaseDamage => baseDamage;
        public float Radius => radius;
        public float Cooldown => cooldown;
        public float MaxChargeTime => maxChargeTime;
        public float VisualDuration => visualDuration;
        public float RamProbeRadius => ramProbeRadius;
        public float RamProbeOffset => ramProbeOffset;

        private void OnValidate()
        {
            baseDamage = Mathf.Max(0f, baseDamage);
            radius = Mathf.Max(0f, radius);
            cooldown = Mathf.Max(0f, cooldown);
            maxChargeTime = Mathf.Max(0f, maxChargeTime);
            visualDuration = Mathf.Max(0f, visualDuration);
            ramProbeRadius = Mathf.Max(0f, ramProbeRadius);
            ramProbeOffset = Mathf.Max(0f, ramProbeOffset);
        }
    }
}

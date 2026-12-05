using UnityEngine;

namespace DarkFantasyGD.Morality
{
    /// <summary>Datos de diseño del medidor moral: rango, umbrales de nivel y deltas por decisión.</summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Morality/Morality Data", fileName = "MoralityData")]
    public sealed class MoralityData : ScriptableObject
    {
        [Header("Rango")]
        [Tooltip("Valor mínimo del medidor.")]
        [SerializeField] private int minValue = -100;
        [Tooltip("Valor máximo del medidor.")]
        [SerializeField] private int maxValue = 100;
        [Tooltip("Valor inicial del medidor.")]
        [SerializeField] private int startValue = 0;

        [Header("Umbrales de nivel (valor mínimo para entrar al nivel)")]
        [Tooltip("Mínimo del nivel 5 (Vigilia del Alba).")]
        [SerializeField] private int level5Min = 60;
        [Tooltip("Mínimo del nivel 4 (Rescoldo Sereno).")]
        [SerializeField] private int level4Min = 20;
        [Tooltip("Mínimo del nivel 3 (Ceniza Tibia).")]
        [SerializeField] private int level3Min = -19;
        [Tooltip("Mínimo del nivel 2 (Hierro Oxidado). Por debajo es nivel 1 (Luz Blanca).")]
        [SerializeField] private int level2Min = -59;

        [Header("Enemigos comunes")]
        [Tooltip("Delta al perdonar a un enemigo común.")]
        [SerializeField] private int commonSpareDelta = 1;
        [Tooltip("Delta al rematar a un enemigo común (negativo).")]
        [SerializeField] private int commonExecuteDelta = -1;
        [Tooltip("Límite NETO por incursión del aporte acumulado de enemigos comunes, en ambos sentidos.")]
        [SerializeField, Min(0)] private int commonRaidCap = 5;

        [Header("Enemigos con peso")]
        [Tooltip("Delta al perdonar a un enemigo con peso.")]
        [SerializeField] private int weightySpareDelta = 8;
        [Tooltip("Delta al rematar a un enemigo con peso (negativo).")]
        [SerializeField] private int weightyExecuteDelta = -15;

        [Header("Cámara lenta (decisión con peso)")]
        [Tooltip("Duración en segundos reales de la cámara lenta.")]
        [SerializeField, Min(0f)] private float slowMotionDuration = 1f;
        [Tooltip("Escala de tiempo durante la cámara lenta.")]
        [SerializeField, Range(0.01f, 1f)] private float slowMotionTimeScale = 0.3f;

        public int MinValue => minValue;
        public int MaxValue => maxValue;
        public int StartValue => startValue;
        public int Level5Min => level5Min;
        public int Level4Min => level4Min;
        public int Level3Min => level3Min;
        public int Level2Min => level2Min;
        public int CommonSpareDelta => commonSpareDelta;
        public int CommonExecuteDelta => commonExecuteDelta;
        public int CommonRaidCap => commonRaidCap;
        public int WeightySpareDelta => weightySpareDelta;
        public int WeightyExecuteDelta => weightyExecuteDelta;
        public float SlowMotionDuration => slowMotionDuration;
        public float SlowMotionTimeScale => slowMotionTimeScale;

        /// <summary>Aplica el rango y los umbrales (usado por herramientas de editor).</summary>
        public void ConfigureRange(int newMin, int newMax, int newStart, int newLevel5Min, int newLevel4Min, int newLevel3Min, int newLevel2Min)
        {
            minValue = newMin;
            maxValue = newMax;
            startValue = newStart;
            level5Min = newLevel5Min;
            level4Min = newLevel4Min;
            level3Min = newLevel3Min;
            level2Min = newLevel2Min;
            OnValidate();
        }

        private void OnValidate()
        {
            if (maxValue <= minValue) maxValue = minValue + 1;
            startValue = Mathf.Clamp(startValue, minValue, maxValue);

            // Umbrales estrictamente decrecientes dentro del rango.
            level5Min = Mathf.Clamp(level5Min, minValue, maxValue);
            level4Min = Mathf.Min(level4Min, level5Min - 1);
            level3Min = Mathf.Min(level3Min, level4Min - 1);
            level2Min = Mathf.Min(level2Min, level3Min - 1);

            commonRaidCap = Mathf.Max(0, commonRaidCap);
            commonSpareDelta = Mathf.Max(0, commonSpareDelta);
            commonExecuteDelta = Mathf.Min(0, commonExecuteDelta);
            weightySpareDelta = Mathf.Max(0, weightySpareDelta);
            weightyExecuteDelta = Mathf.Min(0, weightyExecuteDelta);
            slowMotionDuration = Mathf.Max(0f, slowMotionDuration);
            slowMotionTimeScale = Mathf.Clamp(slowMotionTimeScale, 0.01f, 1f);
        }
    }
}

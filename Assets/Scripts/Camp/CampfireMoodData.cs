using DarkFantasyGD.Morality;
using UnityEngine;

namespace DarkFantasyGD.Camp
{
    /// <summary>Aspecto de la hoguera por nivel moral (GDD v1.7): 5 dorada y grande ... 1 casi cenizas con chispas pálidas.</summary>
    [CreateAssetMenu(fileName = "CampfireMoodData", menuName = "DarkFantasyGD/Camp/Campfire Mood Data")]
    public sealed class CampfireMoodData : ScriptableObject
    {
        [SerializeField] private CampfireMood[] moods = CreateDefaults();
        [SerializeField, Min(0f)] private float transitionDuration = 2f;

        public float TransitionDuration => transitionDuration;

        /// <summary>Entrada del nivel pedido; si falta en el array usa los valores por defecto.</summary>
        public CampfireMood Get(MoralLevel level)
        {
            if (moods != null)
            {
                for (int i = 0; i < moods.Length; i++)
                {
                    if (moods[i].level == level)
                    {
                        return moods[i];
                    }
                }
            }

            CampfireMood[] defaults = CreateDefaults();
            for (int i = 0; i < defaults.Length; i++)
            {
                if (defaults[i].level == level)
                {
                    return defaults[i];
                }
            }

            return defaults[2];
        }

        private static CampfireMood[] CreateDefaults()
        {
            return new[]
            {
                // Nivel 1: casi cenizas; chispas pálidas puntuales; SIN luz blanca ni ambiente brillante.
                new CampfireMood
                {
                    level = MoralLevel.WhiteLight,
                    flameScale = 0.15f,
                    flameColor = new Color(0.55f, 0.35f, 0.25f, 0.6f),
                    emberColor = new Color(0.35f, 0.3f, 0.3f, 1f),
                    lightIntensity = 0.12f,
                    lightOuterRadius = 2.2f,
                    lightColor = new Color(0.6f, 0.4f, 0.3f, 1f),
                    flickerAmplitude = 0.05f,
                    flickerSpeed = 1.5f,
                    ambientColor = new Color(0.1f, 0.11f, 0.16f, 1f),
                    ambientIntensity = 0.18f,
                    paleSparks = true,
                    paleSparkInterval = 3.5f,
                    paleSparkColor = new Color(0.85f, 0.88f, 0.95f, 0.8f),
                    paleSparkLifetime = 1.4f
                },
                // Nivel 2: frío y pequeño.
                new CampfireMood
                {
                    level = MoralLevel.RustedIron,
                    flameScale = 0.45f,
                    flameColor = new Color(0.85f, 0.5f, 0.3f, 0.9f),
                    emberColor = new Color(0.5f, 0.3f, 0.25f, 1f),
                    lightIntensity = 0.45f,
                    lightOuterRadius = 3.6f,
                    lightColor = new Color(0.9f, 0.6f, 0.4f, 1f),
                    flickerAmplitude = 0.1f,
                    flickerSpeed = 2f,
                    ambientColor = new Color(0.14f, 0.15f, 0.22f, 1f),
                    ambientIntensity = 0.28f
                },
                // Nivel 3: austero.
                new CampfireMood
                {
                    level = MoralLevel.WarmAsh,
                    flameScale = 0.7f,
                    flameColor = new Color(1f, 0.6f, 0.25f, 1f),
                    emberColor = new Color(0.7f, 0.35f, 0.2f, 1f),
                    lightIntensity = 0.8f,
                    lightOuterRadius = 4.6f,
                    lightColor = new Color(1f, 0.65f, 0.35f, 1f),
                    flickerAmplitude = 0.14f,
                    flickerSpeed = 2.5f,
                    ambientColor = new Color(0.2f, 0.18f, 0.22f, 1f),
                    ambientIntensity = 0.4f
                },
                // Nivel 4: cálido.
                new CampfireMood
                {
                    level = MoralLevel.SereneEmber,
                    flameScale = 0.9f,
                    flameColor = new Color(1f, 0.7f, 0.3f, 1f),
                    emberColor = new Color(0.9f, 0.45f, 0.2f, 1f),
                    lightIntensity = 1.1f,
                    lightOuterRadius = 5.6f,
                    lightColor = new Color(1f, 0.72f, 0.4f, 1f),
                    flickerAmplitude = 0.16f,
                    flickerSpeed = 2.8f,
                    ambientColor = new Color(0.28f, 0.22f, 0.2f, 1f),
                    ambientIntensity = 0.55f
                },
                // Nivel 5: grande, cálida y dorada.
                new CampfireMood
                {
                    level = MoralLevel.DawnVigil,
                    flameScale = 1.2f,
                    flameColor = new Color(1f, 0.82f, 0.35f, 1f),
                    emberColor = new Color(1f, 0.6f, 0.2f, 1f),
                    lightIntensity = 1.5f,
                    lightOuterRadius = 7f,
                    lightColor = new Color(1f, 0.8f, 0.45f, 1f),
                    flickerAmplitude = 0.18f,
                    flickerSpeed = 3f,
                    ambientColor = new Color(0.4f, 0.3f, 0.2f, 1f),
                    ambientIntensity = 0.7f
                }
            };
        }
    }
}

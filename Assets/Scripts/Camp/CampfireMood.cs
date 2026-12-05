using System;
using DarkFantasyGD.Morality;
using UnityEngine;

namespace DarkFantasyGD.Camp
{
    /// <summary>Aspecto de la hoguera y la luz ambiente del campamento para un nivel moral.</summary>
    [Serializable]
    public struct CampfireMood
    {
        public MoralLevel level;

        [Header("Llama y brasas")]
        public float flameScale;
        public Color flameColor;
        public Color emberColor;

        [Header("Luz de la hoguera")]
        public float lightIntensity;
        public float lightOuterRadius;
        public Color lightColor;
        public float flickerAmplitude;
        public float flickerSpeed;

        [Header("Luz global del campamento")]
        public Color ambientColor;
        public float ambientIntensity;

        [Header("Chispas pálidas puntuales (nunca un resplandor general)")]
        public bool paleSparks;
        public float paleSparkInterval;
        public Color paleSparkColor;
        public float paleSparkLifetime;

        /// <summary>Interpola los valores continuos; los discretos (chispas, nivel) toman los del destino.</summary>
        public static CampfireMood Lerp(in CampfireMood a, in CampfireMood b, float t)
        {
            CampfireMood r = b;
            r.flameScale = Mathf.Lerp(a.flameScale, b.flameScale, t);
            r.flameColor = Color.Lerp(a.flameColor, b.flameColor, t);
            r.emberColor = Color.Lerp(a.emberColor, b.emberColor, t);
            r.lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t);
            r.lightOuterRadius = Mathf.Lerp(a.lightOuterRadius, b.lightOuterRadius, t);
            r.lightColor = Color.Lerp(a.lightColor, b.lightColor, t);
            r.flickerAmplitude = Mathf.Lerp(a.flickerAmplitude, b.flickerAmplitude, t);
            r.flickerSpeed = Mathf.Lerp(a.flickerSpeed, b.flickerSpeed, t);
            r.ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t);
            r.ambientIntensity = Mathf.Lerp(a.ambientIntensity, b.ambientIntensity, t);
            return r;
        }
    }
}

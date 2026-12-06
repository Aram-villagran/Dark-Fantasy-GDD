using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Parámetros del despertar asustado de March (sobresalto, respiración agitada y pausa). Valores inmutables
    /// que el campamento copia de CampLoopData; el estado tendido solo los consume.
    /// </summary>
    public readonly struct NightmareWakeSettings
    {
        public readonly float StartleDuration;
        public readonly float StartleAngle;
        public readonly float StartleShake;
        public readonly int BreathCount;
        public readonly float BreathDuration;
        public readonly float BreathScale;
        public readonly float PauseBeforeRise;
        public readonly float WorriedLinger;

        public NightmareWakeSettings(
            float startleDuration, float startleAngle, float startleShake, int breathCount, float breathDuration,
            float breathScale, float pauseBeforeRise, float worriedLinger)
        {
            StartleDuration = Mathf.Max(0.01f, startleDuration);
            StartleAngle = Mathf.Clamp(startleAngle, 0f, 90f);
            StartleShake = Mathf.Max(0f, startleShake);
            BreathCount = Mathf.Max(0, breathCount);
            BreathDuration = Mathf.Max(0.01f, breathDuration);
            BreathScale = Mathf.Max(0f, breathScale);
            PauseBeforeRise = Mathf.Max(0f, pauseBeforeRise);
            WorriedLinger = Mathf.Max(0f, worriedLinger);
        }

        /// <summary>Duración de toda la secuencia: sobresalto + respiraciones + pausa.</summary>
        public float TotalDuration => StartleDuration + BreathCount * BreathDuration + PauseBeforeRise;
    }
}

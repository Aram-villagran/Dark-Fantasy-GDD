using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Marcas pálidas del Resplandor (placeholder): pintan varias piezas pequeñas con el color del halo de March
    /// (Act1Data.HaloColor) y las mantienen justo encima de su figura en el orden de dibujo.
    /// La intensidad escala la opacidad (1 = como en el presente, 0 = sin marcas).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaleMarks : MonoBehaviour
    {
        [SerializeField] private Act1Data data;
        [SerializeField] private SpriteRenderer anchor;
        [SerializeField] private SpriteRenderer[] marks = new SpriteRenderer[0];
        [SerializeField, Range(0f, 1f)] private float intensity = 1f;

        /// <summary>Opacidad que se aplicó a las marcas en la última llamada a <see cref="Apply"/>.</summary>
        public float AppliedAlpha { get; private set; }

        public int MarkCount => marks != null ? marks.Length : 0;

        public float Intensity => intensity;

        private void Awake()
        {
            if (data == null || anchor == null)
            {
                Debug.LogError("[PaleMarks] Faltan referencias (data, anchor).", this);
                enabled = false;
                return;
            }

            Apply();
        }

        /// <summary>Cambia la intensidad (flashback: más leves) y repinta.</summary>
        public void SetIntensity(float value)
        {
            intensity = Mathf.Clamp01(value);
            Apply();
        }

        private void Apply()
        {
            if (data == null || marks == null)
            {
                return;
            }

            Color color = data.HaloColor;
            AppliedAlpha = data.PaleMarkAlpha * intensity;
            color.a = AppliedAlpha;
            foreach (SpriteRenderer mark in marks)
            {
                if (mark != null)
                {
                    mark.color = color;
                    mark.enabled = AppliedAlpha > 0.001f;
                }
            }
        }

        private void LateUpdate()
        {
            if (anchor == null || marks == null)
            {
                return;
            }

            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i] != null)
                {
                    marks[i].sortingOrder = anchor.sortingOrder + 1 + i;
                }
            }
        }
    }
}

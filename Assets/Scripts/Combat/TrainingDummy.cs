using System;
using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Objetivo de práctica: cuenta golpes y hace un flash de color. Sin vida ni muerte.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class TrainingDummy : MonoBehaviour, IDamageable
    {
        [Header("Referencias")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Feedback placeholder")]
        [SerializeField] private Color flashColor = Color.red;
        [SerializeField, Min(0f)] private float flashDuration = 0.12f;

        private Color _baseColor = Color.white;
        private float _flashTimer;

        public int HitCount { get; private set; }

        public event Action<HitInfo> HitReceived;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                _baseColor = spriteRenderer.color;
            }
        }

        private void Update()
        {
            if (_flashTimer <= 0f)
            {
                return;
            }

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = _baseColor;
            }
        }

        public HitResult ReceiveHit(in HitInfo hit)
        {
            HitCount++;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = flashColor;
                _flashTimer = flashDuration;
            }

            HitReceived?.Invoke(hit);
            return HitResult.Hit;
        }
    }
}

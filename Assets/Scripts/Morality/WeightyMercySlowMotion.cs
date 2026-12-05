using System;
using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Morality
{
    /// <summary>
    /// Cámara lenta breve (nunca pausa) cuando un enemigo con peso queda vulnerable tras un parry perfecto.
    /// Termina al cumplirse la duración (tiempo real) o cuando el objetivo deja de ser vulnerable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeightyMercySlowMotion : MonoBehaviour
    {
        // Deuda conocida: la lista de enemigos es manual hasta que exista un registro de enemigos.
        [SerializeField] private MoralityData data;
        [SerializeField] private TrainingAttacker[] targets;

        private bool _active;
        private float _endTime;
        private float _originalTimeScale = 1f;
        private float _originalFixedDeltaTime = 0.02f;
        private TrainingAttacker _currentTarget;

        /// <summary>True mientras la cámara lenta está aplicada.</summary>
        public bool IsActive => _active;

        public event Action SlowMotionStarted;
        public event Action SlowMotionEnded;

        private void OnEnable()
        {
            if (targets == null)
            {
                return;
            }

            foreach (TrainingAttacker attacker in targets)
            {
                if (attacker == null) continue;
                attacker.VulnerabilityStarted += HandleVulnerabilityStarted;
                attacker.VulnerabilityEnded += HandleVulnerabilityEnded;
            }
        }

        private void OnDisable()
        {
            if (targets != null)
            {
                foreach (TrainingAttacker attacker in targets)
                {
                    if (attacker == null) continue;
                    attacker.VulnerabilityStarted -= HandleVulnerabilityStarted;
                    attacker.VulnerabilityEnded -= HandleVulnerabilityEnded;
                }
            }

            EndSlowMotion();
        }

        private void OnDestroy()
        {
            EndSlowMotion();
        }

        private void Update()
        {
            if (_active && Time.unscaledTime >= _endTime)
            {
                EndSlowMotion();
            }
        }

        private void HandleVulnerabilityStarted(TrainingAttacker attacker)
        {
            if (data == null || attacker.Weight != EnemyWeight.Weighty)
            {
                return;
            }

            if (!_active)
            {
                // Los valores originales se guardan una sola vez aunque se encadenen eventos.
                _originalTimeScale = Time.timeScale;
                _originalFixedDeltaTime = Time.fixedDeltaTime;
                _active = true;
                SlowMotionStarted?.Invoke();
            }

            _currentTarget = attacker;
            _endTime = Time.unscaledTime + data.SlowMotionDuration;
            Time.timeScale = data.SlowMotionTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime * data.SlowMotionTimeScale;
        }

        private void HandleVulnerabilityEnded(TrainingAttacker attacker)
        {
            if (_active && attacker == _currentTarget)
            {
                EndSlowMotion();
            }
        }

        private void EndSlowMotion()
        {
            if (!_active)
            {
                return;
            }

            _active = false;
            _currentTarget = null;
            Time.timeScale = _originalTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime;
            SlowMotionEnded?.Invoke();
        }
    }
}

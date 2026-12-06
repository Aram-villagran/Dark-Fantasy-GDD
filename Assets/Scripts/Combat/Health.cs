using System;
using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Vida reutilizable de un personaje: daño, invulnerabilidad tras el golpe y muerte.
    /// No contiene lógica de movimiento; el knockback lo aplica cada personaje con los datos de <see cref="HealthData"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour
    {
        [SerializeField] private HealthData data;

        private float _current;
        private float _invulnerableUntil = float.NegativeInfinity;
        private bool _initialized;

        public HealthData Data => data;
        public float Current => _current;
        public float Max => data != null ? data.MaxHealth : 0f;
        public bool IsDead => _initialized && _current <= 0f;
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        /// <summary>Se dispara al cambiar la vida (actual, máxima).</summary>
        public event Action<float, float> Changed;

        /// <summary>Se dispara una sola vez al llegar a 0.</summary>
        public event Action Died;

        private void Awake()
        {
            if (data == null)
            {
                Debug.LogError("[Health] Falta asignar HealthData.", this);
                enabled = false;
                return;
            }

            _current = data.MaxHealth;
            _initialized = true;
        }

        /// <summary>Resta vida. Devuelve false si está muerto, invulnerable o el daño no es positivo.</summary>
        public bool TryTakeDamage(float amount)
        {
            if (!_initialized || IsDead || IsInvulnerable || amount <= 0f)
            {
                return false;
            }

            _current = Mathf.Max(0f, _current - amount);
            _invulnerableUntil = Time.time + data.InvulnerabilityDuration;
            Changed?.Invoke(_current, data.MaxHealth);

            if (_current <= 0f)
            {
                Died?.Invoke();
            }

            return true;
        }

        /// <summary>Pone la vida a 0 aunque haya invulnerabilidad. No hace nada si ya está muerto.</summary>
        public void Kill()
        {
            if (!_initialized || IsDead)
            {
                return;
            }

            _current = 0f;
            Changed?.Invoke(_current, data.MaxHealth);
            Died?.Invoke();
        }

        /// <summary>
        /// Resta vida ignorando la invulnerabilidad, sin iniciarla, sin knockback y sin matar:
        /// deja al menos minRemaining. Devuelve el daño realmente aplicado.
        /// </summary>
        public float ApplyDirectDamage(float amount, float minRemaining)
        {
            if (!_initialized || IsDead || amount <= 0f)
            {
                return 0f;
            }

            float applied = Mathf.Min(amount, Mathf.Max(0f, _current - minRemaining));
            if (applied <= 0f)
            {
                return 0f;
            }

            _current -= applied;
            Changed?.Invoke(_current, data.MaxHealth);
            return applied;
        }

        /// <summary>
        /// Recupera vida con tope en el máximo. Devuelve la vida realmente recuperada (0 si está muerto,
        /// ya está llena o la cantidad no es positiva). Emite Changed solo si cambia.
        /// </summary>
        public float Heal(float amount)
        {
            if (!_initialized || IsDead || amount <= 0f)
            {
                return 0f;
            }

            float applied = Mathf.Min(amount, data.MaxHealth - _current);
            if (applied <= 0f)
            {
                return 0f;
            }

            _current += applied;
            Changed?.Invoke(_current, data.MaxHealth);
            return applied;
        }

        /// <summary>Restaura la vida completa y limpia la invulnerabilidad.</summary>
        public void ResetHealth()
        {
            if (data == null)
            {
                return;
            }

            _current = data.MaxHealth;
            _initialized = true;
            _invulnerableUntil = float.NegativeInfinity;
            Changed?.Invoke(_current, data.MaxHealth);
        }
    }
}

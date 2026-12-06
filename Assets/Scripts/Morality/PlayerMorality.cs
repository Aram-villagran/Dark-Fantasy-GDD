using System;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Morality
{
    /// <summary>Componente que posee el medidor moral del jugador y expone el perfil de estilo vigente.</summary>
    public sealed class PlayerMorality : MonoBehaviour
    {
        [SerializeField] private MoralityData moralityData;
        [SerializeField] private MoralStyleData styleData;
        [Tooltip("Opcional: si existe, la moral persiste entre escenas durante la sesión de juego.")]
        [SerializeField] private RunSession session;

        private MoralityMeter _meter;

        /// <summary>Medidor moral (null si falta MoralityData).</summary>
        public MoralityMeter Meter => _meter;
        public MoralityData MoralityData => moralityData;

        /// <summary>Sesión de juego enlazada (null si no hay): el remate le suma chatarra.</summary>
        public RunSession Session => session;
        public int Value => _meter != null ? _meter.Value : 0;
        public MoralLevel Level => _meter != null ? _meter.Level : MoralLevel.WarmAsh;

        /// <summary>Perfil del nivel actual; neutral si no hay datos de estilo o medidor.</summary>
        public MoralStyleProfile CurrentProfile =>
            styleData != null && _meter != null ? styleData.GetProfile(_meter.Level) : MoralStyleProfile.Neutral;

        public event Action<int, int> ValueChanged;
        public event Action<MoralLevel, MoralLevel> LevelChanged;
        public event Action<MercyDecision, EnemyWeight, int> DecisionApplied;

        private void Awake()
        {
            if (moralityData == null) return;

            _meter = new MoralityMeter(moralityData);

            // Persistencia de sesión: se aplica antes de suscribir nada, así no dispara eventos.
            // SetValue NO toca RaidCommonNet: el presupuesto de comunes de la incursión solo lo reinicia BeginRaid().
            if (session != null)
            {
                if (session.TryGetMorality(out int stored))
                {
                    _meter.SetValue(stored);
                }
                else
                {
                    session.StoreMorality(_meter.Value);
                }
            }

            _meter.ValueChanged += OnMeterValueChanged;
            _meter.ValueChanged += OnMeterValueStore;
            _meter.LevelChanged += OnMeterLevelChanged;
            _meter.DecisionApplied += OnMeterDecisionApplied;
        }

        private void OnDestroy()
        {
            if (_meter == null) return;
            _meter.ValueChanged -= OnMeterValueChanged;
            _meter.ValueChanged -= OnMeterValueStore;
            _meter.LevelChanged -= OnMeterLevelChanged;
            _meter.DecisionApplied -= OnMeterDecisionApplied;
        }

        /// <summary>Aplica una decisión y devuelve el delta aplicado (0 si el componente está inactivo).</summary>
        public int ApplyDecision(MercyDecision decision, EnemyWeight weight)
        {
            return _meter != null ? _meter.ApplyDecision(decision, weight) : 0;
        }

        /// <summary>Inicia una incursión (reinicia el tope de enemigos comunes).</summary>
        public void BeginRaid()
        {
            if (_meter != null) _meter.BeginRaid();
        }

        /// <summary>Fija el valor directamente (solo depuración).</summary>
        public void SetValueForDebug(int value)
        {
            if (_meter != null) _meter.SetValue(value);
        }

        private void OnMeterValueStore(int previous, int current)
        {
            if (session != null) session.StoreMorality(current);
        }

        private void OnMeterValueChanged(int previous, int current) => ValueChanged?.Invoke(previous, current);
        private void OnMeterLevelChanged(MoralLevel previous, MoralLevel current) => LevelChanged?.Invoke(previous, current);
        private void OnMeterDecisionApplied(MercyDecision decision, EnemyWeight weight, int delta)
        {
            // Contadores persistentes de decisiones con peso (se guardan con la partida).
            if (session != null && weight == EnemyWeight.Weighty)
            {
                session.RecordWeightyDecision(decision == MercyDecision.Spare);
            }

            DecisionApplied?.Invoke(decision, weight, delta);
        }
    }
}

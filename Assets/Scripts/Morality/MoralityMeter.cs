using System;
using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Morality
{
    /// <summary>Medidor moral oculto. Clase pura (sin MonoBehaviour) para poder probarla sin escena.</summary>
    public sealed class MoralityMeter
    {
        private readonly MoralityData _data;
        private int _value;

        public MoralityMeter(MoralityData data)
        {
            _data = data != null ? data : throw new ArgumentNullException(nameof(data));
            _value = Mathf.Clamp(data.StartValue, data.MinValue, data.MaxValue);
            Level = LevelFor(_value, data);
        }

        /// <summary>Valor actual (entero) dentro de [min, max].</summary>
        public int Value => _value;

        /// <summary>Nivel moral actual.</summary>
        public MoralLevel Level { get; private set; }

        /// <summary>Aporte neto acumulado de enemigos comunes en la incursión actual.</summary>
        public int RaidCommonNet { get; private set; }

        /// <summary>Cuánto se puede seguir sumando por enemigos comunes en esta incursión.</summary>
        public int RemainingCommonBudgetUp => _data.CommonRaidCap - RaidCommonNet;

        /// <summary>Cuánto se puede seguir restando (en positivo) por enemigos comunes en esta incursión.</summary>
        public int RemainingCommonBudgetDown => _data.CommonRaidCap + RaidCommonNet;

        /// <summary>(anterior, nuevo). Solo si el valor cambia.</summary>
        public event Action<int, int> ValueChanged;

        /// <summary>(anterior, nuevo). Solo si el nivel cambia.</summary>
        public event Action<MoralLevel, MoralLevel> LevelChanged;

        /// <summary>(decisión, peso, delta aplicado). Siempre, aunque el delta sea 0.</summary>
        public event Action<MercyDecision, EnemyWeight, int> DecisionApplied;

        /// <summary>Nivel que corresponde a un valor según los umbrales de los datos.</summary>
        public static MoralLevel LevelFor(int value, MoralityData data)
        {
            if (value >= data.Level5Min) return MoralLevel.DawnVigil;
            if (value >= data.Level4Min) return MoralLevel.SereneEmber;
            if (value >= data.Level3Min) return MoralLevel.WarmAsh;
            if (value >= data.Level2Min) return MoralLevel.RustedIron;
            return MoralLevel.WhiteLight;
        }

        /// <summary>Aplica una decisión de piedad y devuelve el delta realmente aplicado.</summary>
        public int ApplyDecision(MercyDecision decision, EnemyWeight weight)
        {
            bool spare = decision == MercyDecision.Spare;
            int delta;

            if (weight == EnemyWeight.Weighty)
            {
                delta = spare ? _data.WeightySpareDelta : _data.WeightyExecuteDelta;
            }
            else
            {
                delta = spare ? _data.CommonSpareDelta : _data.CommonExecuteDelta;
                int cap = _data.CommonRaidCap;
                int targetNet = Mathf.Clamp(RaidCommonNet + delta, -cap, cap);
                delta = targetNet - RaidCommonNet;
            }

            int previous = _value;
            int next = Mathf.Clamp(previous + delta, _data.MinValue, _data.MaxValue);
            int applied = next - previous;

            if (weight == EnemyWeight.Common) RaidCommonNet += applied;

            SetInternal(next);
            DecisionApplied?.Invoke(decision, weight, applied);
            return applied;
        }

        /// <summary>Inicia una incursión: reinicia el aporte neto de enemigos comunes.</summary>
        public void BeginRaid()
        {
            RaidCommonNet = 0;
        }

        /// <summary>Fija el valor directamente (depuración y pruebas). Se recorta al rango.</summary>
        public void SetValue(int value)
        {
            SetInternal(Mathf.Clamp(value, _data.MinValue, _data.MaxValue));
        }

        private void SetInternal(int newValue)
        {
            int previous = _value;
            if (newValue == previous) return;

            _value = newValue;
            ValueChanged?.Invoke(previous, newValue);

            MoralLevel newLevel = LevelFor(newValue, _data);
            if (newLevel != Level)
            {
                MoralLevel previousLevel = Level;
                Level = newLevel;
                LevelChanged?.Invoke(previousLevel, newLevel);
            }
        }
    }
}

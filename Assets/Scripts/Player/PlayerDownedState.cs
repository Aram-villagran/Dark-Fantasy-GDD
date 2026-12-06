using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// March tendido (llegada al refugio): velocidad cero, sin acciones. Se levanta al vencer la duración
    /// o al pulsar movimiento una vez pasado el mínimo. Con <see cref="ConfigureNightmare"/> despierta asustado:
    /// sobresalto, respiración agitada que se calma y pausa; el input no cuenta hasta que acaba la secuencia.
    /// </summary>
    public sealed class PlayerDownedState : PlayerState
    {
        private const float LyingAngle = 90f;
        // Cuánto de la incorporación se conserva al acabar el sobresalto (el cuerpo se va relajando).
        private const float SettledSitFraction = 0.6f;
        // Cuánto baja la amplitud de la última respiración respecto a la primera.
        private const float BreathCalmFactor = 0.6f;
        private const float ShakeFrequency = 55f;

        private float _startTime;
        private float _duration;
        private float _minBeforeInput;
        private bool _nightmare;
        private NightmareWakeSettings _settings;
        private bool _worriedSent;

        public PlayerDownedState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        /// <summary>True mientras suena la secuencia de la pesadilla (antes de poder levantarse).</summary>
        public bool NightmareSequenceActive => _nightmare && Time.time - _startTime < _settings.TotalDuration;

        /// <summary>True cuando ya puede levantarse con el input de movimiento (pasado el mínimo configurado).</summary>
        public bool InputWakeEnabled => Time.time - _startTime >= _minBeforeInput;

        public void Configure(float duration, float minBeforeInput)
        {
            _duration = Mathf.Max(0f, duration);
            _minBeforeInput = Mathf.Clamp(minBeforeInput, 0f, _duration);
            _nightmare = false;
        }

        /// <summary>Activa el despertar asustado en la próxima entrada (llamar después de <see cref="Configure"/>).</summary>
        public void ConfigureNightmare(NightmareWakeSettings settings)
        {
            _settings = settings;
            _nightmare = true;
        }

        public override void Enter()
        {
            _startTime = Time.time;
            _worriedSent = false;
            Controller.SetInvulnerable(false);
            Controller.SetVelocity(Vector2.zero);
            Controller.SetDownedVisual(true);
            if (_nightmare)
            {
                Controller.RequestExpression(MarchExpression.Frightened);
                ApplyNightmarePose(0f);
            }
        }

        public override void Exit()
        {
            Controller.SetDownedVisual(false);
            if (_nightmare)
            {
                // Si se sale a la fuerza antes de la pausa, no queda "Frightened" colgado.
                Controller.RequestNeutralAfter(_worriedSent ? _settings.WorriedLinger : 0f);
                _nightmare = false;
            }
        }

        public override void HandleUpdate()
        {
            float elapsed = Time.time - _startTime;
            if (_nightmare)
            {
                ApplyNightmarePose(elapsed);
                if (!_worriedSent && elapsed >= _settings.TotalDuration)
                {
                    // Fin de la pausa: se incorpora preocupado.
                    _worriedSent = true;
                    Controller.RequestExpression(MarchExpression.Worried);
                }
            }

            bool timeUp = elapsed >= _duration;
            bool inputWake = elapsed >= _minBeforeInput && Controller.MoveInput.sqrMagnitude > 0.01f;

            if (timeUp || inputWake)
            {
                Controller.CompleteDowned();
            }
        }

        public override void HandleFixedUpdate()
        {
            Controller.SetVelocity(Vector2.zero);
        }

        /// <summary>Pose del cuerpo según el instante de la secuencia: sobresalto, respiraciones y pausa.</summary>
        private void ApplyNightmarePose(float elapsed)
        {
            float sitAngle = LyingAngle - _settings.StartleAngle;
            float settledAngle = LyingAngle - _settings.StartleAngle * SettledSitFraction;
            float breathsEnd = _settings.StartleDuration + _settings.BreathCount * _settings.BreathDuration;
            float angle;
            float scale = 1f;

            if (elapsed < _settings.StartleDuration)
            {
                // Incorporación brusca (ease-out) con una sacudida que se apaga.
                float t = Mathf.Clamp01(elapsed / _settings.StartleDuration);
                float eased = 1f - (1f - t) * (1f - t);
                float shake = Mathf.Sin(elapsed * ShakeFrequency) * _settings.StartleShake * (1f - t);
                angle = Mathf.Lerp(LyingAngle, sitAngle, eased) + shake;
            }
            else
            {
                // El torso se relaja hacia settledAngle mientras dure la secuencia.
                float span = Mathf.Max(0.01f, _settings.TotalDuration - _settings.StartleDuration);
                float relax = Mathf.Clamp01((elapsed - _settings.StartleDuration) / span);
                angle = Mathf.Lerp(sitAngle, settledAngle, relax);

                if (elapsed < breathsEnd && _settings.BreathCount > 0)
                {
                    float into = elapsed - _settings.StartleDuration;
                    int index = Mathf.Min((int)(into / _settings.BreathDuration), _settings.BreathCount - 1);
                    float phase = into / _settings.BreathDuration - index;
                    float progress = _settings.BreathCount > 1 ? index / (float)(_settings.BreathCount - 1) : 0f;
                    float amplitude = _settings.BreathScale * Mathf.Lerp(1f, BreathCalmFactor, progress);
                    scale = 1f + Mathf.Sin(phase * Mathf.PI) * amplitude;
                }
            }

            Controller.SetDownedPose(angle, scale);
        }
    }
}

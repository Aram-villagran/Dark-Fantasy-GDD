using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// March tendido (llegada al refugio): velocidad cero, sin acciones. Se levanta al vencer la duración
    /// o al pulsar movimiento una vez pasado el mínimo.
    /// </summary>
    public sealed class PlayerDownedState : PlayerState
    {
        private float _startTime;
        private float _duration;
        private float _minBeforeInput;

        public PlayerDownedState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        public void Configure(float duration, float minBeforeInput)
        {
            _duration = Mathf.Max(0f, duration);
            _minBeforeInput = Mathf.Clamp(minBeforeInput, 0f, _duration);
        }

        public override void Enter()
        {
            _startTime = Time.time;
            Controller.SetInvulnerable(false);
            Controller.SetVelocity(Vector2.zero);
            Controller.SetDownedVisual(true);
        }

        public override void Exit()
        {
            Controller.SetDownedVisual(false);
        }

        public override void HandleUpdate()
        {
            float elapsed = Time.time - _startTime;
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
    }
}

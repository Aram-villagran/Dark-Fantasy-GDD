using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// March queda expuesto tras fallar un parry: no puede actuar mientras dura.
    /// </summary>
    public sealed class PlayerExposedState : PlayerState
    {
        private float _startTime;

        public PlayerExposedState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        public override void Enter()
        {
            _startTime = Time.time;
            if (!Controller.ApplyKnockback())
            {
                Controller.SetVelocity(Vector2.zero);
            }
        }

        public override void HandleFixedUpdate()
        {
            if (!Controller.ApplyKnockback())
            {
                Controller.SetVelocity(Vector2.zero);
            }

            if (Time.time - _startTime >= Controller.ParryData.ExposedDuration)
            {
                Controller.ReturnToLocomotion();
            }
        }
    }
}

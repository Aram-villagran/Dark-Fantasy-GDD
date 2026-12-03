using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Varen queda expuesto tras fallar un parry: no puede actuar mientras dura.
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
            Controller.SetVelocity(Vector2.zero);
        }

        public override void HandleFixedUpdate()
        {
            Controller.SetVelocity(Vector2.zero);

            if (Time.time - _startTime >= Controller.ParryData.ExposedDuration)
            {
                Controller.ReturnToLocomotion();
            }
        }
    }
}

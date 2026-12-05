using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// March remata a un enemigo vulnerable: bloqueo corto sin movimiento y vuelta a locomoción.
    /// </summary>
    public sealed class PlayerExecuteState : PlayerState
    {
        private float _startTime;

        public PlayerExecuteState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        public override void Enter()
        {
            _startTime = Time.time;
            Controller.SetInvulnerable(false);
            Controller.SetVelocity(Vector2.zero);
        }

        public override void HandleFixedUpdate()
        {
            Controller.SetVelocity(Vector2.zero);

            float duration = Controller.MercyData != null ? Controller.MercyData.ExecuteDuration : 0f;
            if (Time.time - _startTime >= duration)
            {
                Controller.ReturnToLocomotion();
            }
        }
    }
}

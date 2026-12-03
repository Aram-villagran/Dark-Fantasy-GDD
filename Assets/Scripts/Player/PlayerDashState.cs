using UnityEngine;

namespace DarkFantasyGD.Player
{
    public sealed class PlayerDashState : PlayerState
    {
        private float _elapsed;
        private Vector2 _dashDirection;

        public override bool LocksFacing => true;

        public PlayerDashState(PlayerController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            Vector2 input = Controller.MoveInput;
            _dashDirection = input.sqrMagnitude > 0.01f
                ? input.normalized
                : Controller.FacingDirection.normalized;

            if (_dashDirection.sqrMagnitude <= 0.01f)
            {
                _dashDirection = Vector2.down;
            }

            _elapsed = 0f;
            Controller.SetFacingDirection(_dashDirection);
            Controller.SetInvulnerable(true);
            Controller.SetVelocity(_dashDirection * Controller.MovementData.DashSpeed);
        }

        public override void HandleFixedUpdate()
        {
            _elapsed += Time.fixedDeltaTime;

            if (_elapsed >= Controller.MovementData.DashDuration)
            {
                Controller.SetVelocity(Vector2.zero);

                if (Controller.MoveInput.sqrMagnitude > 0.01f)
                {
                    Controller.ChangeState(Controller.MoveState);
                }
                else
                {
                    Controller.ChangeState(Controller.IdleState);
                }

                return;
            }

            Controller.SetVelocity(_dashDirection * Controller.MovementData.DashSpeed);
        }

        public override void Exit()
        {
            Controller.SetInvulnerable(false);
        }
    }
}

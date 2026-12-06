using UnityEngine;

namespace DarkFantasyGD.Player
{
    public sealed class PlayerMoveState : PlayerState
    {
        public PlayerMoveState(PlayerController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            Controller.SetInvulnerable(false);
        }

        public override void HandleFixedUpdate()
        {
            Vector2 input = Controller.MoveInput;

            if (input.sqrMagnitude <= 0.01f)
            {
                Controller.ChangeState(Controller.IdleState);
                return;
            }

            Vector2 targetVelocity = input.normalized * Controller.MovementData.EffectiveMoveSpeed * Controller.ExternalSpeedMultiplier;
            Controller.MoveTowards(targetVelocity, Controller.MovementData.Acceleration);
        }
    }
}

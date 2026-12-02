namespace DarkFantasyGD.Player
{
    public sealed class PlayerIdleState : PlayerState
    {
        public PlayerIdleState(PlayerController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            Controller.SetInvulnerable(false);
        }

        public override void HandleFixedUpdate()
        {
            Controller.Decelerate();

            if (Controller.MoveInput.sqrMagnitude > 0.01f)
            {
                Controller.ChangeState(Controller.MoveState);
            }
        }
    }
}

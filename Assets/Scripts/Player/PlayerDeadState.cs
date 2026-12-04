using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// March ha muerto: velocidad cero y sin input. Es un estado terminal (el reinicio recarga la escena).
    /// </summary>
    public sealed class PlayerDeadState : PlayerState
    {
        public PlayerDeadState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        public override void Enter()
        {
            Controller.SetInvulnerable(false);
            Controller.SetVelocity(Vector2.zero);
        }

        public override void HandleFixedUpdate()
        {
            Controller.SetVelocity(Vector2.zero);
        }
    }
}

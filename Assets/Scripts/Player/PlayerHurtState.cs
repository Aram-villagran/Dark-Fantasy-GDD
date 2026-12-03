using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Varen recibe un golpe normal: knockback durante su duración, sin input, y luego vuelve a locomoción.
    /// </summary>
    public sealed class PlayerHurtState : PlayerState
    {
        public PlayerHurtState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        public override void Enter()
        {
            Controller.SetInvulnerable(false);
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
                Controller.ReturnToLocomotion();
            }
        }
    }
}

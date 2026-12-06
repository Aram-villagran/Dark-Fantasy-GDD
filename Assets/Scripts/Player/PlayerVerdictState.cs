using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// March durante el Veredicto: quieto y sin poder atacar, hacer dash ni parry; solo puede rematar o perdonar.
    /// La duración y la cámara lenta las gestiona <see cref="PlayerController"/>.
    /// </summary>
    public sealed class PlayerVerdictState : PlayerState
    {
        public PlayerVerdictState(PlayerController controller) : base(controller)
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

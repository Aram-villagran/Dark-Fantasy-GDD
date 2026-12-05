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

            // El estilo moral alarga o acorta el dash sin cambiar su velocidad.
            float duration = Controller.MovementData.DashDuration * Controller.Style.DashDurationMultiplier;
            if (_elapsed >= duration)
            {
                Controller.SetVelocity(Vector2.zero);
                Controller.ReturnToLocomotion();
                return;
            }

            // Embestida: al primer contacto golpea una vez y el dash termina pegado al enemigo.
            if (Controller.TryDashRam(_dashDirection))
            {
                Controller.SetVelocity(Vector2.zero);
                Controller.ReturnToLocomotion();
                return;
            }

            Controller.SetVelocity(_dashDirection * Controller.MovementData.DashSpeed);
        }

        public override void Exit()
        {
            Controller.SetInvulnerable(false);
            Controller.GrantExtraInvulnerability(Controller.Style.DashExtraInvulnerability);
        }
    }
}

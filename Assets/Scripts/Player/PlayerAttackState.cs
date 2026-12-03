using UnityEngine;

namespace DarkFantasyGD.Player
{
    public sealed class PlayerAttackState : PlayerState
    {
        private float _elapsed;
        private bool _hitApplied;
        private Vector2 _attackDirection;

        public PlayerAttackState(PlayerController controller) : base(controller)
        {
        }

        public override void Enter()
        {
            _elapsed = 0f;
            _hitApplied = false;
            _attackDirection = Controller.FacingDirection;
            Controller.SetVelocity(Vector2.zero);
        }

        public override void HandleFixedUpdate()
        {
            PlayerAttackData data = Controller.AttackData;
            _elapsed += Time.fixedDeltaTime;
            Controller.SetVelocity(Vector2.zero);

            if (!_hitApplied && _elapsed >= data.HitTime)
            {
                _hitApplied = true;
                int connected = PlayerAttackHitbox.Apply(
                    Controller.Body.position,
                    _attackDirection,
                    data,
                    Controller.transform);
                Controller.ReportAttackHits(connected);
            }

            if (_elapsed >= data.AttackDuration)
            {
                if (Controller.MoveInput.sqrMagnitude > 0.01f)
                {
                    Controller.ChangeState(Controller.MoveState);
                }
                else
                {
                    Controller.ChangeState(Controller.IdleState);
                }
            }
        }
    }
}

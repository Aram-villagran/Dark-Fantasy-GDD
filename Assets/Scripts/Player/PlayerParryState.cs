using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Postura de parry: ventana activa de desvío seguida de recuperación. Sin movimiento.
    /// </summary>
    public sealed class PlayerParryState : PlayerState
    {
        private float _startTime;

        public PlayerParryState(PlayerController controller) : base(controller)
        {
        }

        public override bool LocksFacing => true;

        /// <summary>Segundos desde que empezó el parry.</summary>
        public float TimeSinceStart => Time.time - _startTime;

        public override void Enter()
        {
            _startTime = Time.time;
            Controller.SetVelocity(Vector2.zero);
        }

        public override void HandleFixedUpdate()
        {
            Controller.SetVelocity(Vector2.zero);

            if (TimeSinceStart >= Controller.ParryData.TotalParryDuration)
            {
                Controller.ReturnToLocomotion();
            }
        }
    }
}

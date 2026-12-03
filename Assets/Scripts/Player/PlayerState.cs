namespace DarkFantasyGD.Player
{
    public abstract class PlayerState
    {
        protected PlayerState(PlayerController controller)
        {
            Controller = controller;
        }

        protected PlayerController Controller { get; }

        /// <summary>Si es true, la dirección de mirada no se actualiza con el input mientras dura el estado.</summary>
        public virtual bool LocksFacing => false;

        public virtual void Enter()
        {
        }

        public virtual void Exit()
        {
        }

        public virtual void HandleUpdate()
        {
        }

        public virtual void HandleFixedUpdate()
        {
        }
    }
}

namespace DarkFantasyGD.Player
{
    public abstract class PlayerState
    {
        protected PlayerState(PlayerController controller)
        {
            Controller = controller;
        }

        protected PlayerController Controller { get; }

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

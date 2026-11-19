using System;

namespace DarkFantasyGD.Player
{
    public sealed class PlayerStateMachine
    {
        public PlayerStateMachine(PlayerController controller)
        {
            Controller = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        public PlayerController Controller { get; }

        public PlayerState CurrentState { get; private set; }

        public void Initialize(PlayerState initialState)
        {
            if (initialState == null)
            {
                throw new ArgumentNullException(nameof(initialState));
            }

            CurrentState = initialState;
            CurrentState.Enter();
        }

        public void ChangeState(PlayerState nextState)
        {
            if (nextState == null)
            {
                throw new ArgumentNullException(nameof(nextState));
            }

            if (nextState == CurrentState)
            {
                return;
            }

            CurrentState?.Exit();
            CurrentState = nextState;
            CurrentState.Enter();
        }

        public void HandleUpdate()
        {
            CurrentState?.HandleUpdate();
        }

        public void HandleFixedUpdate()
        {
            CurrentState?.HandleFixedUpdate();
        }
    }
}

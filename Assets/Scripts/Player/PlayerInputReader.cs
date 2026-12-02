using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkFantasyGD.Player
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputAction _moveAction;
        private InputAction _dashAction;

        public Vector2 MoveInput { get; private set; }

        public event Action OnDashPressed;

        private void Awake()
        {
            CreateActions();
        }

        private void OnEnable()
        {
            if (_moveAction == null)
            {
                CreateActions();
            }

            _moveAction.Enable();
            _dashAction.Enable();
        }

        private void OnDisable()
        {
            if (_moveAction != null)
            {
                _moveAction.Disable();
            }

            if (_dashAction != null)
            {
                _dashAction.Disable();
            }

            MoveInput = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (_dashAction != null)
            {
                _dashAction.performed -= HandleDashPerformed;
                _dashAction.Dispose();
            }

            _moveAction?.Dispose();
        }

        private void Update()
        {
            RefreshMoveInput();
        }

        private void RefreshMoveInput()
        {
            MoveInput = _moveAction != null && _moveAction.enabled
                ? _moveAction.ReadValue<Vector2>()
                : Vector2.zero;
        }

        private void CreateActions()
        {
            if (_moveAction != null)
            {
                return;
            }

            _moveAction = new InputAction(
                name: "Move",
                type: InputActionType.Value,
                expectedControlType: "Vector2");

            AddComposite(_moveAction, "<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d");
            AddComposite(
                _moveAction,
                "<Keyboard>/upArrow",
                "<Keyboard>/downArrow",
                "<Keyboard>/leftArrow",
                "<Keyboard>/rightArrow");

            _dashAction = new InputAction(name: "Dash", type: InputActionType.Button);
            _dashAction.AddBinding("<Keyboard>/space");
            _dashAction.AddBinding("<Keyboard>/leftShift");
            _dashAction.performed += HandleDashPerformed;
        }

        private static void AddComposite(InputAction action, string up, string down, string left, string right)
        {
            action.AddCompositeBinding("2DVector")
                .With("Up", up)
                .With("Down", down)
                .With("Left", left)
                .With("Right", right);
        }

        private void HandleDashPerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                // El callback llega antes de Update: se refresca el movimiento para no usar el frame anterior.
                RefreshMoveInput();
                OnDashPressed?.Invoke();
            }
        }
    }
}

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
        private InputAction _attackAction;
        private InputAction _parryAction;
        private InputAction _radianceAction;
        private InputAction _interactAction;
        private InputAction _verdictExecuteAction;
        private InputAction _verdictSpareAction;

        public Vector2 MoveInput { get; private set; }

        /// <summary>True mientras la tecla de interacción (E) está mantenida (se consulta, no emite eventos).</summary>
        public bool IsInteractHeld => _interactAction != null && _interactAction.enabled && _interactAction.IsPressed();

        /// <summary>True mientras el botón de ataque está mantenido.</summary>
        public bool IsAttackHeld => _attackAction != null && _attackAction.IsPressed();

        public event Action OnDashPressed;
        public event Action OnAttackPressed;
        public event Action OnAttackReleased;
        public event Action OnParryPressed;
        public event Action OnRadiancePressed;
        public event Action OnRadianceReleased;

        /// <summary>Q: rematar. Solo tiene efecto durante el Veredicto (lo decide PlayerController).</summary>
        public event Action OnVerdictExecutePressed;

        /// <summary>R: perdonar. Solo tiene efecto durante el Veredicto (lo decide PlayerController).</summary>
        public event Action OnVerdictSparePressed;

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
            _attackAction.Enable();
            _parryAction.Enable();
            _radianceAction.Enable();
            _interactAction.Enable();
            _verdictExecuteAction.Enable();
            _verdictSpareAction.Enable();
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

            if (_attackAction != null)
            {
                _attackAction.Disable();
            }

            if (_parryAction != null)
            {
                _parryAction.Disable();
            }

            if (_radianceAction != null)
            {
                _radianceAction.Disable();
            }

            if (_interactAction != null)
            {
                _interactAction.Disable();
            }

            _verdictExecuteAction?.Disable();
            _verdictSpareAction?.Disable();

            MoveInput = Vector2.zero;
        }

        private void OnDestroy()
        {
            _interactAction?.Dispose();

            if (_verdictExecuteAction != null)
            {
                _verdictExecuteAction.performed -= HandleVerdictExecutePerformed;
                _verdictExecuteAction.Dispose();
            }

            if (_verdictSpareAction != null)
            {
                _verdictSpareAction.performed -= HandleVerdictSparePerformed;
                _verdictSpareAction.Dispose();
            }

            if (_dashAction != null)
            {
                _dashAction.performed -= HandleDashPerformed;
                _dashAction.Dispose();
            }

            if (_attackAction != null)
            {
                _attackAction.performed -= HandleAttackPerformed;
                _attackAction.canceled -= HandleAttackCanceled;
                _attackAction.Dispose();
            }

            if (_parryAction != null)
            {
                _parryAction.performed -= HandleParryPerformed;
                _parryAction.Dispose();
            }

            if (_radianceAction != null)
            {
                _radianceAction.performed -= HandleRadiancePerformed;
                _radianceAction.canceled -= HandleRadianceCanceled;
                _radianceAction.Dispose();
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

            _attackAction = new InputAction(name: "Attack", type: InputActionType.Button);
            _attackAction.AddBinding("<Mouse>/leftButton");
            _attackAction.performed += HandleAttackPerformed;
            _attackAction.canceled += HandleAttackCanceled;

            _parryAction = new InputAction(name: "Parry", type: InputActionType.Button);
            _parryAction.AddBinding("<Mouse>/rightButton");
            _parryAction.AddBinding("<Keyboard>/f");
            _parryAction.performed += HandleParryPerformed;

            _radianceAction = new InputAction(name: "Radiance", type: InputActionType.Button);
            _radianceAction.AddBinding("<Keyboard>/v");
            _radianceAction.AddBinding("<Mouse>/middleButton");
            _radianceAction.performed += HandleRadiancePerformed;
            _radianceAction.canceled += HandleRadianceCanceled;

            _interactAction = new InputAction(name: "Interact", type: InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");

            // Q y R solo deciden durante el Veredicto; fuera de él PlayerController los ignora.
            _verdictExecuteAction = new InputAction(name: "VerdictExecute", type: InputActionType.Button);
            _verdictExecuteAction.AddBinding("<Keyboard>/q");
            _verdictExecuteAction.performed += HandleVerdictExecutePerformed;

            _verdictSpareAction = new InputAction(name: "VerdictSpare", type: InputActionType.Button);
            _verdictSpareAction.AddBinding("<Keyboard>/r");
            _verdictSpareAction.performed += HandleVerdictSparePerformed;
        }

        private void HandleVerdictExecutePerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                OnVerdictExecutePressed?.Invoke();
            }
        }

        private void HandleVerdictSparePerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                OnVerdictSparePressed?.Invoke();
            }
        }

        private void HandleRadiancePerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                RefreshMoveInput();
                OnRadiancePressed?.Invoke();
            }
        }

        private void HandleRadianceCanceled(InputAction.CallbackContext context)
        {
            OnRadianceReleased?.Invoke();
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

        private void HandleAttackPerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                RefreshMoveInput();
                OnAttackPressed?.Invoke();
            }
        }

        private void HandleAttackCanceled(InputAction.CallbackContext context)
        {
            OnAttackReleased?.Invoke();
        }

        private void HandleParryPerformed(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                RefreshMoveInput();
                OnParryPressed?.Invoke();
            }
        }
    }
}

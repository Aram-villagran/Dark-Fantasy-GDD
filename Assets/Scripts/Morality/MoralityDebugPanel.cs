using DarkFantasyGD.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkFantasyGD.Morality
{
    /// <summary>
    /// SOLO DEPURACIÓN (OnGUI): muestra el estado del medidor moral y permite fijarlo con el teclado.
    /// No es la interfaz final; el medidor moral es oculto para el jugador.
    /// Teclas: 1 a 5 fijan -80, -40, 0, 40, 80; 6 inicia incursión; 7 alterna enemigo común o con peso;
    /// 8 reinicia el enemigo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MoralityDebugPanel : MonoBehaviour
    {
        private static readonly int[] DebugValues = { -80, -40, 0, 40, 80 };

        [SerializeField] private PlayerMorality morality;
        [SerializeField] private TrainingAttacker attacker;
        [SerializeField] private TrainingAttackerData commonData;
        [SerializeField] private TrainingAttackerData weightyData;

        private InputAction[] _actions;
        private GUIStyle _style;

        private void OnEnable()
        {
            _actions = new InputAction[8];
            for (int i = 0; i < _actions.Length; i++)
            {
                int index = i;
                InputAction action = new InputAction("MoralityDebug" + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
                action.performed += context => HandleKey(index);
                action.Enable();
                _actions[i] = action;
            }
        }

        private void OnDisable()
        {
            if (_actions == null)
            {
                return;
            }

            foreach (InputAction action in _actions)
            {
                if (action == null) continue;
                action.Disable();
                action.Dispose();
            }

            _actions = null;
        }

        private void HandleKey(int index)
        {
            if (index < 5)
            {
                if (morality != null) morality.SetValueForDebug(DebugValues[index]);
            }
            else if (index == 5)
            {
                if (morality != null) morality.BeginRaid();
            }
            else if (index == 6)
            {
                if (attacker == null) return;
                bool isWeighty = attacker.Weight == EnemyWeight.Weighty;
                TrainingAttackerData next = isWeighty ? commonData : weightyData;
                if (next != null)
                {
                    attacker.SetDataForTest(next);
                    attacker.ResetForTest();
                }
            }
            else if (attacker != null)
            {
                attacker.ResetForTest();
            }
        }

        private void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 14
                };
                _style.normal.textColor = Color.white;
            }

            string text = "MORALIDAD (depuración)\n";
            if (morality != null && morality.Meter != null)
            {
                text += $"Valor: {morality.Value}\n";
                text += $"Nivel: {(int)morality.Level} {LevelName(morality.Level)}\n";
                text += $"Neto común incursión: {morality.Meter.RaidCommonNet} "
                    + $"(sube {morality.Meter.RemainingCommonBudgetUp} / baja {morality.Meter.RemainingCommonBudgetDown})\n";
            }
            else
            {
                text += "Sin PlayerMorality activo\n";
            }

            text += $"Enemigo: {(attacker != null ? attacker.Weight.ToString() : "-")}\n";
            text += "1-5: valor -80/-40/0/40/80\n6: incursión nueva\n7: común/peso\n8: reiniciar enemigo";

            GUI.Box(new Rect(10f, 10f, 330f, 190f), text, _style);
        }

        private static string LevelName(MoralLevel level)
        {
            switch (level)
            {
                case MoralLevel.DawnVigil: return "Vigilia del Alba";
                case MoralLevel.SereneEmber: return "Rescoldo Sereno";
                case MoralLevel.WarmAsh: return "Ceniza Tibia";
                case MoralLevel.RustedIron: return "Hierro Oxidado";
                default: return "Luz Blanca";
            }
        }
    }
}

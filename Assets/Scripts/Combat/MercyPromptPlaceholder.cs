using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Placeholder: muestra sobre un enemigo con peso vulnerable las acciones de rematar y perdonar.
    /// No es la interfaz final; sin menús ni botones.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MercyPromptPlaceholder : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private TrainingAttacker attacker;

        [Tooltip("Desplazamiento en unidades de mundo sobre el enemigo.")]
        [SerializeField] private Vector2 worldOffset = new Vector2(0f, 1.2f);

        private GUIStyle _style;

        private void OnGUI()
        {
            if (attacker == null || worldCamera == null || !attacker.IsVulnerable || attacker.Weight != EnemyWeight.Weighty)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 28,
                    fontStyle = FontStyle.Bold
                };
                _style.normal.textColor = Color.white;
            }

            Vector3 world = attacker.transform.position + (Vector3)worldOffset;
            Vector3 screen = worldCamera.WorldToScreenPoint(world);
            if (screen.z < 0f)
            {
                return;
            }

            // GUI tiene el origen arriba; la pantalla, abajo.
            float x = screen.x;
            float y = Screen.height - screen.y;

            GUI.Label(new Rect(x - 250f, y - 50f, 500f, 40f), "Mantén ATAQUE: rematar", _style);
            GUI.Label(new Rect(x - 250f, y - 12f, 500f, 40f), "PARRY: perdonar", _style);
        }
    }
}

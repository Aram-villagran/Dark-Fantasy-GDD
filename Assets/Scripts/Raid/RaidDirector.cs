using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using UnityEngine;

namespace DarkFantasyGD.Raid
{
    /// <summary>Arranque de la incursión: reinicia el botín y el presupuesto de comunes. Muestra un contador placeholder.</summary>
    [DisallowMultipleComponent]
    public sealed class RaidDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private PlayerMorality playerMorality;

        private GUIStyle _style;

        private void Start()
        {
            if (session == null)
            {
                Debug.LogError("[RaidDirector] Falta asignar RunSession.", this);
                return;
            }

            session.BeginRaid();

            if (playerMorality != null)
            {
                playerMorality.BeginRaid();
            }
        }

        private void OnGUI()
        {
            if (session == null)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                _style.normal.textColor = Color.white;
            }

            GUI.Label(
                new Rect(12f, Screen.height - 32f, 500f, 24f),
                $"Chatarra de la incursión: {session.RaidScrap} · En el campamento: {session.CampStash}",
                _style);
        }
    }
}

using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Enruta la salida verde del campamento: mientras el Acto I no esté cerrado lleva a la escena de incursión del
    /// acto (Act1Data.RaidSceneName); una vez cerrado vuelve a la de CampLoopData. Usa SceneExit.SetSceneOverride.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act1CampRouter : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act1Data data;
        [SerializeField] private SceneExit exit;

        /// <summary>Escena a la que lleva ahora la salida.</summary>
        public string TargetSceneName => exit != null ? exit.CurrentTargetSceneName : null;

        private void Awake()
        {
            if (session == null || data == null || exit == null)
            {
                Debug.LogError("[Act1CampRouter] Faltan referencias (session, data, exit).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            session.Act1Changed += HandleAct1Changed;
            Apply();
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.Act1Changed -= HandleAct1Changed;
            }
        }

        private void HandleAct1Changed(Act1Step step)
        {
            Apply();
        }

        private void Apply()
        {
            if (session.Act1Step == Act1Step.Closed)
            {
                exit.ClearSceneOverride();
            }
            else
            {
                exit.SetSceneOverride(data.RaidSceneName);
            }
        }
    }
}

using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Enruta la salida verde del campamento durante el Acto II. Convive con Act1CampRouter sin modificarlo:
    /// se suscribe y aplica en Start (el del Acto I lo hace en OnEnable), así siempre corre después y manda
    /// cuando el Acto I está cerrado. Mientras el Acto I no esté cerrado no hace nada.
    /// Acto II: antes de MalenSceneDone lleva a la Grieta; antes de Closed, al Monasterio; cerrado, a CampLoopData.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act2CampRouter : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act2Data data;
        [SerializeField] private SceneExit exit;

        private bool _started;

        /// <summary>Escena a la que lleva ahora la salida.</summary>
        public string TargetSceneName => exit != null ? exit.CurrentTargetSceneName : null;

        private void Awake()
        {
            if (session == null || data == null || exit == null)
            {
                Debug.LogError("[Act2CampRouter] Faltan referencias (session, data, exit).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // Solo se re-suscribe si ya pasó Start; la primera suscripción se hace en Start para el orden determinista.
            if (_started)
            {
                Subscribe();
                Apply();
            }
        }

        private void Start()
        {
            _started = true;
            Subscribe();
            Apply();
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.Act1Changed -= HandleAct1Changed;
                session.Act2Changed -= HandleAct2Changed;
            }
        }

        private void Subscribe()
        {
            // Se resta antes de sumar para no duplicar la suscripción.
            session.Act1Changed -= HandleAct1Changed;
            session.Act2Changed -= HandleAct2Changed;
            session.Act1Changed += HandleAct1Changed;
            session.Act2Changed += HandleAct2Changed;
        }

        private void HandleAct1Changed(Act1Step step)
        {
            Apply();
        }

        private void HandleAct2Changed(Act2Step step)
        {
            Apply();
        }

        private void Apply()
        {
            if (session.Act1Step != Act1Step.Closed)
            {
                // Manda Act1CampRouter.
                return;
            }

            Act2Step step = session.Act2Step;
            if (step < Act2Step.MalenSceneDone)
            {
                exit.SetSceneOverride(data.GrietaSceneName);
            }
            else if (step < Act2Step.Closed)
            {
                exit.SetSceneOverride(data.MonasterySceneName);
            }
            else
            {
                exit.ClearSceneOverride();
            }
        }
    }
}

using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Enruta la salida verde del campamento durante el Acto III. Corre después de Act2CampRouter
    /// (orden de ejecución 100, y ambos se suscriben en Start), así su override gana cuando el Acto II está cerrado.
    /// Acto III: antes de KipDecided al último fuego; antes de TessaSceneDone a Tessa; antes de MalenDecided a la
    /// Bóveda; antes de Closed al epílogo; cerrado limpia el override (la salida vuelve a CampLoopData).
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class Act3CampRouter : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act3Data data;
        [SerializeField] private SceneExit exit;

        private bool _started;

        /// <summary>Escena a la que lleva ahora la salida.</summary>
        public string TargetSceneName => exit != null ? exit.CurrentTargetSceneName : null;

        private void Awake()
        {
            if (session == null || data == null || exit == null)
            {
                Debug.LogError("[Act3CampRouter] Faltan referencias (session, data, exit).", this);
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
                session.Act2Changed -= HandleAct2Changed;
                session.Act3Changed -= HandleAct3Changed;
            }
        }

        private void Subscribe()
        {
            // Se resta antes de sumar para no duplicar la suscripción.
            session.Act2Changed -= HandleAct2Changed;
            session.Act3Changed -= HandleAct3Changed;
            session.Act2Changed += HandleAct2Changed;
            session.Act3Changed += HandleAct3Changed;
        }

        private void HandleAct2Changed(Act2Step step)
        {
            Apply();
        }

        private void HandleAct3Changed(Act3Step step)
        {
            Apply();
        }

        private void Apply()
        {
            if (session.Act2Step != Act2Step.Closed)
            {
                // Manda Act2CampRouter (o Act1CampRouter).
                return;
            }

            Act3Step step = session.Act3Step;
            if (step < Act3Step.KipDecided)
            {
                exit.SetSceneOverride(data.LastFireSceneName);
            }
            else if (step < Act3Step.TessaSceneDone)
            {
                exit.SetSceneOverride(data.TessaSceneName);
            }
            else if (step < Act3Step.MalenDecided)
            {
                exit.SetSceneOverride(data.VaultSceneName);
            }
            else if (step < Act3Step.Closed)
            {
                exit.SetSceneOverride(data.EpilogueSceneName);
            }
            else
            {
                // Closed: se quita el override por si Camp seguía cargado con un paso anterior (p. ej. en las pruebas).
                exit.ClearSceneOverride();
            }
        }
    }
}

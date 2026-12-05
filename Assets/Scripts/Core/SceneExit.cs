using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Salida de escena: al entrar el jugador (se compara su Rigidbody2D serializado, sin buscar por tag o nombre)
    /// carga la escena de destino. Si es la vuelta al campamento, cierra la incursión a salvo.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class SceneExit : MonoBehaviour
    {
        public enum Destination
        {
            Camp,
            Raid
        }

        [SerializeField] private CampLoopData loopData;
        [SerializeField] private Destination destination = Destination.Camp;
        [Tooltip("Rigidbody2D del jugador (se compara con attachedRigidbody del collider que entra).")]
        [SerializeField] private Rigidbody2D playerBody;
        [Tooltip("Opcional: si se asigna, EndRaidAlive al salir hacia el campamento.")]
        [SerializeField] private RunSession session;
        [Tooltip("Opcional: fundido a negro antes de cargar.")]
        [SerializeField] private ScreenFadePlaceholder fade;

        private bool _triggered;
        private string _sceneOverride;

        /// <summary>Escena a la que lleva ahora esta salida (el override si existe; si no, la de CampLoopData).</summary>
        public string CurrentTargetSceneName =>
            !string.IsNullOrEmpty(_sceneOverride) ? _sceneOverride : DefaultSceneName;

        private string DefaultSceneName =>
            loopData == null ? null : (destination == Destination.Camp ? loopData.CampSceneName : loopData.RaidSceneName);

        /// <summary>
        /// Cambia la escena de destino sin tocar el enum (lo usa el módulo Story para enrutar al Acto I).
        /// Una cadena vacía o null quita el override. Si la escena del override no está en Build Settings,
        /// al cargar se usa la de CampLoopData (salvaguarda mientras la escena aún no exista).
        /// </summary>
        public void SetSceneOverride(string sceneName)
        {
            _sceneOverride = string.IsNullOrEmpty(sceneName) ? null : sceneName;
        }

        /// <summary>Quita el override: la salida vuelve a la escena de CampLoopData.</summary>
        public void ClearSceneOverride()
        {
            _sceneOverride = null;
        }

        private void Awake()
        {
            if (loopData == null || playerBody == null)
            {
                Debug.LogError("[SceneExit] Faltan loopData o playerBody.", this);
                enabled = false;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || other.attachedRigidbody != playerBody)
            {
                return;
            }

            _triggered = true;
            StartCoroutine(ExitRoutine());
        }

        private IEnumerator ExitRoutine()
        {
            if (destination == Destination.Camp && session != null)
            {
                session.EndRaidAlive();
            }

            if (fade != null)
            {
                fade.FadeOut(loopData.FadeDuration);
                while (fade.IsFading)
                {
                    yield return null;
                }
            }

            string sceneName = CurrentTargetSceneName;
            if (!string.IsNullOrEmpty(_sceneOverride) && !Application.CanStreamedLevelBeLoaded(_sceneOverride))
            {
                sceneName = DefaultSceneName;
            }

            SceneManager.LoadScene(sceneName);
        }
    }
}

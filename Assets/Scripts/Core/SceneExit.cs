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

            string sceneName = destination == Destination.Camp ? loopData.CampSceneName : loopData.RaidSceneName;
            SceneManager.LoadScene(sceneName);
        }
    }
}

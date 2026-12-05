using UnityEngine;

namespace DarkFantasyGD.CameraRig
{
    /// <summary>Parámetros de la cámara que sigue al protagonista y a su acompañante, con límites suaves.</summary>
    [CreateAssetMenu(fileName = "DefaultCameraFollow", menuName = "DarkFantasyGD/Camera/Camera Follow Data")]
    public sealed class CameraFollowData : ScriptableObject
    {
        [Header("Seguimiento")]
        [Tooltip("Velocidad máxima de la cámara en unidades por segundo (tope del SmoothDamp).")]
        [SerializeField, Min(0.1f)] private float followSpeed = 20f;
        [Tooltip("Tiempo aproximado en segundos que tarda la cámara en alcanzar el foco.")]
        [SerializeField, Min(0f)] private float smoothTime = 0.18f;
        [Tooltip("Desplazamiento fijo del foco respecto al objetivo principal.")]
        [SerializeField] private Vector2 offset = Vector2.zero;

        [Header("Acompañante (Kip)")]
        [Tooltip("Cuánto pesa el acompañante al calcular el foco: 0 = solo el principal, 1 = el acompañante.")]
        [SerializeField, Range(0f, 1f)] private float companionWeight = 0.25f;
        [Tooltip("Distancia máxima en unidades que el acompañante puede desplazar el foco.")]
        [SerializeField, Min(0f)] private float maxCompanionInfluence = 2f;

        [Header("Límites")]
        [Tooltip("Distancia en unidades, dentro del límite, donde la cámara empieza a frenar en vez de cortar en seco.")]
        [SerializeField, Min(0f)] private float boundsSoftness = 1.5f;

        public float FollowSpeed => followSpeed;
        public float SmoothTime => smoothTime;
        public Vector2 Offset => offset;
        public float CompanionWeight => companionWeight;
        public float MaxCompanionInfluence => maxCompanionInfluence;
        public float BoundsSoftness => boundsSoftness;
    }
}

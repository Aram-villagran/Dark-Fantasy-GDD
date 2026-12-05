using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Datos de una zona de incursión del Acto II (una instancia por zona: Grieta de Chatarra, Monasterio del Alba Pálida).
    /// </summary>
    [CreateAssetMenu(fileName = "Act2RaidZone", menuName = "DarkFantasyGD/Story/Act 2 Raid Zone")]
    public sealed class Act2RaidZoneData : ScriptableObject
    {
        [Tooltip("Escena a la que lleva la salida una vez decidido el enemigo con peso.")]
        [SerializeField] private string nextSceneName = "Act2_Malen";
        [Tooltip("Paso del Acto II que se marca al decidir en esta zona.")]
        [SerializeField] private Act2Step completesStep = Act2Step.GrietaDecided;
        [Tooltip("Segundos entre vencer al último enemigo común y la aparición del enemigo con peso.")]
        [SerializeField, Min(0f)] private float weightySpawnDelay = 1.5f;
        [Tooltip("Nombre del enemigo con peso, que se muestra un momento al aparecer.")]
        [SerializeField] private string weightyName = "El Chatarrero";
        [SerializeField, Min(0f)] private float weightyNameDuration = 2.5f;
        [SerializeField] private Color zoneLightColor = new Color(0.85f, 0.78f, 0.7f, 1f);
        [SerializeField, Min(0f)] private float zoneLightIntensity = 0.9f;

        public string NextSceneName => nextSceneName;
        public Act2Step CompletesStep => completesStep;
        public float WeightySpawnDelay => weightySpawnDelay;
        public string WeightyName => weightyName;
        public float WeightyNameDuration => weightyNameDuration;
        public Color ZoneLightColor => zoneLightColor;
        public float ZoneLightIntensity => zoneLightIntensity;
    }
}

using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>Placeholder visual del Resplandor: un anillo blanco pálido del radio del pulso.</summary>
    [DisallowMultipleComponent]
    public sealed class RadianceBurstPlaceholder : MonoBehaviour
    {
        private const int Segments = 48;

        [SerializeField] private LineRenderer ring;
        [SerializeField] private PlayerController player;
        [SerializeField] private Color ringColor = new Color(0.95f, 0.95f, 1f, 0.9f);

        private readonly Vector3[] _points = new Vector3[Segments];
        private float _remaining;

        private void OnEnable()
        {
            if (player != null)
            {
                player.RadianceUsed += HandleRadianceUsed;
            }

            if (ring != null)
            {
                ring.enabled = false;
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.RadianceUsed -= HandleRadianceUsed;
            }

            if (ring != null)
            {
                ring.enabled = false;
            }
        }

        private void Update()
        {
            if (_remaining <= 0f || ring == null)
            {
                return;
            }

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                ring.enabled = false;
            }
        }

        private void HandleRadianceUsed(float damage, float selfDamage, int hits)
        {
            PlayerRadianceData data = player != null ? player.RadianceData : null;
            if (ring == null || data == null)
            {
                return;
            }

            Vector3 center = player.transform.position;
            for (int i = 0; i < Segments; i++)
            {
                float angle = 2f * Mathf.PI * i / Segments;
                _points[i] = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * data.Radius;
            }

            ring.loop = true;
            ring.useWorldSpace = true;
            ring.startColor = ringColor;
            ring.endColor = ringColor;
            ring.positionCount = Segments;
            ring.SetPositions(_points);
            ring.enabled = true;
            _remaining = data.VisualDuration;
        }
    }
}

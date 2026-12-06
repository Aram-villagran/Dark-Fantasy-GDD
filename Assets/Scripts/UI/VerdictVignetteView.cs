using DarkFantasyGD.Combat;
using DarkFantasyGD.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Viñeta azul medianoche con foco lunar que acompaña al Veredicto: aparece con fundido al abrirse (VerdictStarted)
    /// y se va al cerrarse (VerdictEnded). Si March remata (Executed) deja además un destello carmesí que se desvanece.
    /// Todo el movimiento usa tiempo sin escalar porque el Veredicto ocurre en cámara lenta. La textura radial se
    /// genera una sola vez en código; colores, alfas y duraciones salen de <see cref="HudConfig"/>.
    /// </summary>
    public sealed class VerdictVignetteView : MonoBehaviour
    {
        private const int TextureSize = 128;
        private const float VisibleEpsilon = 0.001f;

        [SerializeField] private Image image;

        private HudConfig _config;
        private PlayerController _march;
        private Texture2D _texture;
        private Sprite _sprite;
        private bool _verdictOpen;
        private float _baseAlpha;
        private float _flash;

        /// <summary>Opacidad actual mostrada (incluye el destello).</summary>
        public float CurrentAlpha => image != null && image.enabled ? image.color.a : 0f;

        /// <summary>True mientras el Veredicto está abierto (la viñeta aparece o está completa).</summary>
        public bool IsShowing => _verdictOpen;

        /// <summary>True mientras el destello carmesí del remate no se ha desvanecido.</summary>
        public bool IsFlashing => _flash > 0f;

        /// <summary>Color actual de la viñeta (con su alfa).</summary>
        public Color CurrentColor => image != null ? image.color : Color.clear;

        /// <summary>Vincula la vista con March. Sin configuración, imagen o March la vista queda inerte.</summary>
        public void Bind(HudConfig config, PlayerController march)
        {
            Unsubscribe();
            _config = config;
            _march = march;

            bool valid = _config != null && _config.ShowVerdictVignette && image != null && march != null;
            if (!valid)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            EnsureSprite();
            image.sprite = _sprite;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            image.color = Color.clear;
            image.enabled = false;

            RectTransform rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _verdictOpen = false;
            _baseAlpha = 0f;
            _flash = 0f;
            _march.VerdictStarted += HandleVerdictStarted;
            _march.VerdictEnded += HandleVerdictEnded;
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (_sprite != null)
            {
                Destroy(_sprite);
            }

            if (_texture != null)
            {
                Destroy(_texture);
            }
        }

        private void Unsubscribe()
        {
            if (_march != null)
            {
                _march.VerdictStarted -= HandleVerdictStarted;
                _march.VerdictEnded -= HandleVerdictEnded;
            }
        }

        private void HandleVerdictStarted(TrainingAttacker target)
        {
            _verdictOpen = true;
            _flash = 0f;
        }

        private void HandleVerdictEnded(TrainingAttacker target, VerdictOutcome outcome)
        {
            _verdictOpen = false;
            if (outcome == VerdictOutcome.Executed)
            {
                _flash = 1f;
            }
        }

        private void Update()
        {
            if (_config == null || image == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float duration = _verdictOpen ? _config.VerdictFadeInDuration : _config.VerdictFadeOutDuration;
            float maxAlpha = _config.VerdictMaxAlpha;
            _baseAlpha = Mathf.MoveTowards(_baseAlpha, _verdictOpen ? maxAlpha : 0f, maxAlpha / duration * dt);
            _flash = Mathf.Max(0f, _flash - dt / _config.VerdictFlashDuration);

            float alpha = Mathf.Max(_baseAlpha, _config.VerdictFlashAlpha * _flash);
            Color color = Color.Lerp(_config.VerdictEdgeColor, _config.VerdictFlashColor, _flash);
            color.a = alpha;
            image.color = color;
            image.enabled = alpha > VisibleEpsilon;
        }

        /// <summary>Genera una sola vez la textura radial: centro transparente (foco lunar) y bordes opacos.</summary>
        private void EnsureSprite()
        {
            if (_sprite != null)
            {
                return;
            }

            _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "VerdictVignette",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            float inner = _config.VerdictMoonInnerRadius;
            float falloff = _config.VerdictMoonFalloff;
            Color32[] pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float nx = (x + 0.5f) / TextureSize * 2f - 1f;
                    float ny = (y + 0.5f) / TextureSize * 2f - 1f;
                    // 0 en el centro y 1 en las esquinas.
                    float radius = Mathf.Sqrt(nx * nx + ny * ny) / 1.41421356f;
                    float t = Mathf.Clamp01((radius - inner) / Mathf.Max(0.0001f, 1f - inner));
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Pow(t, falloff) * 255f);
                    pixels[y * TextureSize + x] = new Color32(255, 255, 255, alpha);
                }
            }

            _texture.SetPixels32(pixels);
            _texture.Apply(false, true);
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), 100f);
            _sprite.hideFlags = HideFlags.HideAndDontSave;
        }
    }
}

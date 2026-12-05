using UnityEngine;

namespace DarkFantasyGD.Core
{
    /// <summary>Fundido a negro placeholder dibujado con OnGUI y una textura 1x1 generada en runtime. Usa tiempo sin escalar.</summary>
    [DisallowMultipleComponent]
    public sealed class ScreenFadePlaceholder : MonoBehaviour
    {
        private const int GuiDepth = -1000;

        private Texture2D _texture;
        private float _alpha;
        private float _from;
        private float _target;
        private float _duration;
        private float _elapsed;
        private bool _fading;

        /// <summary>Opacidad actual del negro (0 transparente, 1 opaco).</summary>
        public float Alpha => _alpha;

        public bool IsFading => _fading;

        private void Awake()
        {
            _texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            _texture.SetPixel(0, 0, Color.white);
            _texture.Apply();
        }

        private void OnDestroy()
        {
            if (_texture != null)
            {
                Destroy(_texture);
            }
        }

        /// <summary>Fija la opacidad al instante (cancela cualquier fundido).</summary>
        public void SetAlpha(float alpha)
        {
            _fading = false;
            _alpha = Mathf.Clamp01(alpha);
        }

        /// <summary>Funde a negro.</summary>
        public void FadeOut(float duration) => StartFade(1f, duration);

        /// <summary>Funde desde negro a transparente.</summary>
        public void FadeIn(float duration) => StartFade(0f, duration);

        private void StartFade(float target, float duration)
        {
            _from = _alpha;
            _target = target;
            _duration = Mathf.Max(0f, duration);
            _elapsed = 0f;
            _fading = true;

            if (_duration <= 0f)
            {
                _alpha = target;
                _fading = false;
            }
        }

        private void Update()
        {
            if (!_fading)
            {
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            _alpha = Mathf.Lerp(_from, _target, t);
            if (t >= 1f)
            {
                _alpha = _target;
                _fading = false;
            }
        }

        private void OnGUI()
        {
            if (_alpha <= 0.001f || _texture == null)
            {
                return;
            }

            GUI.depth = GuiDepth;
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, _alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _texture);
            GUI.color = previous;
        }
    }
}

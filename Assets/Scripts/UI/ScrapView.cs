using System.Collections.Generic;
using System.Text;
using DarkFantasyGD.Core;
using DarkFantasyGD.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Totales de chatarra: bolsa de la incursión (solo si hay incursión activa o contenido) y alijo del campamento,
    /// con el desglose por tipo (nombre y color del <see cref="ScrapType"/>). Se actualiza con
    /// <see cref="RunSession.ScrapChanged"/>. Los formatos salen de <see cref="HudConfig"/>.
    /// </summary>
    public sealed class ScrapView : MonoBehaviour
    {
        [SerializeField] private Text label;

        private readonly StringBuilder _builder = new StringBuilder();
        private HudConfig _config;
        private RunSession _session;

        /// <summary>Texto mostrado (con etiquetas de color).</summary>
        public string DisplayedText => label != null ? label.text : string.Empty;

        /// <summary>Vincula la vista con la sesión (null la oculta).</summary>
        public void Bind(HudConfig config, RunSession session)
        {
            Unbind();
            _config = config;
            _session = session;

            if (_config == null || !_config.ShowScrap || _session == null || label == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            HudFont.EnsureFont(label);
            label.fontSize = _config.ScrapFontSize;
            label.color = _config.TextColor;
            label.supportRichText = true;
            label.alignment = TextAnchor.UpperRight;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            HudFont.Place(
                (RectTransform)transform,
                new Vector2(1f, 1f),
                new Vector2(-_config.Margin.x, -_config.Margin.y),
                _config.ScrapPanelSize);

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            _session.ScrapChanged += HandleScrapChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_session != null)
            {
                _session.ScrapChanged -= HandleScrapChanged;
            }

            _session = null;
        }

        private void HandleScrapChanged(int raidTotal, int stashTotal)
        {
            Refresh();
        }

        private void Refresh()
        {
            _builder.Clear();

            if (_session.RaidActive || _session.RaidScrap > 0)
            {
                _builder.AppendFormat(_config.ScrapBagFormat, _session.RaidScrap);
                AppendEntries(_session.RaidScrapEntries);
            }

            if (_builder.Length > 0)
            {
                _builder.Append('\n');
            }

            _builder.AppendFormat(_config.ScrapStashFormat, _session.CampStash);
            AppendEntries(_session.CampStashEntries);

            label.text = _builder.ToString();
        }

        private void AppendEntries(IReadOnlyList<ScrapStack> entries)
        {
            ScrapCatalog catalog = _session.Catalog;
            for (int i = 0; i < entries.Count; i++)
            {
                ScrapStack stack = entries[i];
                if (stack == null || stack.Count <= 0)
                {
                    continue;
                }

                ScrapType type = catalog != null ? catalog.Find(stack.TypeId) : null;
                string name = type != null ? type.DisplayName : stack.TypeId;
                Color color = type != null ? type.Color : _config.TextColor;
                _builder.Append('\n');
                _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color)).Append('>')
                    .AppendFormat(_config.ScrapEntryFormat, name, stack.Count).Append("</color>");
            }
        }
    }
}

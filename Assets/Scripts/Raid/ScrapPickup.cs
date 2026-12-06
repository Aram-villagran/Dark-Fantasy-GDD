using System;
using DarkFantasyGD.Core;
using DarkFantasyGD.Inventory;
using UnityEngine;

namespace DarkFantasyGD.Raid
{
    /// <summary>
    /// Chatarra recogible (lo ganado en la incursión; se suma a la bolsa de la sesión por tipo).
    /// Se recoge cuando entra un collider cuyo padre tiene ScrapCollector, o por llamada directa a TryCollect.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class ScrapPickup : MonoBehaviour
    {
        [SerializeField, Min(1)] private int amount = 1;
        [Tooltip("Opcional: tipo de chatarra. Vacío = tipo por defecto del catálogo de la sesión.")]
        [SerializeField] private ScrapType scrapType;
        [SerializeField] private RunSession session;

        public int Amount => amount;
        public ScrapType ScrapType => scrapType;
        public bool IsAvailable => gameObject.activeSelf && !_collected;
        public Vector2 Position => transform.position;

        /// <summary>Se dispara al recogerla, con la cantidad.</summary>
        public event Action<int> Collected;

        private bool _collected;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsAvailable || other.GetComponentInParent<ScrapCollector>() == null)
            {
                return;
            }

            TryCollect();
        }

        /// <summary>Recoge la chatarra si está disponible. Devuelve false si ya estaba recogida.</summary>
        public bool TryCollect()
        {
            if (!IsAvailable)
            {
                return false;
            }

            _collected = true;
            if (session != null)
            {
                session.AddRaidScrap(scrapType != null ? scrapType.Id : null, amount);
            }

            Collected?.Invoke(amount);
            gameObject.SetActive(false);
            return true;
        }
    }
}

using System;
using UnityEngine;

namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Estado de sesión en runtime (sin guardado permanente): moral, botín de la incursión y rescate pendiente.
    /// Es un ScriptableObject referenciado por [SerializeField] desde las escenas que lo necesitan; todo su
    /// estado es [NonSerialized], así que nunca ensucia el asset.
    /// </summary>
    [CreateAssetMenu(fileName = "RunSession", menuName = "DarkFantasyGD/Core/Run Session")]
    public sealed class RunSession : ScriptableObject
    {
        // ÚNICO estado estático de gameplay permitido. Justificación: un ScriptableObject vive mientras dure
        // el editor (y con "Domain Reload" desactivado también entre Plays), por lo que su estado [NonSerialized]
        // sobreviviría de un Play al siguiente. Este contador sube en cada arranque de Play
        // (SubsystemRegistration) y cada acceso compara su época guardada con la actual: si difiere, reinicia.
        // No guarda datos de juego, solo identifica "qué Play es este".
        private static int s_epoch;

        [NonSerialized] private int _epoch = -1;
        [NonSerialized] private bool _hasMorality;
        [NonSerialized] private int _morality;
        [NonSerialized] private int _raidScrap;
        [NonSerialized] private int _campStash;
        [NonSerialized] private bool _raidActive;
        [NonSerialized] private bool _pendingRescue;
        [NonSerialized] private bool _hasStarted;
        [NonSerialized] private int _lastDeathLoss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void AdvanceEpoch()
        {
            s_epoch++;
        }

        /// <summary>(chatarra de la incursión, chatarra en el campamento).</summary>
        public event Action<int, int> ScrapChanged;

        /// <summary>True si ya se ha entrado en alguna escena durante esta sesión (false = sesión nueva).</summary>
        public bool HasStarted { get { Sync(); return _hasStarted; } }

        public bool RaidActive { get { Sync(); return _raidActive; } }
        public int RaidScrap { get { Sync(); return _raidScrap; } }
        public int CampStash { get { Sync(); return _campStash; } }

        /// <summary>Chatarra perdida en la última muerte (0 si no ha habido).</summary>
        public int LastDeathLoss { get { Sync(); return _lastDeathLoss; } }

        public bool PendingRescue { get { Sync(); return _pendingRescue; } }

        public bool TryGetMorality(out int value)
        {
            Sync();
            value = _morality;
            return _hasMorality;
        }

        public void StoreMorality(int value)
        {
            Sync();
            _morality = value;
            _hasMorality = true;
        }

        /// <summary>Marca la sesión como iniciada (la llaman CampArrival y RaidDirector).</summary>
        public void MarkStarted()
        {
            Sync();
            _hasStarted = true;
        }

        /// <summary>Empieza una incursión: el botín de la incursión vuelve a 0.</summary>
        public void BeginRaid()
        {
            Sync();
            _hasStarted = true;
            _raidActive = true;
            _raidScrap = 0;
            ScrapChanged?.Invoke(_raidScrap, _campStash);
        }

        public void AddRaidScrap(int amount)
        {
            Sync();
            if (amount <= 0) return;
            _raidScrap += amount;
            ScrapChanged?.Invoke(_raidScrap, _campStash);
        }

        /// <summary>Vuelve vivo: todo el botín pasa al campamento. Devuelve lo guardado.</summary>
        public int EndRaidAlive()
        {
            Sync();
            int saved = _raidScrap;
            _campStash += saved;
            _raidScrap = 0;
            _raidActive = false;
            ScrapChanged?.Invoke(_raidScrap, _campStash);
            return saved;
        }

        /// <summary>Muere en la incursión: pierde parte del botín (redondeo hacia arriba), guarda el resto. Devuelve lo perdido.</summary>
        public int EndRaidByDeath(float lossFraction)
        {
            Sync();
            float fraction = Mathf.Clamp01(lossFraction);
            int lost = Mathf.Min(_raidScrap, Mathf.CeilToInt(_raidScrap * fraction));
            _campStash += _raidScrap - lost;
            _raidScrap = 0;
            _raidActive = false;
            _lastDeathLoss = lost;
            ScrapChanged?.Invoke(_raidScrap, _campStash);
            return lost;
        }

        public void MarkPendingRescue()
        {
            Sync();
            _pendingRescue = true;
        }

        /// <summary>Devuelve true una sola vez si había un rescate pendiente.</summary>
        public bool ConsumePendingRescue()
        {
            Sync();
            bool pending = _pendingRescue;
            _pendingRescue = false;
            return pending;
        }

        /// <summary>Reinicia todo el estado (para tests y pruebas manuales).</summary>
        public void ResetForTest()
        {
            ResetState();
            _epoch = s_epoch;
        }

        private void Sync()
        {
            if (_epoch != s_epoch)
            {
                ResetState();
                _epoch = s_epoch;
            }
        }

        private void ResetState()
        {
            _hasMorality = false;
            _morality = 0;
            _raidScrap = 0;
            _campStash = 0;
            _raidActive = false;
            _pendingRescue = false;
            _hasStarted = false;
            _lastDeathLoss = 0;
        }
    }
}

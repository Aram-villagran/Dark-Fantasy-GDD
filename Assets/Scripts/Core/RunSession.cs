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
        [NonSerialized] private Act1Step _act1Step;
        [NonSerialized] private Act2Step _act2Step;
        [NonSerialized] private Act3Step _act3Step;
        [NonSerialized] private KipTruthChoice _kipTruthChoice;
        [NonSerialized] private KipFinalReaction _kipReaction;
        [NonSerialized] private Act3MalenOutcome _malenOutcome;
        [NonSerialized] private int _finalMoralLevel;
        [NonSerialized] private Act1WeightyOutcome _firstWeightyOutcome;
        [NonSerialized] private int _raidsBegun;
        [NonSerialized] private bool _pendingOpeningArrival;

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

        /// <summary>Se emite al avanzar el paso del Acto I o al registrar el resultado con peso (con el paso actual).</summary>
        public event Action<Act1Step> Act1Changed;

        /// <summary>Paso actual del Acto I (solo en memoria).</summary>
        public Act1Step Act1Step { get { Sync(); return _act1Step; } }

        /// <summary>Se emite al avanzar el paso del Acto II (con el paso actual).</summary>
        public event Action<Act2Step> Act2Changed;

        /// <summary>Paso actual del Acto II (solo en memoria).</summary>
        public Act2Step Act2Step { get { Sync(); return _act2Step; } }

        /// <summary>
        /// Avanza el paso del Acto II. Nunca retrocede ni repite: devuelve false si el paso no es posterior al actual.
        /// </summary>
        public bool AdvanceAct2(Act2Step step)
        {
            Sync();
            if ((int)step <= (int)_act2Step)
            {
                return false;
            }

            _act2Step = step;
            Act2Changed?.Invoke(_act2Step);
            return true;
        }

        /// <summary>Se emite al avanzar el paso del Acto III (con el paso actual).</summary>
        public event Action<Act3Step> Act3Changed;

        /// <summary>Paso actual del Acto III (solo en memoria).</summary>
        public Act3Step Act3Step { get { Sync(); return _act3Step; } }

        /// <summary>
        /// Avanza el paso del Acto III. Nunca retrocede ni repite: devuelve false si el paso no es posterior al actual.
        /// </summary>
        public bool AdvanceAct3(Act3Step step)
        {
            Sync();
            if ((int)step <= (int)_act3Step)
            {
                return false;
            }

            _act3Step = step;
            Act3Changed?.Invoke(_act3Step);
            return true;
        }

        /// <summary>Qué hizo March con la verdad ante Kip (None si aún no ha decidido).</summary>
        public KipTruthChoice KipTruthChoice { get { Sync(); return _kipTruthChoice; } }

        /// <summary>Registra la decisión sobre la verdad de Kip. Solo cuenta la primera vez y no admite None.</summary>
        public bool RecordKipTruthChoice(KipTruthChoice choice)
        {
            Sync();
            if (choice == KipTruthChoice.None || _kipTruthChoice != KipTruthChoice.None)
            {
                return false;
            }

            _kipTruthChoice = choice;
            return true;
        }

        /// <summary>Reacción final de Kip (None si aún no se ha registrado).</summary>
        public KipFinalReaction KipReaction { get { Sync(); return _kipReaction; } }

        /// <summary>Registra la reacción final de Kip. Solo cuenta la primera vez y no admite None.</summary>
        public bool RecordKipReaction(KipFinalReaction reaction)
        {
            Sync();
            if (reaction == KipFinalReaction.None || _kipReaction != KipFinalReaction.None)
            {
                return false;
            }

            _kipReaction = reaction;
            return true;
        }

        /// <summary>Desenlace del duelo con Malen (None si aún no ha ocurrido).</summary>
        public Act3MalenOutcome MalenOutcome { get { Sync(); return _malenOutcome; } }

        /// <summary>Nivel moral de March (1..5) al decidir sobre Malen; 0 = sin registrar.</summary>
        public int FinalMoralLevel { get { Sync(); return _finalMoralLevel; } }

        /// <summary>Registra el desenlace de Malen y el nivel moral (acotado a 1..5). Solo cuenta la primera vez y no admite None.</summary>
        public bool RecordMalenOutcome(Act3MalenOutcome outcome, int moralLevel)
        {
            Sync();
            if (outcome == Act3MalenOutcome.None || _malenOutcome != Act3MalenOutcome.None)
            {
                return false;
            }

            _malenOutcome = outcome;
            _finalMoralLevel = Mathf.Clamp(moralLevel, 1, 5);
            return true;
        }

        /// <summary>Resultado de la primera decisión con peso del Acto I (None si aún no ha ocurrido).</summary>
        public Act1WeightyOutcome FirstWeightyOutcome { get { Sync(); return _firstWeightyOutcome; } }

        /// <summary>Número de incursiones empezadas con BeginRaid en esta sesión (la apertura del Acto I no cuenta).</summary>
        public int RaidsBegun { get { Sync(); return _raidsBegun; } }

        /// <summary>True si falta mostrar la llegada a Camp tras la apertura del Acto I.</summary>
        public bool PendingOpeningArrival { get { Sync(); return _pendingOpeningArrival; } }

        /// <summary>
        /// Avanza el paso del Acto I. Nunca retrocede ni repite: devuelve false si el paso no es posterior al actual.
        /// </summary>
        public bool AdvanceAct1(Act1Step step)
        {
            Sync();
            if ((int)step <= (int)_act1Step)
            {
                return false;
            }

            _act1Step = step;
            Act1Changed?.Invoke(_act1Step);
            return true;
        }

        /// <summary>Registra el resultado de la primera decisión con peso. Solo cuenta la primera vez.</summary>
        public bool RecordFirstWeightyOutcome(Act1WeightyOutcome outcome)
        {
            Sync();
            if (outcome == Act1WeightyOutcome.None || _firstWeightyOutcome != Act1WeightyOutcome.None)
            {
                return false;
            }

            _firstWeightyOutcome = outcome;
            Act1Changed?.Invoke(_act1Step);
            return true;
        }

        /// <summary>Marca que la próxima llegada a Camp es la de la apertura del Acto I (March tendido, sin pérdida).</summary>
        public void MarkPendingOpeningArrival()
        {
            Sync();
            _pendingOpeningArrival = true;
        }

        /// <summary>Devuelve true una sola vez si la llegada a Camp es la de la apertura del Acto I.</summary>
        public bool ConsumePendingOpeningArrival()
        {
            Sync();
            bool pending = _pendingOpeningArrival;
            _pendingOpeningArrival = false;
            return pending;
        }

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
            _raidsBegun++;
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
            _act1Step = Act1Step.NotStarted;
            _act2Step = Act2Step.NotStarted;
            _act3Step = Act3Step.NotStarted;
            _kipTruthChoice = KipTruthChoice.None;
            _kipReaction = KipFinalReaction.None;
            _malenOutcome = Act3MalenOutcome.None;
            _finalMoralLevel = 0;
            _firstWeightyOutcome = Act1WeightyOutcome.None;
            _raidsBegun = 0;
            _pendingOpeningArrival = false;
        }
    }
}

using System;
using System.Collections.Generic;
using DarkFantasyGD.Inventory;
using DarkFantasyGD.Save;
using UnityEngine;

namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Estado de la partida en runtime: moral, botín de la incursión, alijo, pasos de actos y decisiones. Se guarda en
    /// disco con <see cref="SaveService"/> tras cada cambio persistente y se carga al primer acceso de cada Play.
    /// Es un ScriptableObject referenciado por [SerializeField] desde las escenas que lo necesitan; todo su
    /// estado es [NonSerialized], así que nunca ensucia el asset (solo se serializan el catálogo y la configuración).
    /// </summary>
    [CreateAssetMenu(fileName = "RunSession", menuName = "DarkFantasyGD/Core/Run Session")]
    public sealed class RunSession : ScriptableObject
    {
        // ÚNICO estado estático de gameplay permitido. Justificación: un ScriptableObject vive mientras dure
        // el editor (y con "Domain Reload" desactivado también entre Plays), por lo que su estado [NonSerialized]
        // sobreviviría de un Play al siguiente. Este contador sube en cada arranque de Play
        // (SubsystemRegistration) y cada acceso compara su época guardada con la actual: si difiere, reinicia
        // y carga del disco. No guarda datos de juego, solo identifica "qué Play es este".
        private static int s_epoch;

        [Header("Guardado e inventario")]
        [SerializeField] private ScrapCatalog catalog;
        [SerializeField] private SaveConfig saveConfig;

        [NonSerialized] private int _epoch = -1;
        [NonSerialized] private bool _hasMorality;
        [NonSerialized] private int _morality;
        [NonSerialized] private readonly ScrapInventory _raidBag = new ScrapInventory();
        [NonSerialized] private readonly ScrapInventory _stash = new ScrapInventory();
        [NonSerialized] private int _weightyExecuted;
        [NonSerialized] private int _weightySpared;
        [NonSerialized] private SaveLoadOutcome _loadOutcome;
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
        [NonSerialized] private bool _progressAssumed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void AdvanceEpoch()
        {
            s_epoch++;
        }

        /// <summary>(chatarra de la incursión, chatarra en el campamento), en totales.</summary>
        public event Action<int, int> ScrapChanged;

        /// <summary>True si ya se ha entrado en alguna escena durante esta sesión (false = sesión nueva).</summary>
        public bool HasStarted { get { Sync(); return _hasStarted; } }

        public bool RaidActive { get { Sync(); return _raidActive; } }
        public int RaidScrap { get { Sync(); return _raidBag.Total; } }
        public int CampStash { get { Sync(); return _stash.Total; } }

        /// <summary>Pilas de la bolsa de la incursión (solo lectura).</summary>
        public IReadOnlyList<ScrapStack> RaidScrapEntries { get { Sync(); return _raidBag.Entries; } }

        /// <summary>Pilas del alijo del campamento (solo lectura).</summary>
        public IReadOnlyList<ScrapStack> CampStashEntries { get { Sync(); return _stash.Entries; } }

        public int RaidScrapOf(string typeId) { Sync(); return _raidBag.Count(typeId); }
        public int CampStashOf(string typeId) { Sync(); return _stash.Count(typeId); }

        public ScrapCatalog Catalog => catalog;
        public SaveConfig SaveConfig => saveConfig;

        /// <summary>
        /// True si en este Play se ha supuesto progreso que no está en la partida (atajos de depuración de los guardias
        /// de entrada). Mientras sea true la sesión no escribe a disco. Se limpia al empezar un Play nuevo.
        /// </summary>
        public bool PersistenceDisabled { get { Sync(); return _progressAssumed; } }

        /// <summary>
        /// Marca el Play actual como "progreso supuesto": desde aquí no se escribe a disco hasta el siguiente Play.
        /// Llamar ANTES de avanzar los pasos supuestos, y solo cuando de verdad se suponen.
        /// </summary>
        public void MarkProgressAssumed()
        {
            Sync();
            _progressAssumed = true;
        }

        /// <summary>Resultado de la carga del guardado en este Play (NotAttempted tras ResetForTest).</summary>
        public SaveLoadOutcome LoadOutcome { get { Sync(); return _loadOutcome; } }

        /// <summary>Decisiones con peso en las que March remató (acumulado de la partida).</summary>
        public int WeightyExecuted { get { Sync(); return _weightyExecuted; } }

        /// <summary>Decisiones con peso en las que March perdonó (acumulado de la partida).</summary>
        public int WeightySpared { get { Sync(); return _weightySpared; } }

        /// <summary>Registra una decisión con peso (rematar o perdonar) y la guarda.</summary>
        public void RecordWeightyDecision(bool spared)
        {
            Sync();
            if (spared) _weightySpared++; else _weightyExecuted++;
            Persist();
        }

        /// <summary>Chatarra perdida en la última muerte (0 si no ha habido).</summary>
        public int LastDeathLoss { get { Sync(); return _lastDeathLoss; } }

        public bool PendingRescue { get { Sync(); return _pendingRescue; } }

        /// <summary>Se emite al avanzar el paso del Acto I o al registrar el resultado con peso (con el paso actual).</summary>
        public event Action<Act1Step> Act1Changed;

        /// <summary>Paso actual del Acto I.</summary>
        public Act1Step Act1Step { get { Sync(); return _act1Step; } }

        /// <summary>Se emite al avanzar el paso del Acto II (con el paso actual).</summary>
        public event Action<Act2Step> Act2Changed;

        /// <summary>Paso actual del Acto II.</summary>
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
            Persist();
            Act2Changed?.Invoke(_act2Step);
            return true;
        }

        /// <summary>Se emite al avanzar el paso del Acto III (con el paso actual).</summary>
        public event Action<Act3Step> Act3Changed;

        /// <summary>Paso actual del Acto III.</summary>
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
            Persist();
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
            Persist();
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
            Persist();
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
            Persist();
            return true;
        }

        /// <summary>Resultado de la primera decisión con peso del Acto I (None si aún no ha ocurrido).</summary>
        public Act1WeightyOutcome FirstWeightyOutcome { get { Sync(); return _firstWeightyOutcome; } }

        /// <summary>Número de incursiones empezadas con BeginRaid (la apertura del Acto I no cuenta).</summary>
        public int RaidsBegun { get { Sync(); return _raidsBegun; } }

        /// <summary>True si falta mostrar la llegada a Camp tras la apertura del Acto I (no se guarda).</summary>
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
            Persist();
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
            Persist();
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
            Persist();
        }

        /// <summary>Marca la sesión como iniciada (la llaman CampArrival y RaidDirector).</summary>
        public void MarkStarted()
        {
            Sync();
            _hasStarted = true;
            Persist();
        }

        /// <summary>Empieza una incursión: el botín de la incursión vuelve a 0.</summary>
        public void BeginRaid()
        {
            Sync();
            _hasStarted = true;
            _raidActive = true;
            _raidsBegun++;
            _raidBag.Clear();
            Persist();
            ScrapChanged?.Invoke(_raidBag.Total, _stash.Total);
        }

        /// <summary>Suma chatarra del tipo por defecto a la bolsa de la incursión.</summary>
        public void AddRaidScrap(int amount)
        {
            AddRaidScrap(null, amount);
        }

        /// <summary>Suma chatarra de un tipo a la bolsa de la incursión (id vacío = tipo por defecto del catálogo).</summary>
        public void AddRaidScrap(string typeId, int amount)
        {
            Sync();
            if (amount <= 0) return;
            if (string.IsNullOrEmpty(typeId))
            {
                typeId = DefaultScrapTypeId();
            }

            _raidBag.Add(typeId, amount);
            Persist();
            ScrapChanged?.Invoke(_raidBag.Total, _stash.Total);
        }

        /// <summary>Vuelve vivo: todo el botín pasa al campamento. Devuelve lo guardado.</summary>
        public int EndRaidAlive()
        {
            Sync();
            int saved = _raidBag.Total;
            _raidBag.MoveAllTo(_stash);
            _raidActive = false;
            Persist();
            ScrapChanged?.Invoke(_raidBag.Total, _stash.Total);
            return saved;
        }

        /// <summary>Muere en la incursión: pierde parte del botín (redondeo hacia arriba), guarda el resto. Devuelve lo perdido.</summary>
        public int EndRaidByDeath(float lossFraction)
        {
            Sync();
            int lost = _raidBag.LoseFraction(lossFraction);
            _raidBag.MoveAllTo(_stash);
            _raidActive = false;
            _lastDeathLoss = lost;
            Persist();
            ScrapChanged?.Invoke(_raidBag.Total, _stash.Total);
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

        /// <summary>Reinicia todo el estado (para tests y pruebas manuales). No carga de disco ni escribe.</summary>
        public void ResetForTest()
        {
            ResetState();
            _epoch = s_epoch;
        }

        /// <summary>Reinicia el estado y vuelve a cargar del guardado (solo pruebas: simula un arranque nuevo).</summary>
        public void ReloadFromDiskForTest()
        {
            ResetState();
            _epoch = s_epoch;
            LoadFromDisk();
        }

        /// <summary>Instantánea del progreso actual para guardar.</summary>
        public SaveData CaptureSnapshot()
        {
            Sync();
            return BuildSnapshot();
        }

        /// <summary>
        /// Fija todo el estado desde una instantánea. Marca la época actual para que Sync no lo borre después. No escribe a disco.
        /// El rescate pendiente y la llegada de apertura pendiente nunca se restauran.
        /// </summary>
        public void ApplySnapshot(SaveData data)
        {
            if (data == null) return;

            _epoch = s_epoch;
            _hasStarted = data.hasStarted;
            _hasMorality = data.hasMorality;
            _morality = data.morality;
            _act1Step = (Act1Step)data.act1Step;
            _act2Step = (Act2Step)data.act2Step;
            _act3Step = (Act3Step)data.act3Step;
            _kipTruthChoice = (KipTruthChoice)data.kipTruthChoice;
            _kipReaction = (KipFinalReaction)data.kipReaction;
            _malenOutcome = (Act3MalenOutcome)data.malenOutcome;
            _finalMoralLevel = data.finalMoralLevel;
            _firstWeightyOutcome = (Act1WeightyOutcome)data.firstWeightyOutcome;
            _raidsBegun = data.raidsBegun;
            _weightyExecuted = data.weightyExecuted;
            _weightySpared = data.weightySpared;
            _raidActive = data.raidActive;
            _raidBag.SetFrom(data.raidScrap);
            _stash.SetFrom(data.campStash);
            _pendingRescue = false;
            _pendingOpeningArrival = false;
            _lastDeathLoss = 0;
        }

        private SaveData BuildSnapshot()
        {
            return new SaveData
            {
                version = saveConfig != null ? saveConfig.Version : 0,
                hasStarted = _hasStarted,
                hasMorality = _hasMorality,
                morality = _morality,
                act1Step = (int)_act1Step,
                act2Step = (int)_act2Step,
                act3Step = (int)_act3Step,
                kipTruthChoice = (int)_kipTruthChoice,
                kipReaction = (int)_kipReaction,
                malenOutcome = (int)_malenOutcome,
                finalMoralLevel = _finalMoralLevel,
                firstWeightyOutcome = (int)_firstWeightyOutcome,
                raidsBegun = _raidsBegun,
                weightyExecuted = _weightyExecuted,
                weightySpared = _weightySpared,
                raidActive = _raidActive,
                raidScrap = _raidBag.ToStacks(),
                campStash = _stash.ToStacks()
            };
        }

        private string DefaultScrapTypeId()
        {
            return catalog != null ? catalog.DefaultTypeId : ScrapCatalog.FallbackDefaultId;
        }

        /// <summary>Autoguardado: escribe tras cada cambio persistente salvo supresión (el archivo es pequeño).</summary>
        private void Persist()
        {
            if (_progressAssumed) return;
            if (SaveService.IsSuppressed(saveConfig)) return;
            SaveService.Save(saveConfig, BuildSnapshot());
        }

        private void LoadFromDisk()
        {
            _loadOutcome = SaveService.TryLoad(saveConfig, out SaveData data);
            if (_loadOutcome != SaveLoadOutcome.Loaded) return;

            ApplySnapshot(data);
            if (_raidActive)
            {
                // Incursión a medias al cerrar el juego: su botín se da por salvado (como si hubiera vuelto con vida).
                _raidBag.MoveAllTo(_stash);
                _raidActive = false;
                Persist();
            }
        }

        // La carga de disco ocurre aquí, en el primer acceso de cada Play (época nueva), tras reiniciar. ApplySnapshot
        // fija _epoch = s_epoch, así que este Sync no vuelve a borrar lo cargado.
        private void Sync()
        {
            if (_epoch != s_epoch)
            {
                ResetState();
                _epoch = s_epoch;
                LoadFromDisk();
            }
        }

        private void ResetState()
        {
            _progressAssumed = false;
            _hasMorality = false;
            _morality = 0;
            _raidBag.Clear();
            _stash.Clear();
            _weightyExecuted = 0;
            _weightySpared = 0;
            _loadOutcome = SaveLoadOutcome.NotAttempted;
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

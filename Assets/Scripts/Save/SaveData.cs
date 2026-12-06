using System;
using System.Collections.Generic;
using DarkFantasyGD.Inventory;

namespace DarkFantasyGD.Save
{
    /// <summary>
    /// Instantánea serializable (JsonUtility) del progreso. Los enums se guardan como int para que el JSON sea estable
    /// aunque se renombren; SaveService valida que estén definidos al cargar.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version;
        public bool hasStarted;
        public bool hasMorality;
        public int morality;
        public int act1Step;
        public int act2Step;
        public int act3Step;
        public int kipTruthChoice;
        public int kipReaction;
        public int malenOutcome;
        public int finalMoralLevel;
        public int firstWeightyOutcome;
        public int raidsBegun;
        public int weightyExecuted;
        public int weightySpared;
        public bool raidActive;
        public List<ScrapStack> raidScrap = new List<ScrapStack>();
        public List<ScrapStack> campStash = new List<ScrapStack>();
    }
}

using System;
using UnityEngine;

namespace DarkFantasyGD.Inventory
{
    /// <summary>Cantidad de un tipo de chatarra. Serializable por JsonUtility.</summary>
    [Serializable]
    public sealed class ScrapStack
    {
        [SerializeField] private string typeId;
        [SerializeField] private int count;

        public ScrapStack(string typeId, int count)
        {
            this.typeId = typeId;
            this.count = count;
        }

        public string TypeId => typeId;
        public int Count => count;

        internal void SetCount(int value)
        {
            count = value;
        }
    }
}

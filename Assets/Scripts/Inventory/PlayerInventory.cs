using System;
using System.Collections.Generic;
using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Inventory
{
    public class PlayerInventory : PersistentSingleton<PlayerInventory>
    {
        public const int MaxSlots = 5;

        public event Action<int> OnInventoryChanged;

        private readonly List<string> _slots = new List<string>();

        public IReadOnlyList<string> Slots => _slots;

        public bool TryAdd(string itemId)
        {
            if (_slots.Count >= MaxSlots || string.IsNullOrEmpty(itemId)) return false;
            _slots.Add(itemId);
            OnInventoryChanged?.Invoke(_slots.Count);
            return true;
        }

        public bool TryRemove(string itemId)
        {
            if (!_slots.Remove(itemId)) return false;
            OnInventoryChanged?.Invoke(_slots.Count);
            return true;
        }

        public void Clear()
        {
            _slots.Clear();
            OnInventoryChanged?.Invoke(0);
        }
    }
}
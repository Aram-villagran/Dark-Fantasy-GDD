using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkFantasyGD.Inventory
{
    /// <summary>
    /// Bolsa de chatarra por tipos (clase C# pura). La usan RunSession para la bolsa de la incursión y el alijo del campamento.
    /// </summary>
    [Serializable]
    public sealed class ScrapInventory
    {
        [SerializeField] private List<ScrapStack> entries = new List<ScrapStack>();

        /// <summary>Pilas actuales (solo lectura; nunca hay pilas a 0).</summary>
        public IReadOnlyList<ScrapStack> Entries => entries;

        public int Total
        {
            get
            {
                int total = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    total += entries[i].Count;
                }

                return total;
            }
        }

        public int Count(string typeId)
        {
            ScrapStack stack = Find(typeId);
            return stack != null ? stack.Count : 0;
        }

        /// <summary>Suma chatarra de un tipo. Ignora ids vacíos y cantidades no positivas.</summary>
        public bool Add(string typeId, int amount)
        {
            if (string.IsNullOrEmpty(typeId) || amount <= 0)
            {
                return false;
            }

            ScrapStack stack = Find(typeId);
            if (stack == null)
            {
                entries.Add(new ScrapStack(typeId, amount));
            }
            else
            {
                stack.SetCount(stack.Count + amount);
            }

            return true;
        }

        /// <summary>Quita chatarra de un tipo; false (sin cambios) si no hay suficiente.</summary>
        public bool TryRemove(string typeId, int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            ScrapStack stack = Find(typeId);
            if (stack == null || stack.Count < amount)
            {
                return false;
            }

            stack.SetCount(stack.Count - amount);
            RemoveEmpty();
            return true;
        }

        public void Clear()
        {
            entries.Clear();
        }

        /// <summary>Pasa todo el contenido a otra bolsa y deja esta vacía.</summary>
        public void MoveAllTo(ScrapInventory other)
        {
            if (other == null || ReferenceEquals(other, this))
            {
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                other.Add(entries[i].TypeId, entries[i].Count);
            }

            entries.Clear();
        }

        /// <summary>
        /// Pierde min(total, CeilToInt(total * fraction)) unidades repartidas entre tipos: parte proporcional (redondeo
        /// hacia abajo) y el resto, de una en una, a los tipos de más cantidad (desempate por orden). Devuelve lo perdido.
        /// </summary>
        public int LoseFraction(float fraction)
        {
            int total = Total;
            int lost = Mathf.Min(total, Mathf.CeilToInt(total * Mathf.Clamp01(fraction)));
            if (lost <= 0)
            {
                return 0;
            }

            int count = entries.Count;
            int[] loss = new int[count];
            int assigned = 0;
            for (int i = 0; i < count; i++)
            {
                loss[i] = (int)((long)entries[i].Count * lost / total);
                assigned += loss[i];
            }

            int remainder = lost - assigned;
            while (remainder > 0)
            {
                // Tipo de más cantidad restante con capacidad; el desempate es el primero por orden.
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    int left = entries[i].Count - loss[i];
                    if (left > 0 && (best < 0 || left > entries[best].Count - loss[best]))
                    {
                        best = i;
                    }
                }

                if (best < 0)
                {
                    break;
                }

                loss[best]++;
                remainder--;
            }

            for (int i = 0; i < count; i++)
            {
                entries[i].SetCount(entries[i].Count - loss[i]);
            }

            RemoveEmpty();
            return lost;
        }

        /// <summary>Copia las pilas (para guardar).</summary>
        public List<ScrapStack> ToStacks()
        {
            List<ScrapStack> copy = new List<ScrapStack>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                copy.Add(new ScrapStack(entries[i].TypeId, entries[i].Count));
            }

            return copy;
        }

        /// <summary>Sustituye el contenido por las pilas dadas (para cargar). Ignora las inválidas.</summary>
        public void SetFrom(IReadOnlyList<ScrapStack> stacks)
        {
            entries.Clear();
            if (stacks == null)
            {
                return;
            }

            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i] != null)
                {
                    Add(stacks[i].TypeId, stacks[i].Count);
                }
            }
        }

        private ScrapStack Find(string typeId)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].TypeId == typeId)
                {
                    return entries[i];
                }
            }

            return null;
        }

        private void RemoveEmpty()
        {
            entries.RemoveAll(stack => stack.Count <= 0);
        }
    }
}

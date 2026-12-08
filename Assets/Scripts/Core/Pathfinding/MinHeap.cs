using System;

namespace Game.Core
{
    /// <summary>
    /// Binární min-halda (klíč float, hodnota int) nad poli. Bez alokací při provozu
    /// a mnohem rychlejší než SortedSet. Duplicity jsou povolené (lazy deletion v A*).
    /// </summary>
    public sealed class MinHeap
    {
        float[] keys;
        int[] items;
        int count;

        public MinHeap(int capacity = 256)
        {
            keys = new float[capacity];
            items = new int[capacity];
        }

        public int Count => count;

        public void Clear() => count = 0;

        public void Push(float key, int item)
        {
            if (count == keys.Length)
            {
                Array.Resize(ref keys, count * 2);
                Array.Resize(ref items, count * 2);
            }

            int i = count++;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (keys[parent] <= key) break;
                keys[i] = keys[parent];
                items[i] = items[parent];
                i = parent;
            }
            keys[i] = key;
            items[i] = item;
        }

        /// <summary>Vyjme položku s nejmenším klíčem.</summary>
        public int Pop()
        {
            int result = items[0];
            count--;
            if (count > 0)
            {
                float lastKey = keys[count];
                int lastItem = items[count];
                int i = 0;
                while (true)
                {
                    int left = 2 * i + 1;
                    if (left >= count) break;
                    int right = left + 1;
                    int child = (right < count && keys[right] < keys[left]) ? right : left;
                    if (keys[child] >= lastKey) break;
                    keys[i] = keys[child];
                    items[i] = items[child];
                    i = child;
                }
                keys[i] = lastKey;
                items[i] = lastItem;
            }
            return result;
        }
    }
}

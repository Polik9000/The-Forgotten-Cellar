using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>
    /// Pořadí zvláštních útoků bosse: zamíchá všechny, které umí, a než některý zopakuje, vystřídá ostatní. Dvakrát po sobě stejný nepřijde.
    /// </summary>
    public sealed class MoveDeck
    {
        private readonly Random rng;
        private readonly List<int> left = new List<int>();
        private int size, last = -1;

        public MoveDeck(Random rng) => this.rng = rng;

        /// <param name="count">Kolik útoků teď umí; když se to změní (druhá fáze), míchá se znovu.</param>
        public int Next(int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (left.Count == 0 || count != size)
            {
                size = count;
                left.Clear();
                for (int i = 0; i < count; i++) left.Insert(rng.Next(left.Count + 1), i);
                if (count > 1 && left[0] == last) { left.RemoveAt(0); left.Add(last); }
            }
            last = left[0];
            left.RemoveAt(0);
            return last;
        }
    }
}

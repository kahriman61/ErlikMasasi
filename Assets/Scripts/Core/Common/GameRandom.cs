using System;

namespace ErlikMasasi.Common
{
    /// <summary>Deterministik rastgele sayı üreteci. Aynı seed = aynı oyun.</summary>
    public sealed class GameRandom
    {
        private Random random;

        public GameRandom(int seed)
        {
            Seed = seed;
            random = new Random(seed);
        }

        public int Seed { get; }

        /// <summary>[minInclusive, maxExclusive)</summary>
        public int Range(int minInclusive, int maxExclusive) => random.Next(minInclusive, maxExclusive);

        public double NextDouble() => random.NextDouble();

        public int RollDie() => random.Next(1, 7);

        /// <summary>Birden çok parçadan (seed, kat, kademe...) kararlı bir alt seed üretir.</summary>
        public static int Combine(params int[] parts)
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (int part in parts)
                {
                    hash = (hash ^ part) * 16777619;
                    hash ^= hash >> 13;
                }
                return hash & 0x7fffffff;
            }
        }
    }
}

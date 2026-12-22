using System;
using System.Security.Cryptography;

namespace SlotMachine.Core
{
    /// <summary>
    /// Randomness abstraction. The outcome of a spin is decided here, before
    /// any animation starts, so the reels can never influence the result.
    /// </summary>
    public interface IRngService
    {
        /// <summary>Returns an unbiased integer in [0, exclusiveMax).</summary>
        int NextInt(int exclusiveMax);
    }

    /// <summary>
    /// Cryptographically secure RNG backed by the operating system
    /// (<see cref="RandomNumberGenerator"/>). Unlike UnityEngine.Random this
    /// is not seedable or predictable, which is what "fair RNG" means for a
    /// slot machine: every spin is independent and cannot be reproduced or
    /// farmed by restarting the game.
    /// </summary>
    public class CryptoRngService : IRngService
    {
        private readonly RandomNumberGenerator _generator = RandomNumberGenerator.Create();
        private readonly byte[] _buffer = new byte[4];

        public int NextInt(int exclusiveMax)
        {
            if (exclusiveMax <= 0) throw new ArgumentOutOfRangeException(nameof(exclusiveMax));

            // Rejection sampling: discard values in the incomplete final block
            // so every result is exactly equally likely (no modulo bias).
            uint range = (uint)exclusiveMax;
            uint limit = uint.MaxValue - (uint.MaxValue % range);
            uint value;
            do
            {
                _generator.GetBytes(_buffer);
                value = BitConverter.ToUInt32(_buffer, 0);
            }
            while (value >= limit);

            return (int)(value % range);
        }
    }

    /// <summary>
    /// Deterministic RNG for unit tests only. Never used in the shipped game.
    /// </summary>
    public class SeededRngService : IRngService
    {
        private readonly Random _random;
        public SeededRngService(int seed) => _random = new Random(seed);
        public int NextInt(int exclusiveMax) => _random.Next(exclusiveMax);
    }
}

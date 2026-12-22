using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>
    /// Session statistics and achievement unlocks. Presentation/bonus
    /// information only: nothing here can change a payout, which keeps the
    /// fairness model (RNG first, animation second) intact.
    /// </summary>
    public class SessionStats
    {
        private readonly HashSet<string> _unlocked = new HashSet<string>();

        public int Spins { get; private set; }
        public int PaidSpins { get; private set; }
        public int FreeSpinsPlayed { get; private set; }
        public int Wagered { get; private set; }
        public int Returned { get; private set; }
        public int Wins { get; private set; }
        public int BiggestWin { get; private set; }
        public int Jackpots { get; private set; }
        public IReadOnlyCollection<string> UnlockedAchievements => _unlocked;

        /// <summary>Observed return-to-player for this session (0..n).</summary>
        public double ObservedRtp => Wagered > 0 ? (double)Returned / Wagered : 0d;

        /// <summary>Records one settled spin; returns newly unlocked ids.</summary>
        public List<string> Record(int bet, bool paid, int payout, WinResult result, int maxBet)
        {
            var newlyUnlocked = new List<string>();
            void Unlock(string id)
            {
                if (_unlocked.Add(id)) newlyUnlocked.Add(id);
            }

            Spins++;
            if (paid) { PaidSpins++; Wagered += bet; }
            else FreeSpinsPlayed++;
            Returned += payout;

            Unlock("first-spin");
            if (result.IsWin) { Wins++; Unlock("first-win"); }
            if (result.IsNearMiss) Unlock("near-miss");
            if (result.FreeSpinsAwarded > 0) Unlock("free-spins");
            if (result.IsJackpot) { Jackpots++; Unlock("jackpot"); }
            if (bet >= maxBet) Unlock("high-roller");
            if (Spins >= 25) Unlock("marathon");
            if (payout > BiggestWin) BiggestWin = payout;
            return newlyUnlocked;
        }

        public void Reset()
        {
            Spins = PaidSpins = FreeSpinsPlayed = Wagered = Returned = 0;
            Wins = BiggestWin = Jackpots = 0;
            _unlocked.Clear();
        }
    }
}

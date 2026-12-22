using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Tests
{
    /// <summary>
    /// EditMode tests for the bonus/mode rules added in v1.1: progressive
    /// jackpot, near-miss/anticipation, bet limits and recovery, autoplay,
    /// turbo and session-stat/achievement accounting. These mirror
    /// Tests/WebGL/slot-logic.test.js so both builds prove the same rules.
    /// </summary>
    public class BonusAndModesTests
    {
        private SymbolDatabase _database;
        private readonly WinEvaluator _evaluator = new WinEvaluator();

        [SetUp]
        public void SetUp()
        {
            _database = SymbolDatabase.CreateDefault(new Dictionary<SymbolId, Sprite>());
        }

        private List<SymbolDefinition> Line(params SymbolId[] ids)
        {
            var line = new List<SymbolDefinition>();
            foreach (SymbolId id in ids) line.Add(_database.Get(id));
            return line;
        }

        [Test]
        public void NearMiss_HasAnticipationButNeverPays()
        {
            WinResult result = _evaluator.Evaluate(Line(SymbolId.Seven, SymbolId.Seven, SymbolId.Cherry));
            Assert.IsTrue(result.HasAnticipation);
            Assert.IsTrue(result.IsNearMiss);
            Assert.IsFalse(result.IsWin);
            Assert.AreEqual(0, PayoutCalculator.CalculatePayout(100, result, jackpotPool: 9999));
        }

        [Test]
        public void ProgressiveJackpot_ContributesAwardsAndReseeds()
        {
            var jackpot = new ProgressiveJackpot(seed: 500, rate: 0.02);
            jackpot.Contribute(100); // +2
            jackpot.Contribute(50);  // +1
            jackpot.Contribute(0);   // free spin: no contribution
            Assert.AreEqual(503, jackpot.DisplayPool);

            WinResult sevens = _evaluator.Evaluate(Line(SymbolId.Seven, SymbolId.Seven, SymbolId.Seven));
            Assert.AreEqual(5503, PayoutCalculator.CalculatePayout(100, sevens, jackpot.DisplayPool));
            Assert.AreEqual(503, jackpot.Award());
            Assert.AreEqual(500, jackpot.DisplayPool);
            Assert.AreEqual(1, jackpot.TimesWon);
        }

        [Test]
        public void BetController_ClampsMaxBetsAndRecoversAffordable()
        {
            var bet = new BetController();
            bet.Decrease();
            Assert.AreEqual(10, bet.CurrentBet);
            Assert.IsTrue(bet.IsMin);
            bet.MaxBet();
            Assert.AreEqual(100, bet.CurrentBet);
            Assert.IsTrue(bet.IsMax);
            bet.Increase();
            Assert.AreEqual(100, bet.CurrentBet);
            Assert.IsTrue(bet.SelectAffordableBet(60));
            Assert.AreEqual(50, bet.CurrentBet);
            Assert.IsFalse(bet.SelectAffordableBet(5));
        }

        [Test]
        public void Autoplay_CountsDownAndTurboScalesDuration()
        {
            var mode = new SpinMode();
            mode.StartAutoplay(3);
            Assert.IsTrue(mode.ConsumeAutoplay());
            Assert.IsTrue(mode.ConsumeAutoplay());
            Assert.IsFalse(mode.ConsumeAutoplay());
            Assert.IsFalse(mode.AutoplayActive);
            mode.Turbo = true;
            Assert.AreEqual(0.9f, mode.Duration(2f), 0.001f);
            mode.Turbo = false;
            Assert.AreEqual(2f, mode.Duration(2f), 0.001f);
        }

        [Test]
        public void SessionStats_TracksRetriggerAndAchievements()
        {
            var stats = new SessionStats();
            WinResult bell = _evaluator.Evaluate(Line(SymbolId.Bell, SymbolId.Bell, SymbolId.Bell));
            List<string> unlocked = stats.Record(bet: 100, paid: true, payout: 2000, bell, maxBet: 100);
            CollectionAssert.Contains(unlocked, "first-win");
            CollectionAssert.Contains(unlocked, "free-spins");
            CollectionAssert.Contains(unlocked, "high-roller");

            // Free spin retriggers the bonus again.
            stats.Record(bet: 100, paid: false, payout: 2000, bell, maxBet: 100);
            Assert.AreEqual(1, stats.FreeSpinsPlayed);
            Assert.AreEqual(100, stats.Wagered);
            Assert.AreEqual(4000, stats.Returned);
            Assert.AreEqual(2000, stats.BiggestWin);
        }

        [Test]
        public void Wallet_CreditIgnoresNonPositiveAmounts()
        {
            var wallet = new Wallet(100);
            wallet.Credit(0);
            wallet.Credit(-50);
            Assert.AreEqual(100, wallet.Balance);
            Assert.IsFalse(wallet.CanAfford(0));
        }
    }
}

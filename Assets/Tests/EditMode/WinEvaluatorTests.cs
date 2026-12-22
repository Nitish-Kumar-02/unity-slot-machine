using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Tests
{
    /// <summary>
    /// EditMode tests for the pure game rules. Run via
    /// Window > General > Test Runner > EditMode > Run All.
    /// Note: core scripts live in the default Assembly-CSharp, which the
    /// test assembly references automatically in a standard Unity project.
    /// </summary>
    public class WinEvaluatorTests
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
        public void ThreeOfAKind_Wins()
        {
            WinResult result = _evaluator.Evaluate(Line(SymbolId.Cherry, SymbolId.Cherry, SymbolId.Cherry));
            Assert.IsTrue(result.IsWin);
            Assert.AreEqual(5, result.Multiplier);
        }

        [Test]
        public void MixedSymbols_DoNotWin()
        {
            WinResult result = _evaluator.Evaluate(Line(SymbolId.Seven, SymbolId.Seven, SymbolId.Bell));
            Assert.IsFalse(result.IsWin);
            Assert.AreEqual(0, PayoutCalculator.CalculatePayout(100, result));
        }

        [Test]
        public void ThreeSevens_IsJackpotWithFreeSpins()
        {
            WinResult result = _evaluator.Evaluate(Line(SymbolId.Seven, SymbolId.Seven, SymbolId.Seven));
            Assert.IsTrue(result.IsJackpot);
            Assert.AreEqual(50, result.Multiplier);
            Assert.AreEqual(5, result.FreeSpinsAwarded);
            Assert.AreEqual(5000, PayoutCalculator.CalculatePayout(100, result));
        }

        [Test]
        public void Wallet_CannotOverdraw()
        {
            var wallet = new Wallet(50);
            Assert.IsFalse(wallet.TryDebit(100));
            Assert.AreEqual(50, wallet.Balance);
            Assert.IsTrue(wallet.TryDebit(50));
            Assert.AreEqual(0, wallet.Balance);
        }

        [Test]
        public void WeightedPicker_RespectsWeights()
        {
            // Statistical sanity check: Cherry (5/14) must land far more
            // often than Seven (2/14) over many seeded picks.
            var picker = new WeightedSymbolPicker(_database, new SeededRngService(42));
            int cherries = 0, sevens = 0;
            for (int i = 0; i < 14000; i++)
            {
                SymbolId picked = picker.Pick().Id;
                if (picked == SymbolId.Cherry) cherries++;
                if (picked == SymbolId.Seven) sevens++;
            }
            Assert.Greater(cherries, sevens * 1.8f);
        }
    }
}

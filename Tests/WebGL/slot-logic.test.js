"use strict";
/* Deterministic tests for the pure game rules. Run: npm test */
const test = require("node:test");
const assert = require("node:assert/strict");
const L = require("../../Build/WebGL/slot-logic.js");

const ids = (...names) => names.map((n) => L.symbolById(n));

test("win rule: only all three same symbol wins", () => {
  assert.equal(L.evaluateSpin(ids("cherry", "cherry", "cherry")).isWin, true);
  assert.equal(L.evaluateSpin(ids("seven", "seven", "bell")).isWin, false);
  assert.equal(L.evaluateSpin(ids("cherry", "bar", "bell")).isWin, false);
});

test("payouts match the paytable", () => {
  const cases = [["cherry", 5, 0], ["bar", 10, 0], ["bell", 20, 5], ["seven", 50, 5]];
  for (const [id, multiplier, freeSpins] of cases) {
    const result = L.evaluateSpin(ids(id, id, id));
    assert.equal(result.multiplier, multiplier);
    assert.equal(result.freeSpins, freeSpins);
    assert.equal(L.calculatePayout(100, result, 0), 100 * multiplier);
  }
});

test("anticipation and near-miss are presentation states, not wins", () => {
  const nearMiss = L.evaluateSpin(ids("seven", "seven", "cherry"));
  assert.equal(nearMiss.anticipation, true);
  assert.equal(nearMiss.isNearMiss, true);
  assert.equal(nearMiss.isWin, false);
  assert.equal(L.calculatePayout(100, nearMiss, 9999), 0);
  assert.equal(L.evaluateSpin(ids("cherry", "bar", "cherry")).anticipation, false);
});

test("weighted picker maps every strip stop to the right symbol", () => {
  // Strip: Cherry x5, BAR x4, Bell x3, Seven x2 (14 stops).
  const expected = ["cherry", "cherry", "cherry", "cherry", "cherry",
    "bar", "bar", "bar", "bar", "bell", "bell", "bell", "seven", "seven"];
  expected.forEach((id, roll) => {
    assert.equal(L.pickSymbol(() => roll).id, id, `roll ${roll}`);
  });
});

test("secureRandomInt rejects values in the incomplete final block", () => {
  const values = [0xffffffff, 0xffffffff, 7]; // first two must be rejected for max=14
  let i = 0;
  const fill = (buffer) => { buffer[0] = values[i++]; };
  assert.equal(L.secureRandomInt(14, fill), 7);
  assert.equal(i, 3);
  assert.throws(() => L.secureRandomInt(0), RangeError);
});

test("wallet cannot overdraw and ignores invalid amounts", () => {
  const wallet = new L.Wallet(50);
  assert.equal(wallet.tryDebit(100), false);
  assert.equal(wallet.balance, 50);
  assert.equal(wallet.tryDebit(0), false);
  assert.equal(wallet.tryDebit(50), true);
  wallet.credit(-10);
  assert.equal(wallet.balance, 0);
  wallet.credit(250);
  assert.equal(wallet.balance, 250);
});

test("bet controller clamps, max-bets and recovers to an affordable bet", () => {
  const bet = new L.BetController();
  bet.decrease(); assert.equal(bet.currentBet, 10); assert.equal(bet.isMin, true);
  assert.equal(bet.maxBet(), 100); assert.equal(bet.isMax, true);
  bet.increase(); assert.equal(bet.currentBet, 100);
  assert.equal(bet.affordableBet(60), 50);
  assert.equal(bet.affordableBet(5), null);
});

test("progressive jackpot: contributions, award, reseed, free spins don't feed it", () => {
  const jackpot = new L.ProgressiveJackpot(500, 0.02);
  jackpot.contribute(100); // +2
  jackpot.contribute(50);  // +1
  jackpot.contribute(0);   // free spin: no contribution
  assert.equal(jackpot.displayPool, 503);
  const result = L.evaluateSpin(ids("seven", "seven", "seven"));
  assert.equal(L.calculatePayout(100, result, jackpot.pool), 5000 + 503);
  assert.equal(jackpot.award(), 503);
  assert.equal(jackpot.displayPool, 500);
  assert.equal(jackpot.timesWon, 1);
});

test("free-spin retrigger accounting in session stats and achievements", () => {
  const stats = new L.SessionStats();
  const bell = L.evaluateSpin(ids("bell", "bell", "bell"));
  const unlocked = stats.record({ bet: 100, paid: true, payout: 2000, evaluation: bell });
  assert.ok(unlocked.includes("first-win"));
  assert.ok(unlocked.includes("free-spins"));
  assert.ok(unlocked.includes("high-roller"));
  // A free spin that retriggers free spins again.
  stats.record({ bet: 100, paid: false, payout: 2000, evaluation: bell });
  assert.equal(stats.freeSpinsPlayed, 1);
  assert.equal(stats.wagered, 100);
  assert.equal(stats.returned, 4000);
  assert.equal(stats.biggestWin, 2000);
});

test("autoplay counts down and turbo scales durations", () => {
  const mode = new L.SpinMode();
  mode.startAutoplay(3);
  assert.equal(mode.consumeAutoplay(), true);
  assert.equal(mode.consumeAutoplay(), true);
  assert.equal(mode.consumeAutoplay(), false);
  assert.equal(mode.autoplayActive, false);
  mode.turbo = true;
  assert.equal(mode.duration(2000), 900);
  mode.turbo = false;
  assert.equal(mode.duration(2000), 2000);
});

test("theoretical maths: hit frequency and RTP are in the documented range", () => {
  const math = L.theoreticalMath();
  assert.ok(Math.abs(math.hitFrequency - 0.0816) < 0.001);
  assert.ok(Math.abs(math.baseRtp - 0.8036) < 0.001);
  assert.ok(Math.abs(math.rtpWithFreeSpins - 0.8583) < 0.001);
  assert.ok(Math.abs(math.rtpWithJackpotApprox - 0.8783) < 0.001);
});

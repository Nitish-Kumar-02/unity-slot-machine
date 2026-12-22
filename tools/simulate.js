"use strict";
/* Monte-Carlo check of hit frequency / RTP. Run: npm run simulate */
const L = require("../Build/WebGL/slot-logic.js");

// Deterministic LCG so the simulation is reproducible in CI/reviews.
let seed = 123456789;
const rng = (max) => { // mulberry32: small, deterministic, well-distributed
  seed = (seed + 0x6d2b79f5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return Math.floor((((t ^ (t >>> 14)) >>> 0) / 4294967296) * max);
};

const PAID_SPINS = 200000;
const BET = 100;
const jackpot = new L.ProgressiveJackpot();
let hits = 0, returned = 0, freeSpinsQueued = 0, freeSpinsPlayed = 0;

function playOne(paid) {
  if (paid) jackpot.contribute(BET);
  const results = [L.pickSymbol(rng), L.pickSymbol(rng), L.pickSymbol(rng)];
  const evaluation = L.evaluateSpin(results);
  let payout = L.calculatePayout(BET, evaluation, jackpot.pool);
  if (evaluation.isJackpot) jackpot.award();
  if (evaluation.isWin) hits += 1;
  returned += payout;
  freeSpinsQueued += evaluation.freeSpins;
  return payout;
}

for (let i = 0; i < PAID_SPINS; i++) {
  playOne(true);
  while (freeSpinsQueued > 0) { freeSpinsQueued -= 1; freeSpinsPlayed += 1; playOne(false); }
}

const theory = L.theoreticalMath();
console.log(`Paid spins:        ${PAID_SPINS} (bet ${BET})`);
console.log(`Free spins played: ${freeSpinsPlayed}`);
console.log(`Hit frequency:     ${(hits / (PAID_SPINS + freeSpinsPlayed) * 100).toFixed(2)}% (theory ${(theory.hitFrequency * 100).toFixed(2)}%)`);
console.log(`Overall RTP:       ${(returned / (PAID_SPINS * BET) * 100).toFixed(2)}% (theory approx ${(theory.rtpWithJackpotApprox * 100).toFixed(2)}% incl. free spins + progressive pool)`);
console.log(`Jackpots won:      ${jackpot.timesWon}, pool now ${jackpot.displayPool}`);

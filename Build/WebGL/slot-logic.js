"use strict";
/*
 * Pure slot-machine rules shared by the playable WebGL build and the Node
 * test-suite. This file has no DOM dependencies: the same maths is mirrored
 * by the Unity C# classes in Assets/Scripts/Core, so a rule change is made
 * in exactly two obvious places and is covered by tests on both sides.
 */
(function (global) {
  const SYMBOLS = Object.freeze([
    { id: "cherry", name: "Cherry", img: "assets/symbol-cherry.png", weight: 5, multiplier: 5, freeSpins: 0 },
    { id: "bar", name: "BAR", img: "assets/symbol-bar.png", weight: 4, multiplier: 10, freeSpins: 0 },
    { id: "bell", name: "Bell", img: "assets/symbol-bell.png", weight: 3, multiplier: 20, freeSpins: 5 },
    { id: "seven", name: "Seven", img: "assets/symbol-seven.png", weight: 2, multiplier: 50, freeSpins: 5 },
  ]);
  const TOTAL_WEIGHT = SYMBOLS.reduce((sum, s) => sum + s.weight, 0); // 14 stops
  const BET_STEPS = Object.freeze([10, 25, 50, 100]);
  const STARTING_BALANCE = 1000;
  const JACKPOT_SEED = 500;
  const JACKPOT_CONTRIBUTION_RATE = 0.02; // 2% of every paid bet feeds the pool

  /** Unbiased integer in [0, max) via rejection sampling (no modulo bias). */
  function secureRandomInt(max, randomValues) {
    if (!Number.isInteger(max) || max <= 0) throw new RangeError("max must be a positive integer");
    const fill = randomValues || ((buffer) => global.crypto.getRandomValues(buffer));
    const limit = Math.floor(0x100000000 / max) * max;
    const buffer = new Uint32Array(1);
    let value;
    do { fill(buffer); value = buffer[0]; } while (value >= limit);
    return value % max;
  }

  /** Weighted pick from the 14-stop virtual reel strip. rng: (max) => int. */
  function pickSymbol(rng) {
    const nextInt = rng || secureRandomInt;
    let roll = nextInt(TOTAL_WEIGHT);
    for (const symbol of SYMBOLS) {
      if (roll < symbol.weight) return symbol;
      roll -= symbol.weight;
    }
    return SYMBOLS[SYMBOLS.length - 1];
  }

  const symbolById = (id) => SYMBOLS.find((s) => s.id === id) || null;

  /**
   * Core rule from the brief: win only when ALL slots show the same symbol.
   * Also reports anticipation (first two match) and near-miss states, which
   * are presentation/bonus information only and never change the payout.
   */
  function evaluateSpin(results) {
    const ids = results.map((s) => (typeof s === "string" ? s : s.id));
    const isWin = ids.length === 3 && ids.every((id) => id === ids[0]);
    const anticipation = ids.length === 3 && ids[0] === ids[1];
    const symbol = isWin ? symbolById(ids[0]) : null;
    return {
      isWin,
      symbol,
      multiplier: symbol ? symbol.multiplier : 0,
      freeSpins: symbol ? symbol.freeSpins : 0,
      isJackpot: Boolean(symbol && symbol.id === "seven"),
      anticipation,
      isNearMiss: anticipation && !isWin,
    };
  }

  function calculatePayout(bet, evaluation, jackpotPool) {
    if (!evaluation.isWin || bet <= 0) return 0;
    const base = bet * evaluation.multiplier;
    return evaluation.isJackpot ? base + Math.floor(jackpotPool || 0) : base;
  }

  /** Progressive jackpot: seeded pool, fed by paid bets, reset after a hit. */
  class ProgressiveJackpot {
    constructor(seed = JACKPOT_SEED, rate = JACKPOT_CONTRIBUTION_RATE) {
      this.seed = seed; this.rate = rate; this.pool = seed; this.timesWon = 0;
    }
    contribute(paidBet) {
      if (paidBet > 0) this.pool += paidBet * this.rate;
      return this.pool;
    }
    get displayPool() { return Math.floor(this.pool); }
    /** Pays the whole pool and reseeds. Returns the integer amount paid. */
    award() {
      const amount = Math.floor(this.pool);
      this.pool = this.seed; this.timesWon += 1;
      return amount;
    }
    reset() { this.pool = this.seed; this.timesWon = 0; }
  }

  class Wallet {
    constructor(balance = STARTING_BALANCE) { this.balance = Math.max(0, balance); }
    canAfford(amount) { return amount > 0 && this.balance >= amount; }
    tryDebit(amount) {
      if (!this.canAfford(amount)) return false;
      this.balance -= amount; return true;
    }
    credit(amount) { if (amount > 0) this.balance += amount; return this.balance; }
    reset(balance = STARTING_BALANCE) { this.balance = Math.max(0, balance); }
  }

  class BetController {
    constructor(steps = BET_STEPS) { this.steps = steps; this.index = 0; }
    get currentBet() { return this.steps[this.index]; }
    get isMin() { return this.index === 0; }
    get isMax() { return this.index === this.steps.length - 1; }
    increase() { this.index = Math.min(this.index + 1, this.steps.length - 1); return this.currentBet; }
    decrease() { this.index = Math.max(this.index - 1, 0); return this.currentBet; }
    maxBet() { this.index = this.steps.length - 1; return this.currentBet; }
    /** Largest step the wallet can afford (insufficient-balance recovery). */
    affordableBet(balance) {
      let best = -1;
      this.steps.forEach((step, i) => { if (step <= balance) best = i; });
      if (best >= 0) this.index = best;
      return best >= 0 ? this.currentBet : null;
    }
  }

  const ACHIEVEMENTS = Object.freeze([
    { id: "first-spin", name: "First Pull", hint: "Spin once" },
    { id: "first-win", name: "Winner", hint: "Land three of a kind" },
    { id: "near-miss", name: "So Close", hint: "First two match, third misses" },
    { id: "free-spins", name: "Bonus Round", hint: "Trigger free spins" },
    { id: "high-roller", name: "High Roller", hint: "Spin at max bet" },
    { id: "marathon", name: "Marathon", hint: "Play 25 spins" },
    { id: "jackpot", name: "Jackpot!", hint: "Land three Sevens" },
  ]);

  /** Session statistics + achievement unlocks (presentation only). */
  class SessionStats {
    constructor() { this.reset(); }
    reset() {
      this.spins = 0; this.paidSpins = 0; this.freeSpinsPlayed = 0;
      this.wagered = 0; this.returned = 0; this.wins = 0;
      this.biggestWin = 0; this.jackpots = 0; this.unlocked = new Set();
    }
    get rtp() { return this.wagered > 0 ? this.returned / this.wagered : 0; }
    /** Records one settled spin; returns newly unlocked achievement ids. */
    record({ bet, paid, payout, evaluation }) {
      const before = new Set(this.unlocked);
      this.spins += 1;
      if (paid) { this.paidSpins += 1; this.wagered += bet; } else this.freeSpinsPlayed += 1;
      this.returned += payout;
      if (evaluation.isWin) { this.wins += 1; this.unlocked.add("first-win"); }
      if (evaluation.isNearMiss) this.unlocked.add("near-miss");
      if (evaluation.freeSpins > 0) this.unlocked.add("free-spins");
      if (evaluation.isJackpot) { this.jackpots += 1; this.unlocked.add("jackpot"); }
      if (bet === BET_STEPS[BET_STEPS.length - 1]) this.unlocked.add("high-roller");
      if (this.spins >= 1) this.unlocked.add("first-spin");
      if (this.spins >= 25) this.unlocked.add("marathon");
      this.biggestWin = Math.max(this.biggestWin, payout);
      return [...this.unlocked].filter((id) => !before.has(id));
    }
  }

  /** Autoplay/turbo state machine, kept pure so it can be unit-tested. */
  class SpinMode {
    constructor() { this.autoplayRemaining = 0; this.turbo = false; }
    startAutoplay(count) { this.autoplayRemaining = count; }
    stopAutoplay() { this.autoplayRemaining = 0; }
    get autoplayActive() { return this.autoplayRemaining > 0; }
    /** Call after a spin settles; true means schedule the next autoplay spin. */
    consumeAutoplay() {
      if (this.autoplayRemaining <= 0) return false;
      this.autoplayRemaining -= 1;
      return this.autoplayRemaining > 0;
    }
    duration(baseMs) { return this.turbo ? Math.round(baseMs * 0.45) : baseMs; }
  }

  /** Exact theoretical maths for the paytable/README (no simulation noise). */
  function theoreticalMath() {
    let hit = 0, baseRtp = 0, freeSpinRate = 0;
    for (const s of SYMBOLS) {
      const p = Math.pow(s.weight / TOTAL_WEIGHT, 3);
      hit += p; baseRtp += p * s.multiplier; freeSpinRate += p * s.freeSpins;
    }
    // Free spins retrigger, so expected free spins per paid spin is a
    // geometric series: f / (1 - f), each worth baseRtp bets on average.
    const expectedFreeSpins = freeSpinRate / (1 - freeSpinRate);
    const withFreeSpins = baseRtp * (1 + expectedFreeSpins);
    return {
      hitFrequency: hit, baseRtp, freeSpinRate, expectedFreeSpins,
      rtpWithFreeSpins: withFreeSpins,
      // The progressive pool returns its 2% contributions to players over
      // time, plus the 500-credit seed each cycle, so long-run RTP is
      // approximately the free-spin RTP plus the contribution rate.
      rtpWithJackpotApprox: withFreeSpins + JACKPOT_CONTRIBUTION_RATE,
    };
  }

  const api = {
    SYMBOLS, TOTAL_WEIGHT, BET_STEPS, STARTING_BALANCE,
    JACKPOT_SEED, JACKPOT_CONTRIBUTION_RATE, ACHIEVEMENTS,
    secureRandomInt, pickSymbol, symbolById, evaluateSpin, calculatePayout,
    ProgressiveJackpot, Wallet, BetController, SessionStats, SpinMode,
    theoreticalMath,
  };
  global.SlotLogic = api;
  if (typeof module !== "undefined" && module.exports) module.exports = api;
})(typeof window !== "undefined" ? window : globalThis);

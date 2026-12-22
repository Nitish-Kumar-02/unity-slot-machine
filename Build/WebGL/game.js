"use strict";
/*
 * Jackpot Slot Machine — playable WebGL build.
 * This mirrors the Unity C# implementation in Assets/Scripts exactly:
 * same symbols, same reel weights, same payouts, same rule
 * (win = all three slots show the same symbol), and the same fairness
 * model — results are drawn from a cryptographically secure RNG BEFORE
 * the reels animate, so animation can never influence the outcome.
 */

// ---------------------------------------------------------------- symbols
const SYMBOLS = [
  { id: "cherry", name: "Cherry", img: "assets/symbol-cherry.png", weight: 5, multiplier: 5,  freeSpins: 0 },
  { id: "bar",    name: "BAR",    img: "assets/symbol-bar.png",    weight: 4, multiplier: 10, freeSpins: 0 },
  { id: "bell",   name: "Bell",   img: "assets/symbol-bell.png",   weight: 3, multiplier: 20, freeSpins: 5 },
  { id: "seven",  name: "Seven",  img: "assets/symbol-seven.png",  weight: 2, multiplier: 50, freeSpins: 5 },
];
const TOTAL_WEIGHT = SYMBOLS.reduce((sum, s) => sum + s.weight, 0); // 14 stops
const BET_STEPS = [10, 25, 50, 100];
const STARTING_BALANCE = 1000;

// ------------------------------------------------------------------- RNG
// Unbiased integer in [0, max) from crypto.getRandomValues, using rejection
// sampling to avoid modulo bias — the JS twin of CryptoRngService.cs.
function secureRandomInt(max) {
  const limit = Math.floor(0x100000000 / max) * max;
  const buffer = new Uint32Array(1);
  let value;
  do {
    crypto.getRandomValues(buffer);
    value = buffer[0];
  } while (value >= limit);
  return value % max;
}

function pickSymbol() {
  let roll = secureRandomInt(TOTAL_WEIGHT);
  for (const symbol of SYMBOLS) {
    if (roll < symbol.weight) return symbol;
    roll -= symbol.weight;
  }
  return SYMBOLS[SYMBOLS.length - 1];
}

// ------------------------------------------------------------- game state
const state = {
  balance: STARTING_BALANCE,
  betIndex: 0,
  lastWin: 0,
  freeSpins: 0,
  spinning: false,
  sound: true,
};
const currentBet = () => BET_STEPS[state.betIndex];

// ------------------------------------------------------------------- DOM
const $ = (id) => document.getElementById(id);
const reels = [$("reel-0"), $("reel-1"), $("reel-2")];

function cell(symbol) {
  const div = document.createElement("div");
  div.className = "reel-cell";
  const img = document.createElement("img");
  img.src = symbol.img;
  img.alt = symbol.name;
  img.draggable = false;
  div.appendChild(img);
  return div;
}

function showSymbol(reelEl, symbol) {
  reelEl.replaceChildren(cell(symbol));
  reelEl.style.transform = "translateY(0)";
  sizeCells(reelEl);
}

function sizeCells(reelEl) {
  const height = reelEl.parentElement.clientHeight;
  reelEl.querySelectorAll(".reel-cell").forEach((c) => { c.style.height = height + "px"; });
}
window.addEventListener("resize", () => reels.forEach(sizeCells));

// -------------------------------------------------------------- reel spin
// Builds a long strip whose LAST cell is the pre-decided result, then slides
// it with an ease-out curve and a small settle bounce — the same technique
// as ReelController.cs (easeOutQuart + sine settle).
function spinReel(reelEl, result, durationMs) {
  return new Promise((resolve) => {
    const fillerCount = Math.round((durationMs / 1000) * 14);
    const fragment = document.createDocumentFragment();
    for (let i = 0; i < fillerCount; i++) fragment.appendChild(cell(pickSymbol()));
    fragment.appendChild(cell(result));
    reelEl.replaceChildren(fragment);
    sizeCells(reelEl);

    const cellHeight = reelEl.parentElement.clientHeight;
    const distance = fillerCount * cellHeight;
    reelEl.classList.add("spinning");

    const animation = reelEl.animate(
      [{ transform: "translateY(0)" }, { transform: `translateY(${-distance}px)` }],
      { duration: durationMs, easing: "cubic-bezier(.12,.75,.08,1)", fill: "forwards" }
    );

    // Remove motion blur shortly before landing so the stop reads clearly.
    setTimeout(() => reelEl.classList.remove("spinning"), Math.max(0, durationMs - 260));

    animation.onfinish = () => {
      // Mechanical settle: overshoot a few px and spring back.
      const settle = reelEl.animate(
        [
          { transform: `translateY(${-distance}px)` },
          { transform: `translateY(${-distance - 10}px)`, offset: 0.45 },
          { transform: `translateY(${-distance}px)` },
        ],
        { duration: 190, easing: "ease-out", fill: "forwards" }
      );
      settle.onfinish = () => { playTone(180, 0.12, 0.5); resolve(); };
    };
  });
}

// ------------------------------------------------------------------ audio
let audioCtx = null;
function playTone(frequency, seconds, volume = 0.35, delay = 0) {
  if (!state.sound) return;
  try {
    audioCtx = audioCtx || new (window.AudioContext || window.webkitAudioContext)();
    const start = audioCtx.currentTime + delay;
    const oscillator = audioCtx.createOscillator();
    const gain = audioCtx.createGain();
    oscillator.frequency.value = frequency;
    oscillator.type = "sine";
    gain.gain.setValueAtTime(volume, start);
    gain.gain.exponentialRampToValueAtTime(0.001, start + seconds);
    oscillator.connect(gain).connect(audioCtx.destination);
    oscillator.start(start);
    oscillator.stop(start + seconds);
  } catch (_) { /* audio is optional decoration */ }
}
function playWinSound(jackpot) {
  const notes = jackpot ? [523, 659, 784, 1047, 1319, 1568] : [523, 659, 784, 1047];
  notes.forEach((note, i) => playTone(note, 0.24, 0.4, i * 0.13));
}

// --------------------------------------------------------------- confetti
function confettiBurst(big) {
  const canvas = $("confetti");
  const ctx = canvas.getContext("2d");
  canvas.width = innerWidth; canvas.height = innerHeight;
  const pieces = Array.from({ length: big ? 220 : 110 }, () => ({
    x: Math.random() * canvas.width,
    y: -20 - Math.random() * canvas.height * 0.35,
    w: 6 + Math.random() * 7, h: 8 + Math.random() * 10,
    vy: 2.4 + Math.random() * 3.4, vx: -1.6 + Math.random() * 3.2,
    rot: Math.random() * Math.PI, vr: -0.12 + Math.random() * 0.24,
    colour: ["#ffd23f", "#ff5d8f", "#6c4dff", "#2ee6a8", "#ffffff"][Math.floor(Math.random() * 5)],
  }));
  const started = performance.now();
  (function frame(now) {
    ctx.clearRect(0, 0, canvas.width, canvas.height);
    for (const p of pieces) {
      p.x += p.vx; p.y += p.vy; p.rot += p.vr;
      ctx.save(); ctx.translate(p.x, p.y); ctx.rotate(p.rot);
      ctx.fillStyle = p.colour; ctx.fillRect(-p.w / 2, -p.h / 2, p.w, p.h);
      ctx.restore();
    }
    if (now - started < 2600) requestAnimationFrame(frame);
    else ctx.clearRect(0, 0, canvas.width, canvas.height);
  })(started);
}

// --------------------------------------------------------------------- UI
function refreshUi() {
  $("balance").textContent = state.balance;
  $("bet").textContent = currentBet();
  $("win").textContent = state.lastWin;
  $("free-spins").hidden = state.freeSpins <= 0;
  $("free-spins-count").textContent = state.freeSpins;
  $("spin").textContent = state.freeSpins > 0 ? "FREE SPIN" : "SPIN";
  const lock = state.spinning;
  $("spin").disabled = lock;
  $("bet-minus").disabled = lock || state.betIndex === 0;
  $("bet-plus").disabled = lock || state.betIndex === BET_STEPS.length - 1;
}
function message(text) { $("message").textContent = text; }

function addHistory(results, bet, payout) {
  const item = document.createElement("li");
  const names = results.map((s) => s.name).join(" · ");
  item.innerHTML = `<span>${names}</span><span class="${payout > 0 ? "won" : ""}">${
    payout > 0 ? "+" + payout : "-" + bet}</span>`;
  const list = $("history");
  list.prepend(item);
  while (list.children.length > 6) list.lastChild.remove();
}

function showPopup(headline, detail) {
  $("popup-headline").textContent = headline;
  $("popup-detail").textContent = detail;
  $("popup").hidden = false;
}
$("popup-close").addEventListener("click", () => { $("popup").hidden = true; });
$("popup").addEventListener("click", (e) => { if (e.target.id === "popup") $("popup").hidden = true; });

// -------------------------------------------------------------- spin flow
async function spin() {
  if (state.spinning) return;
  const bet = currentBet();
  const usingFreeSpin = state.freeSpins > 0;

  if (!usingFreeSpin && state.balance < bet) {
    message("Not enough credits. Lower your bet or reset the game.");
    playTone(140, 0.25, 0.45);
    return;
  }
  if (usingFreeSpin) state.freeSpins -= 1;
  else state.balance -= bet;

  state.spinning = true;
  state.lastWin = 0;
  $("popup").hidden = true;
  message(usingFreeSpin ? "Free spin — good luck!" : "Good luck...");
  playTone(440, 0.15, 0.4);
  refreshUi();

  // Fairness: all three outcomes are drawn NOW, before any reel moves.
  const results = [pickSymbol(), pickSymbol(), pickSymbol()];

  // Staggered stops: left, then middle, then right.
  await Promise.all(reels.map((reelEl, i) => spinReel(reelEl, results[i], 1500 + i * 450)));

  state.spinning = false;
  settle(results, bet, usingFreeSpin);
}

function settle(results, bet, usingFreeSpin) {
  const isWin = results.every((s) => s.id === results[0].id); // all slots same symbol
  let payout = 0;

  if (isWin) {
    const symbol = results[0];
    payout = bet * symbol.multiplier;
    state.balance += payout;
    state.lastWin = payout;
    state.freeSpins += symbol.freeSpins;
    const jackpot = symbol.id === "seven";
    let detail = `Three ${symbol.name}s pay ${symbol.multiplier}× = ${payout} credits.`;
    if (symbol.freeSpins > 0) detail += ` Bonus: +${symbol.freeSpins} free spins!`;
    message(detail);
    showPopup(jackpot ? "🏆 JACKPOT!" : "🎉 YOU WIN!", detail);
    playWinSound(jackpot);
    confettiBurst(jackpot);
  } else {
    message(state.freeSpins > 0
      ? `No win. ${state.freeSpins} free spin(s) left — spin again!`
      : "No win this time. Spin again!");
  }

  addHistory(results, usingFreeSpin ? 0 : bet, payout);
  refreshUi();
}

// ---------------------------------------------------------------- controls
$("spin").addEventListener("click", spin);
$("lever").addEventListener("click", spin);
$("bet-plus").addEventListener("click", () => {
  state.betIndex = Math.min(state.betIndex + 1, BET_STEPS.length - 1);
  playTone(880, 0.06, 0.3); refreshUi();
});
$("bet-minus").addEventListener("click", () => {
  state.betIndex = Math.max(state.betIndex - 1, 0);
  playTone(660, 0.06, 0.3); refreshUi();
});
$("paytable-btn").addEventListener("click", () => { $("paytable").hidden = !$("paytable").hidden; });
$("sound-btn").addEventListener("click", (e) => {
  state.sound = !state.sound;
  e.currentTarget.textContent = state.sound ? "🔊 Sound" : "🔇 Muted";
  e.currentTarget.setAttribute("aria-pressed", String(state.sound));
});
$("reset").addEventListener("click", () => {
  if (state.spinning) return;
  state.balance = STARTING_BALANCE;
  state.freeSpins = 0;
  state.lastWin = 0;
  $("popup").hidden = true;
  message("Balance reset. Good luck!");
  refreshUi();
});
document.addEventListener("keydown", (e) => {
  if (e.code === "Space" || e.code === "Enter") { e.preventDefault(); spin(); }
  if (e.code === "ArrowUp") $("bet-plus").click();
  if (e.code === "ArrowDown") $("bet-minus").click();
});

// -------------------------------------------------------------------- init
showSymbol(reels[0], SYMBOLS[3]); // Seven
showSymbol(reels[1], SYMBOLS[0]); // Cherry
showSymbol(reels[2], SYMBOLS[2]); // Bell
refreshUi();

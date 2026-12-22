"use strict";
/*
 * Jackpot Slot Machine — playable WebGL build (presentation layer).
 * All rules live in slot-logic.js (pure, Node-tested) and are mirrored by
 * the Unity C# classes in Assets/Scripts/Core. Fairness model: results are
 * drawn from a cryptographically secure RNG BEFORE the reels animate, so
 * animation (including anticipation/turbo/autoplay) can never change them.
 */
const L = window.SlotLogic;
const { SYMBOLS } = L;
const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

const wallet = new L.Wallet(L.STARTING_BALANCE);
const betController = new L.BetController();
const jackpot = new L.ProgressiveJackpot();
const stats = new L.SessionStats();
const mode = new L.SpinMode();
const state = { lastWin: 0, freeSpins: 0, spinning: false, sound: true };
const currentBet = () => betController.currentBet;

const $ = (id) => document.getElementById(id);
const reels = [$("reel-0"), $("reel-1"), $("reel-2")];
const reelWindows = reels.map((r) => r.parentElement);
let lastFocused = null;

// ------------------------------------------------------------------- reels
function cell(symbol) {
  const div = document.createElement("div");
  div.className = "reel-cell";
  const img = document.createElement("img");
  img.src = symbol.img; img.alt = symbol.name; img.draggable = false;
  div.appendChild(img);
  return div;
}
function sizeCells(reelEl) {
  const height = reelEl.parentElement.clientHeight;
  reelEl.querySelectorAll(".reel-cell").forEach((c) => { c.style.height = height + "px"; });
}
function showSymbol(reelEl, symbol) {
  reelEl.replaceChildren(cell(symbol));
  reelEl.style.transform = "translateY(0)";
  sizeCells(reelEl);
}
window.addEventListener("resize", () => reels.forEach(sizeCells));

/* Strip whose LAST cell is the pre-decided result; ease-out + settle bounce.
   Anticipation: when the first two results match, reel 3 spins longer and
   glows — pure theatre, the outcome was fixed before any reel moved. */
function spinReel(reelEl, result, durationMs) {
  return new Promise((resolve) => {
    const fillerCount = Math.max(4, Math.round((durationMs / 1000) * 14));
    const fragment = document.createDocumentFragment();
    for (let i = 0; i < fillerCount; i++) fragment.appendChild(cell(L.pickSymbol()));
    fragment.appendChild(cell(result));
    reelEl.replaceChildren(fragment);
    sizeCells(reelEl);
    const distance = fillerCount * reelEl.parentElement.clientHeight;
    reelEl.classList.add("spinning");
    const animation = reelEl.animate(
      [{ transform: "translateY(0)" }, { transform: `translateY(${-distance}px)` }],
      { duration: durationMs, easing: "cubic-bezier(.12,.75,.08,1)", fill: "forwards" });
    setTimeout(() => reelEl.classList.remove("spinning"), Math.max(0, durationMs - 260));
    animation.onfinish = () => {
      if (reducedMotion) { playReelStop(); resolve(); return; }
      const settle = reelEl.animate(
        [{ transform: `translateY(${-distance}px)` },
         { transform: `translateY(${-distance - 10}px)`, offset: 0.45 },
         { transform: `translateY(${-distance}px)` }],
        { duration: 190, easing: "ease-out", fill: "forwards" });
      settle.onfinish = () => { playReelStop(); resolve(); };
    };
  });
}

// ------------------------------------------------------------------- audio
let audioCtx = null;
function tone(frequency, seconds, volume = 0.35, delay = 0, type = "sine") {
  if (!state.sound) return;
  try {
    audioCtx = audioCtx || new (window.AudioContext || window.webkitAudioContext)();
    const start = audioCtx.currentTime + delay;
    const osc = audioCtx.createOscillator();
    const gain = audioCtx.createGain();
    osc.frequency.value = frequency; osc.type = type;
    gain.gain.setValueAtTime(volume, start);
    gain.gain.exponentialRampToValueAtTime(0.001, start + seconds);
    osc.connect(gain).connect(audioCtx.destination);
    osc.start(start); osc.stop(start + seconds);
  } catch (_) { /* audio is optional decoration */ }
}
const playReelStop = () => { tone(180, 0.12, 0.5); tone(90, 0.16, 0.35, 0, "triangle"); };
function playWinSound(jackpotWin) {
  const notes = jackpotWin ? [523, 659, 784, 1047, 1319, 1568, 2093] : [523, 659, 784, 1047];
  notes.forEach((n, i) => { tone(n, 0.24, 0.4, i * 0.13); tone(n * 2, 0.12, 0.12, i * 0.13, "triangle"); });
  // Coin shimmer layer.
  for (let i = 0; i < 8; i++) tone(1800 + Math.random() * 900, 0.07, 0.1, 0.25 + i * 0.07, "square");
}
const playAnticipation = () => { tone(660, 0.18, 0.3); tone(880, 0.22, 0.3, 0.16); tone(1175, 0.3, 0.32, 0.34); };

// ------------------------------------------------------------------ effects
function confettiBurst(big) {
  if (reducedMotion) return;
  const canvas = $("confetti"); const ctx = canvas.getContext("2d");
  canvas.width = innerWidth; canvas.height = innerHeight;
  const pieces = Array.from({ length: big ? 220 : 110 }, () => ({
    x: Math.random() * canvas.width, y: -20 - Math.random() * canvas.height * 0.35,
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
      ctx.fillStyle = p.colour; ctx.fillRect(-p.w / 2, -p.h / 2, p.w, p.h); ctx.restore();
    }
    if (now - started < 2600) requestAnimationFrame(frame);
    else ctx.clearRect(0, 0, canvas.width, canvas.height);
  })(started);
}
function coinBurst(count) {
  if (reducedMotion) return;
  const layer = $("coin-layer");
  const rect = $("machine").getBoundingClientRect();
  for (let i = 0; i < count; i++) {
    const coin = document.createElement("span");
    coin.className = "coin"; coin.textContent = "●";
    coin.style.left = rect.left + rect.width / 2 + "px";
    coin.style.top = rect.top + rect.height * 0.55 + "px";
    coin.style.setProperty("--dx", (Math.random() * 420 - 210) + "px");
    coin.style.setProperty("--dy", (Math.random() * 260 - 60) + "px");
    coin.style.animationDelay = (Math.random() * 0.25) + "s";
    layer.appendChild(coin);
    setTimeout(() => coin.remove(), 1700);
  }
}

// ----------------------------------------------------------------------- UI
function message(text) { $("message").textContent = text; }
function refreshUi() {
  $("balance").textContent = wallet.balance;
  $("bet").textContent = currentBet();
  $("win").textContent = state.lastWin;
  $("jackpot-pool").textContent = jackpot.displayPool.toLocaleString();
  $("free-spins").hidden = state.freeSpins <= 0;
  $("free-spins-count").textContent = state.freeSpins;
  $("spin").textContent = state.freeSpins > 0 ? "FREE SPIN" : "SPIN";
  $("spin").disabled = state.spinning;
  $("bet-minus").disabled = state.spinning || betController.isMin;
  $("bet-plus").disabled = state.spinning || betController.isMax;
  $("max-bet").disabled = state.spinning || betController.isMax;
  $("autoplay").textContent = mode.autoplayActive ? `⏹ Autoplay (${mode.autoplayRemaining})` : "▶ Autoplay";
  $("autoplay").setAttribute("aria-pressed", String(mode.autoplayActive));
  $("turbo").setAttribute("aria-pressed", String(mode.turbo));
  $("turbo").classList.toggle("toggled", mode.turbo);
  $("stat-spins").textContent = stats.spins;
  $("stat-wins").textContent = stats.wins;
  $("stat-biggest").textContent = stats.biggestWin;
  $("stat-rtp").textContent = stats.wagered > 0 ? Math.round(stats.rtp * 100) + "%" : "—";
  $("achievements").innerHTML = L.ACHIEVEMENTS.map((a) => {
    const unlocked = stats.unlocked.has(a.id);
    return `<li class="${unlocked ? "unlocked" : "locked"}" title="${a.hint}">${unlocked ? "🏅" : "🔒"} ${a.name}</li>`;
  }).join("");
}
function addHistory(results, bet, payout) {
  const item = document.createElement("li");
  item.innerHTML = `<span>${results.map((s) => s.name).join(" · ")}</span>` +
    `<span class="${payout > 0 ? "won" : ""}">${payout > 0 ? "+" + payout : "-" + bet}</span>`;
  const list = $("history");
  list.prepend(item);
  while (list.children.length > 6) list.lastChild.remove();
}
function openDialog(id) {
  lastFocused = document.activeElement;
  $(id).hidden = false;
  const focusable = $(id).querySelector("button");
  if (focusable) focusable.focus();
}
function closeDialog(id) {
  $(id).hidden = true;
  if (lastFocused) lastFocused.focus();
}
function showPopup(headline, detail) {
  $("popup-headline").textContent = headline;
  $("popup-detail").textContent = detail;
  openDialog("popup");
}
$("popup-close").addEventListener("click", () => closeDialog("popup"));
$("popup").addEventListener("click", (e) => { if (e.target.id === "popup") closeDialog("popup"); });
$("help-btn").addEventListener("click", () => openDialog("help"));
$("help-close").addEventListener("click", () => closeDialog("help"));
$("help").addEventListener("click", (e) => { if (e.target.id === "help") closeDialog("help"); });

// ---------------------------------------------------------------- spin flow
async function spin() {
  if (state.spinning) return;
  const bet = currentBet();
  const usingFreeSpin = state.freeSpins > 0;
  if (!usingFreeSpin && !wallet.canAfford(bet)) {
    mode.stopAutoplay();
    message("Not enough credits for that bet — lower the bet or top up.");
    $("recovery").hidden = false;
    tone(140, 0.25, 0.45);
    refreshUi();
    return;
  }
  $("recovery").hidden = true;
  if (usingFreeSpin) state.freeSpins -= 1;
  else { wallet.tryDebit(bet); jackpot.contribute(bet); }

  state.spinning = true;
  state.lastWin = 0;
  $("popup").hidden = true;
  $("win-line").hidden = true;
  reelWindows.forEach((w) => w.classList.remove("winner", "anticipation"));
  $("lever").classList.remove("pulled"); void $("lever").offsetWidth;
  $("lever").classList.add("pulled");
  message(usingFreeSpin ? "Free spin — good luck!" : "Good luck...");
  tone(440, 0.15, 0.4); tone(220, 0.2, 0.25, 0, "triangle");
  refreshUi();

  // Fairness: all outcomes drawn NOW, before any reel moves.
  const results = [L.pickSymbol(), L.pickSymbol(), L.pickSymbol()];
  const evaluation = L.evaluateSpin(results);
  const base = reducedMotion ? [350, 500, 650] : [1500, 1950, 2400];
  const durations = base.map((d) => mode.duration(d));
  if (evaluation.anticipation && !reducedMotion) durations[2] += mode.duration(900);

  const spins = reels.map((reelEl, i) => spinReel(reelEl, results[i], durations[i]));
  if (evaluation.anticipation) {
    // After reel 2 lands, spotlight reel 3.
    spins[1].then(() => {
      if (!state.spinning) return;
      reelWindows[2].classList.add("anticipation");
      message(`Two ${results[0].name}s… one more for the win!`);
      playAnticipation();
    });
  }
  await Promise.all(spins);
  reelWindows[2].classList.remove("anticipation");
  state.spinning = false;
  settle(results, evaluation, bet, usingFreeSpin);
}

function settle(results, evaluation, bet, usingFreeSpin) {
  let payout = 0;
  if (evaluation.isWin) {
    const poolBefore = jackpot.displayPool;
    payout = L.calculatePayout(bet, evaluation, jackpot.pool);
    if (evaluation.isJackpot) jackpot.award();
    wallet.credit(payout);
    state.lastWin = payout;
    state.freeSpins += evaluation.freeSpins;
    reelWindows.forEach((w) => w.classList.add("winner"));
    $("win-line").hidden = false;
    let detail = `Three ${evaluation.symbol.name}s pay ${evaluation.multiplier}× = ${bet * evaluation.multiplier} credits.`;
    if (evaluation.isJackpot) detail += ` Plus the progressive jackpot pool of ${poolBefore} credits!`;
    if (evaluation.freeSpins > 0) detail += ` Bonus: +${evaluation.freeSpins} free spins!`;
    message(detail);
    // During autoplay, don't block on the popup; celebrate inline instead.
    if (!mode.autoplayActive) showPopup(evaluation.isJackpot ? "🏆 JACKPOT!" : "🎉 YOU WIN!", detail);
    if (evaluation.isJackpot && !reducedMotion) {
      $("machine").classList.remove("shake"); void $("machine").offsetWidth;
      $("machine").classList.add("shake");
    }
    playWinSound(evaluation.isJackpot);
    confettiBurst(evaluation.isJackpot);
    coinBurst(evaluation.isJackpot ? 42 : 22);
  } else if (evaluation.isNearMiss) {
    message(`So close! Two ${results[0].name}s, but the third reel missed. Spin again!`);
    tone(330, 0.2, 0.35); tone(262, 0.28, 0.35, 0.18);
  } else {
    message(state.freeSpins > 0
      ? `No win. ${state.freeSpins} free spin(s) left — spin again!`
      : "No win this time. Spin again!");
  }

  const unlocked = stats.record({ bet, paid: !usingFreeSpin, payout, evaluation });
  if (unlocked.length > 0) {
    const names = unlocked.map((id) => L.ACHIEVEMENTS.find((a) => a.id === id).name).join(", ");
    setTimeout(() => message(`🏅 Achievement unlocked: ${names}`), 900);
  }
  addHistory(results, usingFreeSpin ? 0 : bet, payout);
  refreshUi();

  if (mode.consumeAutoplay()) {
    refreshUi();
    setTimeout(spin, reducedMotion ? 150 : 650);
  } else if (mode.autoplayRemaining === 0) refreshUi();
}

// ------------------------------------------------------------------ controls
$("spin").addEventListener("click", spin);
$("lever").addEventListener("click", spin);
$("bet-plus").addEventListener("click", () => { betController.increase(); tone(880, 0.06, 0.3); refreshUi(); });
$("bet-minus").addEventListener("click", () => { betController.decrease(); tone(660, 0.06, 0.3); refreshUi(); });
$("max-bet").addEventListener("click", () => { betController.maxBet(); tone(1047, 0.09, 0.35); message("Max bet! Good luck."); refreshUi(); });
$("autoplay").addEventListener("click", () => {
  if (mode.autoplayActive) { mode.stopAutoplay(); message("Autoplay stopped."); refreshUi(); return; }
  mode.startAutoplay(10);
  message("Autoplay: 10 spins. Press again to stop.");
  refreshUi();
  spin();
});
$("turbo").addEventListener("click", () => {
  mode.turbo = !mode.turbo;
  message(mode.turbo ? "Turbo on — faster reels, same odds." : "Turbo off.");
  refreshUi();
});
$("sound-btn").addEventListener("click", (e) => {
  state.sound = !state.sound;
  e.currentTarget.textContent = state.sound ? "🔊 Sound" : "🔇 Muted";
  e.currentTarget.setAttribute("aria-pressed", String(state.sound));
});
$("reset").addEventListener("click", () => {
  if (state.spinning) return;
  mode.stopAutoplay();
  wallet.reset(); jackpot.reset(); stats.reset();
  state.freeSpins = 0; state.lastWin = 0;
  $("popup").hidden = true; $("recovery").hidden = true; $("history").innerHTML = "";
  message("Balance, jackpot pool and stats reset. Good luck!");
  refreshUi();
});
$("recovery-bet").addEventListener("click", () => {
  const affordable = betController.affordableBet(wallet.balance);
  $("recovery").hidden = affordable !== null;
  message(affordable !== null
    ? `Bet lowered to ${affordable} credits. Spin when ready!`
    : "Balance is below the minimum bet — top up to keep playing.");
  refreshUi();
});
$("recovery-topup").addEventListener("click", () => {
  wallet.credit(1000);
  $("recovery").hidden = true;
  message("1,000 credits added. Good luck!");
  refreshUi();
});
document.addEventListener("keydown", (e) => {
  if (e.code === "Escape") { closeDialog("help"); closeDialog("popup"); return; }
  if (!$("help").hidden || !$("popup").hidden) return;
  if (e.code === "Space" || e.code === "Enter") { e.preventDefault(); spin(); }
  if (e.code === "ArrowUp") $("bet-plus").click();
  if (e.code === "ArrowDown") $("bet-minus").click();
  if (e.code === "KeyA") $("autoplay").click();
  if (e.code === "KeyT") $("turbo").click();
});

// ---------------------------------------------------------------------- init
showSymbol(reels[0], SYMBOLS[3]); // Seven
showSymbol(reels[1], SYMBOLS[0]); // Cherry
showSymbol(reels[2], SYMBOLS[2]); // Bell
refreshUi();

/* Loading / asset-error state: preload artwork, then reveal the game.
   If an asset fails, say so plainly instead of showing a broken machine. */
(function preload() {
  const sources = ["assets/bg_gradient.png", "assets/slot-machine-frame.png",
    "assets/popup.png", ...SYMBOLS.map((s) => s.img)];
  let remaining = sources.length, failed = 0;
  const done = () => {
    remaining -= 1;
    if (remaining > 0) return;
    if (failed > 0) {
      $("loading-text").textContent =
        "Some artwork failed to load. Check your connection and refresh — the game logic still works.";
      setTimeout(() => { $("loading").hidden = true; }, 2200);
    } else {
      $("loading").hidden = true;
    }
  };
  sources.forEach((src) => {
    const img = new Image();
    img.onload = done;
    img.onerror = () => { failed += 1; done(); };
    img.src = src;
  });
})();

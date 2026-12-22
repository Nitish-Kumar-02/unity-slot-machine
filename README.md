# 🎰 Jackpot Slot Machine — Unity Assignment

![Unity](https://img.shields.io/badge/Unity-2022.3%20LTS-black?logo=unity)
![WebGL](https://img.shields.io/badge/WebGL-playable-brightgreen)
![Tests](https://img.shields.io/badge/tests-11%20JS%20%2B%20Unity%20EditMode-blue)
![RTP](https://img.shields.io/badge/theoretical%20RTP-%E2%89%8887.8%25-gold)

A complete, playable **3-reel slot machine** built in **Unity (C#)** from the supplied artwork, with a playable WebGL build in [`Build/WebGL`](Build/WebGL).

![Game preview](Docs/preview.png)

**▶ Play it now:** https://nitish-kumar-02.github.io/unity-slot-machine/Build/WebGL/

> The playable build in `Build/WebGL` mirrors the Unity implementation exactly — same symbols, reel weights, payouts, RNG model and animation timing — so it can be reviewed instantly in any browser. The full Unity project in this repo opens in **Unity 2022.3 LTS or newer** and rebuilds to WebGL via the included editor menu (**Slot Machine → Build WebGL**).

---

## 🎮 Game Overview

- **Win rule (as briefed):** you win when **all three slots show the same symbol**.
- Start with **1,000 credits**. Bets: **10 / 25 / 50 / 100** credits.
- Press **SPIN** (or `Space` / `Enter`, or pull the lever). Reels spin with a fast launch and long deceleration, stopping **left → middle → right** with a small mechanical settle bounce.
- Wins show an animated popup, confetti and a sound jingle; balance, bet, last win and recent-spin history are always visible.
- **Bonus features:** three **Bells** or three **Sevens** award **+5 free spins** (free spins can retrigger). Three Sevens is the **jackpot** and also wins the **progressive jackpot pool** (seeded at 500 credits, fed by 2% of every paid bet, reseeded after a hit).
- **Game feel:** anticipation glow + longer third reel when the first two match, near-miss message, win-line highlight, coin burst, confetti, lever pull, jackpot shake and layered procedural sounds (all respect `prefers-reduced-motion` in the WebGL build).
- **Quality of life:** autoplay (10 spins, stops on insufficient balance), turbo, max-bet, insufficient-balance recovery, session stats + achievements, how-to-play/paytable modal, loading/asset-error state.

### Winning combinations & payouts

| Combination | Payout | Bonus | Probability | RTP contribution |
|---|---|---|---|---|
| 🍒 Cherry × 3 | 5× bet | — | 4.56% | 22.8% |
| BAR × 3 | 10× bet | — | 2.33% | 23.3% |
| 🔔 Bell × 3 | 20× bet | +5 free spins | 0.98% | 19.7% |
| 7️⃣ Seven × 3 | 50× bet + progressive pool | +5 free spins 🏆 | 0.29% | 14.6% + pool |

- **Hit frequency:** ≈ 8.16% of spins win something.
- **Theoretical RTP:** ≈ 80.4% base, ≈ 85.8% including retriggerable free spins, ≈ **87.8% including the progressive pool** (its 2% contributions return to players over time, plus the 500-credit seed each cycle) — a normal range for a casual slot game.
- Verified by a reproducible 200,000-paid-spin simulation (`npm run simulate`): **8.10% hits** (theory 8.16%), **88.81% overall RTP** including free spins and the progressive pool (theory ≈87.8%; within statistical noise).

### Fair RNG

Each reel is a **weighted virtual strip of 14 stops**: Cherry ×5, BAR ×4, Bell ×3, Seven ×2.

- Outcomes are drawn from a **cryptographically secure RNG** (`System.Security.Cryptography.RandomNumberGenerator` in Unity, `crypto.getRandomValues` in the WebGL build) using **rejection sampling**, so there is no modulo bias and no seed to predict or farm.
- **All three results are decided before the reels start moving.** The animation is purely presentational and can never influence the outcome — the same separation real slot machines use between RNG and display.

---

## 🚀 How to Run

### Option A — Play the WebGL build (no install)
Open the live link above, or serve the folder locally (browsers block some features from `file://`):

```bash
cd Build/WebGL
python3 -m http.server 8000
# then visit http://localhost:8000
```

### Option B — Open the Unity project
1. Install **Unity 2022.3 LTS** (or newer) with the **WebGL Build Support** module via Unity Hub.
2. Open this repository folder as a project.
3. Open `Assets/Scenes/Main.unity` and press **Play** — the scene builds the full UI at runtime, so there is no manual wiring.
4. To rebuild WebGL: menu **Slot Machine → Build WebGL** (output goes to `Build/WebGL`), or use **File → Build Settings → WebGL → Build** as usual.
5. Run the unit tests: **Window → General → Test Runner → EditMode → Run All**.

### Testing (WebGL rules, no Unity required)
```bash
npm test          # 11 deterministic Node tests for the pure game rules
npm run simulate  # 200,000-spin RTP / hit-frequency check
npm run check     # syntax check + tests
```
The JavaScript tests (`Tests/WebGL/slot-logic.test.js`) and Unity EditMode
tests (`Assets/Tests/EditMode/`) assert the same rules on both sides: win
rule, paytable, near-miss never pays, weighted-strip mapping, rejection
sampling, wallet/bet limits and recovery, progressive jackpot accounting,
free-spin retrigger, autoplay/turbo and theoretical RTP.

### Controls
| Input | Action |
|---|---|
| SPIN button / lever / `Space` / `Enter` | Spin |
| `+` / `−` buttons or `↑` / `↓` | Change bet |
| MAX BET | Jump to 100-credit bet |
| AUTOPLAY / `A` | Run 10 spins (press again to stop) |
| TURBO / `T` | Faster reels, same odds |
| How to play | Rules, paytable & RNG notes (`Esc` closes) |
| RESET | Restore balance, pool and stats |

---

## 🏗️ Architecture & Thought Process

I separated the game into **pure rules** (no Unity dependencies, unit-testable), **presentation** (reel animation, UI) and **orchestration**, following single-responsibility OOP:

```mermaid
flowchart TD
    A[SlotMachineController<br/>orchestrates one spin] --> B[CryptoRngService<br/>secure RNG]
    A --> C[WeightedSymbolPicker<br/>14-stop reel strip]
    A --> D[WinEvaluator<br/>all slots same?]
    A --> E[PayoutCalculator]
    A --> F[Wallet / BetController]
    A --> G[ReelController x3<br/>ease-out strip animation]
    A --> H[UIController / WinPopup]
    A --> I[AudioManager<br/>procedural tones]
    C --> J[SymbolDatabase<br/>weights + payouts]
    D --> J
```

**Key decisions**

1. **Outcome first, animation second.** `SlotMachineController` draws all three symbols up front, then each `ReelController` builds a symbol strip whose *last* cell is the pre-decided result and slides it with an **ease-out-quart** curve plus a sine settle bounce. Staggered durations (1.6s / 2.05s / 2.5s) give the classic left-to-right stop rhythm. This guarantees the displayed result always equals the RNG result.
2. **Data-driven symbols.** `SymbolDefinition`/`SymbolDatabase` (ScriptableObjects) hold artwork, strip weight, payout multiplier and free-spin award, so balancing the game is a data change, not a code change. A code-built default database means the scene works immediately with zero manual asset wiring.
3. **Code-built UI.** `SlotUiBuilder` constructs the canvas from the supplied artwork at runtime (reel windows positioned over the windows painted into the frame PNG, measured from the source image). This removes missing-reference/prefab-GUID fragility for reviewers; `Assets/Prefabs` still contains Reel/Symbol prefabs and an Editor menu can generate the scene.
4. **No external audio files.** `AudioManager` synthesises click/spin/stop/win tones, so the project is self-contained (`Assets/Sounds` is reserved for optional recorded clips).
5. **Tests for the rules that matter.** EditMode tests cover three-of-a-kind wins, mixed-symbol losses, jackpot + free spins, wallet overdraw protection, and a statistical check that the weighted picker respects the strip weights.

### Project structure

```
Assets/
  Scenes/        Main.unity (camera + SlotMachineController)
  Scripts/
    Core/        SymbolId, SymbolDefinition, SymbolDatabase, RngService,
                 WeightedSymbolPicker, WinEvaluator, PayoutCalculator,
                 Wallet, BetController, ProgressiveJackpot, SessionStats,
                 SpinMode                     (pure, testable rules)
    Game/        SlotMachineController, ReelController, SymbolView, SlotUiBuilder
    UI/          UIController, WinPopupController
    Audio/       AudioManager (procedural SFX)
    Editor/      SlotSceneBuilder (Build Scene / Build WebGL menus)
  Prefabs/       Reel.prefab, Symbol.prefab
  Animations/    ReelSpin.anim reference curve + notes (motion is code-driven)
  Symbols/       supplied symbol artwork (Seven, Cherry, Bell, BAR)
  UI/            supplied frame, background, popup, buttons, lever artwork
  Resources/     runtime-loaded copies of artwork (Editor + WebGL safe)
  Sounds/        reserved for optional recorded clips
  Tests/         EditMode unit tests
Build/WebGL/     playable WebGL build (index.html, style.css, game.js,
                 slot-logic.js pure rules, assets)
Tests/WebGL/     deterministic Node tests for the shared rules
tools/           Monte-Carlo RTP simulation
Docs/            preview image + supplied design-reference GIF
ProjectSettings/ Unity 2022.3 LTS project settings
Packages/        manifest.json (UGUI + Test Framework)
```

---

## ✨ Bonus Features Implemented

- 🎁 **Free spins** bonus (Bell/Seven three-of-a-kind, retriggerable)
- 🏆 **Progressive jackpot** pool with live meter, coin burst, confetti, shake and longer jingle for three Sevens
- 🎯 **Anticipation & near-miss** presentation when the first two reels match
- ▶️ **Autoplay**, ⚡ **turbo**, **max-bet** and insufficient-balance recovery
- 📊 **Session stats** (spins, wins, biggest win, observed RTP) and **achievements**
- 🔊 Layered procedural sound effects with mute toggle
- 🕹️ Clickable lever, keyboard controls, responsive layout for mobile/desktop
- 📜 Recent-spin history and a how-to-play/paytable modal with RTP/RNG transparency
- ♿ Accessible labels, `aria-live` announcements, focus management, `Esc` to close dialogs, reduced-motion support

## ✅ Evaluation Criteria — where each is satisfied

| Criterion | Evidence in this repo |
|---|---|
| Core Functionality ★★★★ | Win rule, wallet/bet limits, free spins, progressive jackpot — `Assets/Scripts/Core/*`, `Build/WebGL/slot-logic.js`, tests on both sides |
| Code Cleanliness & Structure ★★★★ | Pure rules / presentation / orchestration split, ScriptableObject data, commented classes, `.editorconfig` |
| Reel Animation & Game Feel ★★★ | Ease-out strip reels, staggered stops, settle bounce, anticipation glow, win line, coins/confetti, layered audio |
| Git History & Repo Quality ★★★ | Staged meaningful commits, this README, `CHANGELOG.md`, badges, preview, testing instructions |
| Bonus Features ★★ | Free spins, progressive jackpot, achievements, autoplay/turbo |
| UI/UX Clarity ★★ | Balance/bet/win + jackpot meter always visible, paytable modal, stats, recovery flow, mobile + accessibility |

## 👤 Author

**Nitish Kumar** — Unity Game Developer Intern assignment submission.
GitHub: [@Nitish-Kumar-02](https://github.com/Nitish-Kumar-02)

Artwork was supplied with the assignment brief and is used only for this
submission (see `ASSETS-NOTE.md`). Code is original.

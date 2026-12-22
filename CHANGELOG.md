# Changelog

## v1.1.0 — Bonus, game-feel and quality pass
- Progressive jackpot pool (500 seed, 2% of paid bets, reseeds after a hit)
  with live meter in Unity and WebGL.
- Anticipation glow/longer third reel, near-miss messaging, win-line
  highlight, coin burst, lever animation, jackpot shake, layered audio.
- Autoplay (10), turbo, max-bet, insufficient-balance recovery.
- Session stats, observed RTP and achievements.
- How-to-play/paytable modal, loading/asset-error state, focus/Escape
  handling, mobile polish, reduced-motion support.
- Pure rules extracted to `Build/WebGL/slot-logic.js`; 11 deterministic
  Node tests, expanded Unity EditMode tests, reproducible RTP simulation.

## v1.0.0 — Assignment submission
- Unity 2022.3 project: crypto RNG, weighted 14-stop reels, win = all
  three same symbol, payouts, free-spins bonus, staggered ease-out reels.
- Playable WebGL build mirroring the Unity logic, README with RTP maths.

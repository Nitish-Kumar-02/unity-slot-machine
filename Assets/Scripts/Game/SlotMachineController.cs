using System.Collections;
using System.Collections.Generic;
using SlotMachine.Audio;
using SlotMachine.Core;
using SlotMachine.UI;
using UnityEngine;

namespace SlotMachine.Game
{
    /// <summary>
    /// Orchestrates one spin from button press to payout:
    ///   1. Validate bet / free spins and debit the wallet.
    ///   2. Decide ALL three reel results up front with the crypto RNG.
    ///   3. Animate reels with staggered stops (left, middle, right).
    ///   4. Evaluate the win, credit payout, award bonus free spins.
    /// The UI is built by <see cref="SlotUiBuilder"/> so the scene works
    /// immediately after opening the project - no manual wiring required.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        [Header("Gameplay")]
        [SerializeField] private int startingBalance = 1000;
        [SerializeField] private float baseSpinDuration = 1.6f;
        [SerializeField] private float reelStopStagger = 0.45f;

        private SymbolDatabase _database;
        private WeightedSymbolPicker _picker;
        private readonly WinEvaluator _evaluator = new WinEvaluator();
        private Wallet _wallet;
        private BetController _bet;
        private readonly ProgressiveJackpot _jackpot = new ProgressiveJackpot();
        private readonly SessionStats _stats = new SessionStats();
        private readonly SpinMode _mode = new SpinMode();
        private ReelController[] _reels;
        private UIController _ui;
        private AudioManager _audio;

        private bool _isSpinning;
        private int _freeSpinsRemaining;
        private int _lastWin;

        private void Awake()
        {
            _database = SymbolDatabase.CreateDefault(LoadSymbolSprites());
            _picker = new WeightedSymbolPicker(_database, new CryptoRngService());
            _wallet = new Wallet(startingBalance);
            _bet = new BetController();
            _audio = gameObject.AddComponent<AudioManager>();

            SlotUiBuilder.BuiltUi built = SlotUiBuilder.Build(transform, _database, _picker);
            _reels = built.Reels;
            _ui = built.Ui;

            _ui.SpinRequested += OnSpinRequested;
            _ui.BetIncreaseRequested += () => { _bet.Increase(); RefreshUi(); };
            _ui.BetDecreaseRequested += () => { _bet.Decrease(); RefreshUi(); };
            _ui.ResetRequested += ResetGame;
            _ui.MaxBetRequested += () => { _bet.MaxBet(); RefreshUi(); };
            _ui.AutoplayRequested += ToggleAutoplay;
            _ui.TurboRequested += () =>
            {
                _mode.Turbo = !_mode.Turbo;
                _ui.ShowMessage(_mode.Turbo ? "Turbo on - faster reels, same odds." : "Turbo off.");
            };
            _wallet.BalanceChanged += _ => RefreshUi();
            _bet.BetChanged += _ => RefreshUi();

            _ui.ShowMessage("Place your bet and press SPIN. Three of a kind wins!");
            RefreshUi();
        }

        private void Update()
        {
            // Space / Enter also spins, for keyboard players.
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                OnSpinRequested();
            }
        }

        private void OnSpinRequested()
        {
            if (_isSpinning) return;

            bool usingFreeSpin = _freeSpinsRemaining > 0;
            if (!usingFreeSpin && !_wallet.CanAfford(_bet.CurrentBet))
            {
                _mode.StopAutoplay();
                // Recovery path: drop to the largest affordable bet if one exists.
                if (_bet.SelectAffordableBet(_wallet.Balance))
                    _ui.ShowMessage($"Not enough credits - bet lowered to {_bet.CurrentBet}. Spin when ready!");
                else
                    _ui.ShowMessage("Balance below the minimum bet. Press RESET to top up.");
                _audio.PlayError();
                RefreshUi();
                return;
            }
            if (usingFreeSpin) _freeSpinsRemaining--;
            else
            {
                _wallet.TryDebit(_bet.CurrentBet);
                _jackpot.Contribute(_bet.CurrentBet); // 2% feeds the pool
            }

            _lastWin = 0;
            _ui.HideWinPopup();
            _ui.SetSpinInteractable(false);
            _ui.ShowMessage(usingFreeSpin ? "Free spin!" : "Good luck...");
            _audio.PlaySpinStart();
            RefreshUi();

            // Fairness: outcomes are drawn NOW, before any reel moves.
            var results = new SymbolDefinition[_reels.Length];
            for (int i = 0; i < results.Length; i++) results[i] = _picker.Pick();

            StartCoroutine(SpinAllReels(results, _bet.CurrentBet, usingFreeSpin));
        }

        private IEnumerator SpinAllReels(SymbolDefinition[] results, int betForThisSpin, bool usingFreeSpin)
        {
            _isSpinning = true;
            int landedCount = 0;
            // Anticipation is presentation only: outcome already decided.
            bool anticipation = results.Length >= 2 && results[0].Id == results[1].Id;

            for (int i = 0; i < _reels.Length; i++)
            {
                float duration = _mode.Duration(baseSpinDuration + reelStopStagger * i);
                if (anticipation && i == _reels.Length - 1)
                    duration += _mode.Duration(0.9f); // third reel teases longer
                int reelIndex = i;
                _reels[i].Spin(results[i], duration, () =>
                {
                    landedCount++;
                    _audio.PlayReelStop();
                    if (anticipation && reelIndex == 1)
                    {
                        _reels[_reels.Length - 1].SetAnticipation(true);
                        _ui.ShowMessage($"Two {results[0].DisplayName}s... one more for the win!");
                        _audio.PlayAnticipation();
                    }
                });
            }

            yield return new WaitUntil(() => landedCount >= _reels.Length);
            _reels[_reels.Length - 1].SetAnticipation(false);
            _isSpinning = false;
            SettleSpin(results, betForThisSpin, usingFreeSpin);
        }

        private void ToggleAutoplay()
        {
            if (_mode.AutoplayActive)
            {
                _mode.StopAutoplay();
                _ui.ShowMessage("Autoplay stopped.");
                RefreshUi();
                return;
            }
            _mode.StartAutoplay(10);
            _ui.ShowMessage("Autoplay: 10 spins. Press again to stop.");
            RefreshUi();
            OnSpinRequested();
        }

        private void SettleSpin(SymbolDefinition[] results, int betForThisSpin, bool usingFreeSpin)
        {
            WinResult result = _evaluator.Evaluate(results);
            int poolBefore = _jackpot.DisplayPool;
            int payout = PayoutCalculator.CalculatePayout(betForThisSpin, result, poolBefore);
            if (result.IsJackpot) _jackpot.Award(); // pays pool, reseeds

            if (result.IsWin)
            {
                _lastWin = payout;
                _wallet.Credit(payout);
                _freeSpinsRemaining += result.FreeSpinsAwarded;

                string headline = result.IsJackpot ? "JACKPOT!" : "YOU WIN!";
                string detail = $"Three {result.WinningSymbol.DisplayName}s pay {result.Multiplier}x = {betForThisSpin * result.Multiplier} credits.";
                if (result.IsJackpot)
                    detail += $"\nPlus the progressive jackpot pool of {poolBefore} credits!";
                if (result.FreeSpinsAwarded > 0)
                    detail += $"\nBonus: +{result.FreeSpinsAwarded} free spins!";

                _ui.ShowMessage(detail.Replace("\n", " "));
                if (!_mode.AutoplayActive) _ui.ShowWinPopup(headline, detail);
                _audio.PlayWin(result.IsJackpot);
            }
            else if (result.IsNearMiss)
            {
                _ui.ShowMessage($"So close! Two {results[0].DisplayName}s, but the third reel missed.");
                _audio.PlayNearMiss();
            }
            else
            {
                _ui.ShowMessage(_freeSpinsRemaining > 0
                    ? $"No win. {_freeSpinsRemaining} free spin(s) left - spin again!"
                    : "No win this time. Spin again!");
            }

            _stats.Record(betForThisSpin, paid: !usingFreeSpin, payout, result, _bet.MaxBetValue);
            _ui.SetSpinInteractable(true);
            RefreshUi();

            if (_mode.ConsumeAutoplay())
            {
                RefreshUi();
                StartCoroutine(AutoplayNext());
            }
        }

        private IEnumerator AutoplayNext()
        {
            yield return new WaitForSeconds(_mode.Turbo ? 0.3f : 0.65f);
            OnSpinRequested();
        }

        private void ResetGame()
        {
            if (_isSpinning) return;
            _mode.StopAutoplay();
            _wallet.Reset(startingBalance);
            _jackpot.Reset();
            _stats.Reset();
            _freeSpinsRemaining = 0;
            _lastWin = 0;
            _ui.HideWinPopup();
            _ui.ShowMessage("Balance reset. Good luck!");
            RefreshUi();
        }

        private void RefreshUi()
        {
            _ui.SetBalance(_wallet.Balance);
            _ui.SetBet(_bet.CurrentBet);
            _ui.SetWin(_lastWin);
            _ui.SetFreeSpins(_freeSpinsRemaining);
            _ui.SetJackpot(_jackpot.DisplayPool);
            _ui.SetAutoplayLabel(_mode.AutoplayRemaining);
            string rtp = _stats.Wagered > 0 ? $"{_stats.ObservedRtp * 100:0}%" : "-";
            _ui.SetStats($"Spins {_stats.Spins}  Wins {_stats.Wins}\n" +
                         $"Biggest win {_stats.BiggestWin}  RTP {rtp}");
        }

        private static Dictionary<SymbolId, Sprite> LoadSymbolSprites()
        {
            // Artwork lives in Assets/Resources/SlotArt so it can be loaded at
            // runtime in both the Editor and WebGL builds.
            return new Dictionary<SymbolId, Sprite>
            {
                { SymbolId.Seven,  Resources.Load<Sprite>("SlotArt/symbol-seven") },
                { SymbolId.Cherry, Resources.Load<Sprite>("SlotArt/symbol-cherry") },
                { SymbolId.Bell,   Resources.Load<Sprite>("SlotArt/symbol-bell") },
                { SymbolId.Bar,    Resources.Load<Sprite>("SlotArt/symbol-bar") }
            };
        }
    }
}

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
            if (!usingFreeSpin && !_wallet.TryDebit(_bet.CurrentBet))
            {
                _ui.ShowMessage("Not enough credits. Lower your bet or reset the game.");
                _audio.PlayError();
                return;
            }
            if (usingFreeSpin) _freeSpinsRemaining--;

            _lastWin = 0;
            _ui.HideWinPopup();
            _ui.SetSpinInteractable(false);
            _ui.ShowMessage(usingFreeSpin ? "Free spin!" : "Good luck...");
            _audio.PlaySpinStart();
            RefreshUi();

            // Fairness: outcomes are drawn NOW, before any reel moves.
            var results = new SymbolDefinition[_reels.Length];
            for (int i = 0; i < results.Length; i++) results[i] = _picker.Pick();

            StartCoroutine(SpinAllReels(results, _bet.CurrentBet));
        }

        private IEnumerator SpinAllReels(SymbolDefinition[] results, int betForThisSpin)
        {
            _isSpinning = true;
            int landedCount = 0;

            for (int i = 0; i < _reels.Length; i++)
            {
                float duration = baseSpinDuration + reelStopStagger * i; // staggered stops
                _reels[i].Spin(results[i], duration, () =>
                {
                    landedCount++;
                    _audio.PlayReelStop();
                });
            }

            yield return new WaitUntil(() => landedCount >= _reels.Length);
            _isSpinning = false;
            SettleSpin(results, betForThisSpin);
        }

        private void SettleSpin(SymbolDefinition[] results, int betForThisSpin)
        {
            WinResult result = _evaluator.Evaluate(results);
            int payout = PayoutCalculator.CalculatePayout(betForThisSpin, result);

            if (result.IsWin)
            {
                _lastWin = payout;
                _wallet.Credit(payout);
                _freeSpinsRemaining += result.FreeSpinsAwarded;

                string headline = result.IsJackpot ? "JACKPOT!" : "YOU WIN!";
                string detail = $"Three {result.WinningSymbol.DisplayName}s pay {result.Multiplier}x = {payout} credits.";
                if (result.FreeSpinsAwarded > 0)
                    detail += $"\nBonus: +{result.FreeSpinsAwarded} free spins!";

                _ui.ShowMessage(detail.Replace("\n", " "));
                _ui.ShowWinPopup(headline, detail);
                _audio.PlayWin(result.IsJackpot);
            }
            else
            {
                _ui.ShowMessage(_freeSpinsRemaining > 0
                    ? $"No win. {_freeSpinsRemaining} free spin(s) left - spin again!"
                    : "No win this time. Spin again!");
            }

            _ui.SetSpinInteractable(true);
            RefreshUi();
        }

        private void ResetGame()
        {
            if (_isSpinning) return;
            _wallet.Reset(startingBalance);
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

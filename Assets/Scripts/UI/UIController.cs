using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.UI
{
    /// <summary>
    /// Thin view layer: owns references to labels/buttons and raises events.
    /// It contains no game rules - <c>SlotMachineController</c> decides
    /// everything and simply tells this class what to display.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        public Text BalanceText;
        public Text BetText;
        public Text WinText;
        public Text FreeSpinsText;
        public Text MessageText;
        public Button SpinButton;
        public Button BetMinusButton;
        public Button BetPlusButton;
        public Button ResetButton;
        public Button PaytableButton;
        public GameObject PaytablePanel;
        public WinPopupController WinPopup;

        public event Action SpinRequested;
        public event Action BetIncreaseRequested;
        public event Action BetDecreaseRequested;
        public event Action ResetRequested;

        // Start (not Awake): SlotUiBuilder assigns the references after
        // AddComponent, so wiring must wait until the first frame.
        private void Start()
        {
            if (SpinButton != null) SpinButton.onClick.AddListener(() => SpinRequested?.Invoke());
            if (BetPlusButton != null) BetPlusButton.onClick.AddListener(() => BetIncreaseRequested?.Invoke());
            if (BetMinusButton != null) BetMinusButton.onClick.AddListener(() => BetDecreaseRequested?.Invoke());
            if (ResetButton != null) ResetButton.onClick.AddListener(() => ResetRequested?.Invoke());
            if (PaytableButton != null && PaytablePanel != null)
            {
                PaytableButton.onClick.AddListener(() =>
                    PaytablePanel.SetActive(!PaytablePanel.activeSelf));
            }
        }

        public void SetBalance(int value) { if (BalanceText != null) BalanceText.text = $"BALANCE\n{value}"; }
        public void SetBet(int value) { if (BetText != null) BetText.text = $"BET\n{value}"; }
        public void SetWin(int value) { if (WinText != null) WinText.text = $"WIN\n{value}"; }

        public void SetFreeSpins(int value)
        {
            if (FreeSpinsText == null) return;
            FreeSpinsText.gameObject.SetActive(value > 0);
            FreeSpinsText.text = $"FREE SPINS: {value}";
        }

        public void ShowMessage(string message)
        {
            if (MessageText != null) MessageText.text = message;
        }

        public void SetSpinInteractable(bool interactable)
        {
            if (SpinButton != null) SpinButton.interactable = interactable;
            if (BetMinusButton != null) BetMinusButton.interactable = interactable;
            if (BetPlusButton != null) BetPlusButton.interactable = interactable;
        }

        public void ShowWinPopup(string headline, string detail) => WinPopup?.Show(headline, detail);
        public void HideWinPopup() => WinPopup?.Hide();
    }
}

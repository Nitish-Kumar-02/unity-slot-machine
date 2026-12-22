using SlotMachine.Core;
using SlotMachine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotMachine.Game
{
    /// <summary>
    /// Builds the entire game screen in code from the supplied artwork.
    /// This is deliberate: the scene contains a single GameObject with
    /// <see cref="SlotMachineController"/>, so opening the project and
    /// pressing Play always works - there is no fragile manual wiring,
    /// missing-reference risk, or prefab GUID breakage for a reviewer.
    /// (Assets/Prefabs still contains Reel/Symbol prefabs for designers who
    /// prefer to compose the screen by hand, and the Editor menu
    /// "Slot Machine > Build Scene" generates an equivalent hierarchy.)
    ///
    /// Layout reference resolution: 1920 x 1080, scaled to fit any screen.
    /// Reel windows are positioned over the windows painted into the
    /// supplied slot-machine frame artwork (measured from the source PNG:
    /// window centres at x = 34.6% / 50.5% / 66.4% of frame width).
    /// </summary>
    public static class SlotUiBuilder
    {
        public class BuiltUi
        {
            public ReelController[] Reels;
            public UIController Ui;
        }

        private static readonly Color Gold = new Color(1f, 0.84f, 0.25f);
        private static readonly Color PanelBlue = new Color(0.10f, 0.08f, 0.35f, 0.92f);
        private static readonly Color ButtonGold = new Color(0.85f, 0.62f, 0.10f);

        public static BuiltUi Build(Transform parent, SymbolDatabase database, WeightedSymbolPicker picker)
        {
            EnsureEventSystem(parent);
            Canvas canvas = CreateCanvas(parent);
            Transform root = canvas.transform;

            // Background gradient (supplied artwork), stretched full-screen.
            Image background = CreateImage(root, "Background", Resources.Load<Sprite>("SlotArt/bg_gradient"));
            StretchFullScreen(background.rectTransform);

            // Title.
            CreateText(root, "Title", "JACKPOT SLOT MACHINE", 64, Gold,
                new Vector2(0, 470), new Vector2(1400, 90), FontStyle.Bold);

            // Machine frame artwork.
            const float frameWidth = 900f;
            const float frameHeight = frameWidth * 624f / 816f; // source aspect
            var framePosition = new Vector2(-180f, 40f);
            Image frame = CreateImage(root, "MachineFrame", Resources.Load<Sprite>("SlotArt/slot-machine-frame"));
            Place(frame.rectTransform, framePosition, new Vector2(frameWidth, frameHeight));

            // Three masked reel windows over the painted windows.
            float[] windowCentreX = { 0.346f, 0.505f, 0.664f };
            const float windowWidth = 118f;
            const float windowHeight = 232f;
            var reels = new ReelController[3];
            for (int i = 0; i < reels.Length; i++)
            {
                float x = framePosition.x - frameWidth / 2f + windowCentreX[i] * frameWidth;
                float y = framePosition.y - 42f; // window centre below frame centre
                reels[i] = CreateReel(root, i, new Vector2(x, y),
                    new Vector2(windowWidth, windowHeight), database, picker);
            }

            // Right-hand info column: balance / bet / win / free spins.
            var uiObject = new GameObject("UIController", typeof(RectTransform), typeof(UIController));
            uiObject.transform.SetParent(root, false);
            UIController ui = uiObject.GetComponent<UIController>();

            ui.JackpotText = CreateText(root, "Jackpot", "", 44, Gold,
                new Vector2(-180, 395), new Vector2(1000, 90), FontStyle.Bold);
            ui.BalanceText = CreateStatPanel(root, "Balance", new Vector2(560, 330));
            ui.BetText = CreateStatPanel(root, "Bet", new Vector2(560, 190));
            ui.WinText = CreateStatPanel(root, "Win", new Vector2(560, 50));
            ui.FreeSpinsText = CreateText(root, "FreeSpins", "", 40, Gold,
                new Vector2(560, -60), new Vector2(420, 60), FontStyle.Bold);

            ui.BetMinusButton = CreateButton(root, "BetMinus", "-", new Vector2(430, -150), new Vector2(90, 80));
            ui.BetPlusButton = CreateButton(root, "BetPlus", "+", new Vector2(690, -150), new Vector2(90, 80));
            CreateText(root, "BetLabel", "BET", 32, Color.white,
                new Vector2(560, -150), new Vector2(160, 60), FontStyle.Bold);

            ui.MaxBetButton = CreateButton(root, "MaxBetButton", "MAX BET", new Vector2(560, -225), new Vector2(380, 64), 32);
            ui.SpinButton = CreateButton(root, "SpinButton", "SPIN", new Vector2(560, -325), new Vector2(380, 110), 54);
            ui.AutoplayButton = CreateButton(root, "AutoplayButton", "AUTOPLAY", new Vector2(430, -420), new Vector2(220, 64), 28);
            ui.TurboButton = CreateButton(root, "TurboButton", "TURBO", new Vector2(690, -420), new Vector2(220, 64), 28);
            ui.PaytableButton = CreateButton(root, "PaytableButton", "PAYTABLE", new Vector2(430, -495), new Vector2(220, 60), 28);
            ui.ResetButton = CreateButton(root, "ResetButton", "RESET", new Vector2(690, -495), new Vector2(220, 60), 28);
            ui.StatsText = CreateText(root, "SessionStats", "", 26, Color.white,
                new Vector2(-560, -430), new Vector2(460, 110), FontStyle.Normal);

            ui.MessageText = CreateText(root, "Message", "", 36, Color.white,
                new Vector2(-180, -430), new Vector2(1100, 90), FontStyle.Normal);

            ui.PaytablePanel = CreatePaytable(root, database);
            ui.WinPopup = CreateWinPopup(root);

            return new BuiltUi { Reels = reels, Ui = ui };
        }

        // ------------------------------------------------------------------
        // Construction helpers
        // ------------------------------------------------------------------

        private static void EnsureEventSystem(Transform parent)
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            var eventSystem = new GameObject("EventSystem",
                typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(parent, false);
        }

        private static Canvas CreateCanvas(Transform parent)
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static ReelController CreateReel(Transform root, int index, Vector2 position,
            Vector2 size, SymbolDatabase database, WeightedSymbolPicker picker)
        {
            // Masked window: symbols outside this rect are clipped.
            var windowObject = new GameObject($"Reel{index + 1}Window",
                typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ReelController));
            windowObject.transform.SetParent(root, false);
            var windowRect = (RectTransform)windowObject.transform;
            Place(windowRect, position, size);
            windowObject.GetComponent<Image>().color = new Color(0.92f, 0.97f, 1f, 1f);
            windowObject.GetComponent<Mask>().showMaskGraphic = true;

            var stripObject = new GameObject("Strip", typeof(RectTransform));
            stripObject.transform.SetParent(windowObject.transform, false);
            var stripRect = (RectTransform)stripObject.transform;
            stripRect.anchorMin = new Vector2(0.5f, 1f);
            stripRect.anchorMax = new Vector2(0.5f, 1f);
            stripRect.pivot = new Vector2(0.5f, 1f);
            stripRect.sizeDelta = size;
            stripRect.anchoredPosition = Vector2.zero;

            ReelController reel = windowObject.GetComponent<ReelController>();
            reel.Initialise(stripRect, size.y, database, picker);
            return reel;
        }

        private static Text CreateStatPanel(Transform root, string name, Vector2 position)
        {
            Image panel = CreateImage(root, name + "Panel", Resources.Load<Sprite>("SlotArt/middle-box"));
            Place(panel.rectTransform, position, new Vector2(420, 120));
            return CreateText(root, name + "Text", "", 40, Color.white, position,
                new Vector2(400, 110), FontStyle.Bold);
        }

        private static GameObject CreatePaytable(Transform root, SymbolDatabase database)
        {
            var panelObject = new GameObject("PaytablePanel", typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(root, false);
            Place((RectTransform)panelObject.transform, new Vector2(-560, 0), new Vector2(460, 640));
            panelObject.GetComponent<Image>().color = PanelBlue;

            string lines = "PAYTABLE\nThree of a kind wins!\n\n";
            foreach (SymbolDefinition symbol in database.Symbols)
            {
                lines += $"{symbol.DisplayName} x3  =  {symbol.ThreeOfAKindMultiplier}x bet";
                if (symbol.FreeSpinsAwarded > 0) lines += $" + {symbol.FreeSpinsAwarded} free spins";
                lines += "\n";
            }
            lines += "\nSeven x3 also wins the\nprogressive jackpot pool\n(2% of paid bets feed it).";
            lines += "\nResults are drawn by a\ncryptographically secure RNG\nbefore the reels spin.";

            CreateText(panelObject.transform, "PaytableText", lines, 34, Color.white,
                Vector2.zero, new Vector2(430, 610), FontStyle.Normal);
            panelObject.SetActive(false);
            return panelObject;
        }

        private static WinPopupController CreateWinPopup(Transform root)
        {
            var popupObject = new GameObject("WinPopup", typeof(RectTransform), typeof(Image), typeof(WinPopupController));
            popupObject.transform.SetParent(root, false);
            Place((RectTransform)popupObject.transform, Vector2.zero, new Vector2(900, 460));
            Image popupImage = popupObject.GetComponent<Image>();
            popupImage.sprite = Resources.Load<Sprite>("SlotArt/popup");
            popupImage.preserveAspect = false;

            WinPopupController popup = popupObject.GetComponent<WinPopupController>();
            popup.HeadlineText = CreateText(popupObject.transform, "Headline", "", 84, Gold,
                new Vector2(0, 90), new Vector2(820, 120), FontStyle.Bold);
            popup.DetailText = CreateText(popupObject.transform, "Detail", "", 40, Color.white,
                new Vector2(0, -40), new Vector2(820, 160), FontStyle.Normal);
            popup.CloseButton = CreateButton(popupObject.transform, "Close", "COLLECT",
                new Vector2(0, -165), new Vector2(300, 80), 36);
            popupObject.SetActive(false);
            return popup;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize,
            Color colour, Vector2 position, Vector2 size, FontStyle style)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Place((RectTransform)textObject.transform, position, size);
            Text text = textObject.GetComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            Vector2 position, Vector2 size, int fontSize = 44)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            Place((RectTransform)buttonObject.transform, position, size);
            buttonObject.GetComponent<Image>().color = ButtonGold;

            Button button = buttonObject.GetComponent<Button>();
            ColorBlock colours = button.colors;
            colours.highlightedColor = new Color(1f, 0.8f, 0.3f);
            colours.pressedColor = new Color(0.7f, 0.5f, 0.08f);
            colours.disabledColor = new Color(0.45f, 0.4f, 0.3f);
            button.colors = colours;

            CreateText(buttonObject.transform, "Label", label, fontSize,
                new Color(0.16f, 0.08f, 0f), Vector2.zero, size, FontStyle.Bold);
            return button;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void StretchFullScreen(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}

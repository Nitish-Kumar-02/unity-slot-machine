using System;
using System.Collections;
using System.Collections.Generic;
using SlotMachine.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Game
{
    /// <summary>
    /// Animates a single reel.
    ///
    /// How it works: the reel is a vertical strip of symbol cells inside a
    /// masked window. To spin, we build a long strip whose LAST cell is the
    /// pre-decided result, then slide the strip upward with an ease-out
    /// curve (fast launch, long deceleration, tiny settle bounce). Because
    /// the result is fixed before the animation starts, the animation is
    /// purely presentational and can never change the outcome - exactly how
    /// real slot machines separate RNG from display.
    /// </summary>
    public class ReelController : MonoBehaviour
    {
        [SerializeField] private RectTransform strip;
        [SerializeField] private float cellHeight = 150f;

        private readonly List<SymbolView> _cells = new List<SymbolView>();
        private SymbolDatabase _database;
        private WeightedSymbolPicker _fillerPicker;
        private Coroutine _spinRoutine;

        public bool IsSpinning { get; private set; }
        private Image _windowImage;
        private Color _windowColour;

        /// <summary>Gold glow while this reel is the anticipation reel.</summary>
        public void SetAnticipation(bool active)
        {
            if (_windowImage == null)
            {
                _windowImage = GetComponent<Image>();
                if (_windowImage != null) _windowColour = _windowImage.color;
            }
            if (_windowImage != null)
                _windowImage.color = active ? new Color(1f, 0.85f, 0.3f, 1f) : _windowColour;
        }
        public SymbolDefinition LandedSymbol { get; private set; }

        /// <summary>Called by the bootstrap when the reel is built in code.</summary>
        public void Initialise(RectTransform stripTransform, float height,
            SymbolDatabase database, WeightedSymbolPicker fillerPicker)
        {
            strip = stripTransform;
            cellHeight = height;
            _database = database;
            _fillerPicker = fillerPicker;
            ShowSymbol(database.Symbols[0]);
        }

        /// <summary>Shows one symbol immediately (idle / initial state).</summary>
        public void ShowSymbol(SymbolDefinition symbol)
        {
            LandedSymbol = symbol;
            RebuildStrip(new List<SymbolDefinition> { symbol });
            strip.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Spins for <paramref name="duration"/> seconds and lands exactly on
        /// <paramref name="result"/>. <paramref name="onLanded"/> fires once,
        /// after the settle bounce, when the reel is fully at rest.
        /// </summary>
        public void Spin(SymbolDefinition result, float duration, Action onLanded)
        {
            if (_spinRoutine != null) StopCoroutine(_spinRoutine);
            _spinRoutine = StartCoroutine(SpinRoutine(result, duration, onLanded));
        }

        private IEnumerator SpinRoutine(SymbolDefinition result, float duration, Action onLanded)
        {
            IsSpinning = true;

            // Longer spin = longer strip, so speed feels consistent.
            int fillerCount = Mathf.RoundToInt(duration * 14f);
            var sequence = new List<SymbolDefinition>(fillerCount + 1);
            for (int i = 0; i < fillerCount; i++) sequence.Add(_fillerPicker.Pick());
            sequence.Add(result); // result is always the final cell
            RebuildStrip(sequence);

            // Strip starts showing the first cell and ends showing the last.
            float startY = 0f;
            float endY = (sequence.Count - 1) * cellHeight;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = EaseOutQuart(t);
                strip.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, eased));
                yield return null;
            }

            // Small overshoot-and-settle so the stop feels mechanical, not digital.
            yield return Settle(endY);
            strip.anchoredPosition = new Vector2(0f, endY);
            LandedSymbol = result;
            IsSpinning = false;
            onLanded?.Invoke();
        }

        private IEnumerator Settle(float restY)
        {
            const float settleTime = 0.18f;
            const float overshoot = 14f;
            float elapsed = 0f;
            while (elapsed < settleTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / settleTime);
                // Sine hump: 0 -> overshoot -> 0.
                float offset = Mathf.Sin(t * Mathf.PI) * overshoot;
                strip.anchoredPosition = new Vector2(0f, restY + offset);
                yield return null;
            }
        }

        /// <summary>Fast start, very gentle landing: 1 - (1-t)^4.</summary>
        private static float EaseOutQuart(float t) => 1f - Mathf.Pow(1f - t, 4f);

        private void RebuildStrip(IReadOnlyList<SymbolDefinition> sequence)
        {
            // Recycle existing cells; only create/destroy the difference.
            while (_cells.Count < sequence.Count)
            {
                var cellObject = new GameObject("SymbolCell", typeof(RectTransform), typeof(Image), typeof(SymbolView));
                cellObject.transform.SetParent(strip, false);
                _cells.Add(cellObject.GetComponent<SymbolView>());
            }
            while (_cells.Count > sequence.Count)
            {
                int last = _cells.Count - 1;
                Destroy(_cells[last].gameObject);
                _cells.RemoveAt(last);
            }

            for (int i = 0; i < sequence.Count; i++)
            {
                var rect = (RectTransform)_cells[i].transform;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(cellHeight * 0.92f, cellHeight * 0.92f);
                // Cells stack downward; sliding the strip up reveals later cells.
                rect.anchoredPosition = new Vector2(0f, -cellHeight * (i + 0.5f));
                _cells[i].Bind(sequence[i]);
            }
        }
    }
}

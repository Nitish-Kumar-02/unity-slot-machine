using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.UI
{
    /// <summary>
    /// Animated win popup (uses the supplied popup artwork). Scales in with a
    /// back-ease, auto-dismisses after a few seconds, or on click.
    /// </summary>
    public class WinPopupController : MonoBehaviour
    {
        public Text HeadlineText;
        public Text DetailText;
        public Button CloseButton;

        private Coroutine _routine;

        private void Awake()
        {
            if (CloseButton != null) CloseButton.onClick.AddListener(Hide);
            gameObject.SetActive(false);
        }

        public void Show(string headline, string detail)
        {
            if (HeadlineText != null) HeadlineText.text = headline;
            if (DetailText != null) DetailText.text = detail;
            gameObject.SetActive(true);
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(PopInThenAutoHide());
        }

        public void Hide()
        {
            if (_routine != null) StopCoroutine(_routine);
            gameObject.SetActive(false);
        }

        private IEnumerator PopInThenAutoHide()
        {
            const float popTime = 0.35f;
            float elapsed = 0f;
            while (elapsed < popTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / popTime);
                // Ease-out-back: overshoots slightly for a juicy pop.
                float scale = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
                transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
                yield return null;
            }
            transform.localScale = Vector3.one;
            yield return new WaitForSeconds(3.5f);
            Hide();
        }
    }
}

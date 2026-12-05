using System.Collections;
using UnityEngine;

namespace Slafurry.UI.Menu
{
    /// <summary>
    /// One panel of the menu (About, Settings, Exit popup). Fades its own
    /// CanvasGroup instead of SetActive, so the panel keeps its state while
    /// closed and reopening it does not rebuild anything.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MenuScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float fadeDuration = 0.15f;
        [SerializeField] private bool visibleOnStart;

        private Coroutine _fadeRoutine;

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            Apply(visibleOnStart ? 1f : 0f, visibleOnStart);
        }

        private void OnValidate()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }

        public void Show()
        {
            if (IsVisible) return;

            IsVisible = true;
            StartFade(1f);
        }

        public void Hide()
        {
            if (!IsVisible) return;

            IsVisible = false;
            StartFade(0f);
        }

        public void Toggle()
        {
            if (IsVisible) Hide();
            else Show();
        }

        private void StartFade(float targetAlpha)
        {
            if (!isActiveAndEnabled)
            {
                Apply(targetAlpha, targetAlpha > 0.5f);
                return;
            }

            if (_fadeRoutine != null)
                StopCoroutine(_fadeRoutine);

            _fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha));
        }

        private IEnumerator FadeRoutine(float targetAlpha)
        {
            float startAlpha = canvasGroup.alpha;
            SetInteraction(targetAlpha > 0.5f);

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            Apply(targetAlpha, targetAlpha > 0.5f);
            _fadeRoutine = null;
        }

        private void Apply(float alpha, bool visible)
        {
            canvasGroup.alpha = alpha;
            IsVisible = visible;
            SetInteraction(visible);
        }

        private void SetInteraction(bool visible)
        {
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace CatchTheTroublemaker
{
    /// <summary>Simple unscaled fade/slide transition for screen changes.</summary>
    public sealed class CttUiTransition : MonoBehaviour
    {
        private CanvasGroup group;
        private RectTransform rect;
        private Vector2 basePosition;
        private float alpha = 1f;
        private float targetAlpha = 1f;
        private float slide;
        private float targetSlide;
        private float delay;
        private bool hasBase;

        public static void PlayIn(GameObject go, float fromSlide = 28f, float delay = 0f)
        {
            if (go == null) return;
            var t = go.GetComponent<CttUiTransition>();
            if (t == null) t = go.AddComponent<CttUiTransition>();
            t.Begin(fromSlide, delay);
        }

        private void Ensure()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            if (rect == null) rect = transform as RectTransform;
            if (rect != null && !hasBase)
            {
                basePosition = rect.anchoredPosition;
                hasBase = true;
            }
        }

        private void Begin(float fromSlide, float startDelay)
        {
            Ensure();
            if (rect != null && !hasBase)
            {
                basePosition = rect.anchoredPosition;
                hasBase = true;
            }
            delay = Mathf.Max(0f, startDelay);
            alpha = 0f;
            targetAlpha = 1f;
            slide = fromSlide;
            targetSlide = 0f;
            Apply();
            enabled = true;
        }

        private void Update()
        {
            if (delay > 0f)
            {
                delay -= Time.unscaledDeltaTime;
                Apply();
                return;
            }

            float speed = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            alpha = Mathf.Lerp(alpha, targetAlpha, speed);
            slide = Mathf.Lerp(slide, targetSlide, speed);
            Apply();

            if (Mathf.Abs(alpha - targetAlpha) < 0.01f && Mathf.Abs(slide - targetSlide) < 0.5f)
            {
                alpha = targetAlpha;
                slide = targetSlide;
                Apply();
                enabled = false;
            }
        }

        private void Apply()
        {
            if (group == null) return;
            float visible = delay > 0f ? 0f : alpha;
            group.alpha = visible;
            group.interactable = visible > 0.99f;
            group.blocksRaycasts = visible > 0.99f;
            if (rect != null && hasBase)
                rect.anchoredPosition = basePosition + new Vector2(0f, delay > 0f ? slide : slide);
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatchTheTroublemaker
{
    /// <summary>Small runtime hover/press animation for uGUI controls.</summary>
    public sealed class CttUiMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 baseScale = Vector3.one;
        private Vector3 targetScale = Vector3.one;
        private Shadow shadow;
        private Vector2 shadowBase;
        private Color shadowColor;
        private Selectable selectable;
        private bool hovering;
        private bool pressing;

        public static void Attach(GameObject go, float hoverScale = 1.035f, float pressScale = 0.97f)
        {
            if (go == null) return;
            var motion = go.GetComponent<CttUiMotion>();
            if (motion == null) motion = go.AddComponent<CttUiMotion>();
            motion.hoverScale = hoverScale;
            motion.pressScale = pressScale;
            motion.enabled = true;
        }

        private float hoverScale = 1.035f;
        private float pressScale = 0.97f;

        private void Awake()
        {
            baseScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            targetScale = baseScale;
            selectable = GetComponent<Selectable>();
            shadow = GetComponent<Shadow>();
            if (shadow != null)
            {
                shadowBase = shadow.effectDistance;
                shadowColor = shadow.effectColor;
            }
        }

        private void OnEnable()
        {
            hovering = false;
            pressing = false;
            targetScale = baseScale;
            if (transform != null) transform.localScale = baseScale;
            if (shadow != null)
            {
                shadow.effectDistance = shadowBase;
                shadow.effectColor = shadowColor;
            }
        }

        private void OnDisable()
        {
            hovering = false;
            pressing = false;
            if (transform != null) transform.localScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Interactable()) return;
            hovering = true;
            UpdateTarget();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovering = false;
            pressing = false;
            UpdateTarget();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable()) return;
            pressing = true;
            UpdateTarget();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressing = false;
            UpdateTarget();
        }

        private bool Interactable() => selectable == null || selectable.interactable;

        private void UpdateTarget()
        {
            if (!Interactable())
            {
                targetScale = baseScale;
                return;
            }
            float factor = pressing ? pressScale : hovering ? hoverScale : 1f;
            targetScale = baseScale * factor;
        }

        private void Update()
        {
            if (!Interactable())
            {
                hovering = false;
                pressing = false;
                targetScale = baseScale;
            }

            float speed = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, speed);

            if (shadow != null)
            {
                float lift = hovering || pressing ? (pressing ? -1f : 4f) : 0f;
                Vector2 want = shadowBase + new Vector2(lift * 0.25f, -lift);
                shadow.effectDistance = Vector2.Lerp(shadow.effectDistance, want, speed);
                Color wantColor = shadowColor;
                wantColor.a = shadowColor.a * (hovering || pressing ? 1.2f : 1f);
                shadow.effectColor = Color.Lerp(shadow.effectColor, wantColor, speed);
            }
        }
    }
}

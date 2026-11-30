using UnityEngine;
using UnityEngine.UI;

namespace PotionLab
{
    /// <summary>
    /// The tutorial's pointer: a bouncing arrow with a pulsing ring around what to click next, and a caption saying
    /// what to do. It follows scene objects (a shelf item, the lectern) and UI (a bar button, the book's X) alike,
    /// by working in the pixels of the 1920x1080 frame. It never blocks clicks.
    /// </summary>
    public class GuideArrow : MonoBehaviour
    {
        [SerializeField] Camera worldCamera;
        [Tooltip("The 1920x1080 frame. This object covers it exactly, so its local positions are the frame's.")]
        [SerializeField] RectTransform frame;
        [Tooltip("Points down; its pivot is the tip.")]
        [SerializeField] RectTransform arrow;
        [SerializeField] RectTransform ring;
        [SerializeField] RectTransform captionBox;
        [SerializeField] Text caption;

        [Header("Motion (pixels of the frame)")]
        [SerializeField] float gapAboveTarget = 6f;
        [SerializeField] float bounceHeight = 16f;
        [SerializeField] float bounceSpeed = 5f;
        [SerializeField] float ringPulse = 0.1f;
        [SerializeField] float ringPadding = 1.3f;
        [SerializeField] Vector2 ringSizeLimits = new Vector2(130f, 330f);
        [Tooltip("A refused click makes the arrow shake for this long.")]
        [SerializeField] float nudgeSeconds = 0.45f;
        [SerializeField] float nudgeDistance = 12f;

        [Header("Caption")]
        [Tooltip("Space between the arrow and the caption box.")]
        [SerializeField] float captionGap = 26f;
        [SerializeField] float edgeMargin = 16f;

        Collider2D worldTarget;
        RectTransform uiTarget;
        RectTransform uiLabel;
        float nudgeUntil;
        readonly Vector3[] corners = new Vector3[4];

        void Awake()
        {
            Hide();
        }

        public void PointAt(Collider2D target)
        {
            worldTarget = target;
            uiTarget = null;
            uiLabel = null;
        }

        /// <summary>The ring goes around the target; the arrow points down at its label (a button's plaque), if it has one.</summary>
        public void PointAt(RectTransform target, RectTransform label = null)
        {
            uiTarget = target;
            uiLabel = label;
            worldTarget = null;
        }

        public void SetCaption(string text)
        {
            caption.text = text;
        }

        public void Hide()
        {
            worldTarget = null;
            uiTarget = null;
            uiLabel = null;
            SetVisible(false);
        }

        /// <summary>Shakes the arrow: "not that - this".</summary>
        public void Nudge()
        {
            nudgeUntil = Time.time + nudgeSeconds;
        }

        void LateUpdate()
        {
            if (!TryGetTarget(out Rect target))
            {
                SetVisible(false);
                return;
            }
            SetVisible(true);
            // the arrow must not hide the label it points at, so it stands above both
            float top = target.yMax;
            if (uiLabel != null && uiLabel.gameObject.activeInHierarchy && TryGetRect(uiLabel, out Rect label)) top = Mathf.Max(top, label.yMax);

            float size = Mathf.Clamp(Mathf.Max(target.width, target.height) * ringPadding, ringSizeLimits.x, ringSizeLimits.y);
            ring.localPosition = target.center;
            ring.sizeDelta = new Vector2(size, size);
            ring.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 4f) * ringPulse);

            float bob = Mathf.Abs(Mathf.Sin(Time.time * bounceSpeed)) * bounceHeight;
            float shake = Time.time < nudgeUntil ? Mathf.Sin(Time.time * 70f) * nudgeDistance : 0f;
            float arrowHeight = arrow.rect.height;
            // above the target, but never off the top of the screen (the top shelf is close to it)
            float wanted = top + gapAboveTarget;
            float highest = frame.rect.yMax - arrowHeight - edgeMargin;
            float restingTip = Mathf.Min(wanted, highest);
            float tipY = restingTip + (wanted <= highest ? bob : bob * 0.3f);
            arrow.localPosition = new Vector3(target.center.x + shake, tipY, 0f);
            // the caption stays still, so it is easy to read
            PlaceCaption(target.center.x, restingTip, arrowHeight, arrow.rect.width);
        }

        /// <summary>
        /// Above the arrow when there is room (the bar, the lectern); otherwise beside it (the top shelf, the book's X):
        /// to the right on the left part of the screen, to the left on the right part.
        /// </summary>
        void PlaceCaption(float arrowX, float tipY, float arrowHeight, float arrowWidth)
        {
            Vector2 box = captionBox.sizeDelta;
            Rect bounds = frame.rect;
            float x;
            float y = tipY + arrowHeight + captionGap + box.y * 0.5f;
            if (y + box.y * 0.5f + bounceHeight <= bounds.yMax - edgeMargin)
            {
                x = arrowX;
            }
            else
            {
                bool toTheLeft = arrowX > bounds.center.x + bounds.width * 0.15f;
                x = arrowX + (toTheLeft ? -1f : 1f) * (arrowWidth * 0.5f + captionGap + box.x * 0.5f);
                y = tipY + arrowHeight * 0.5f;
            }
            x = Mathf.Clamp(x, bounds.xMin + box.x * 0.5f + edgeMargin, bounds.xMax - box.x * 0.5f - edgeMargin);
            y = Mathf.Clamp(y, bounds.yMin + box.y * 0.5f + edgeMargin, bounds.yMax - box.y * 0.5f - edgeMargin);
            captionBox.localPosition = new Vector3(x, y, 0f);
        }

        /// <summary>The target's rectangle in this object's local space (the frame's pixels, centred).</summary>
        bool TryGetTarget(out Rect rect)
        {
            rect = default;
            if (uiTarget != null && uiTarget.gameObject.activeInHierarchy) return TryGetRect(uiTarget, out rect);
            if (worldTarget != null && worldTarget.enabled && worldTarget.gameObject.activeInHierarchy && worldCamera != null)
            {
                Bounds bounds = worldTarget.bounds;
                Vector3 min = worldCamera.WorldToScreenPoint(bounds.min);
                Vector3 max = worldCamera.WorldToScreenPoint(bounds.max);
                return CornersToLocal(min, max, null, out rect);
            }
            return false;
        }

        bool TryGetRect(RectTransform target, out Rect rect)
        {
            target.GetWorldCorners(corners);
            return CornersToLocal(corners[0], corners[2], null, out rect);
        }

        /// <summary>Screen points to local points. An overlay canvas's corners are already in screen pixels.</summary>
        bool CornersToLocal(Vector2 screenMin, Vector2 screenMax, Camera uiCamera, out Rect rect)
        {
            var parent = (RectTransform)transform;
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMin, uiCamera, out Vector2 min);
            ok &= RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMax, uiCamera, out Vector2 max);
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return ok;
        }

        void SetVisible(bool visible)
        {
            if (arrow.gameObject.activeSelf != visible) arrow.gameObject.SetActive(visible);
            if (ring.gameObject.activeSelf != visible) ring.gameObject.SetActive(visible);
            if (captionBox.gameObject.activeSelf != visible) captionBox.gameObject.SetActive(visible);
        }
    }
}

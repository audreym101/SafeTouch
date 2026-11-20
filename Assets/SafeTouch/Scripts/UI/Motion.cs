using UnityEngine;
using UnityEngine.EventSystems;

namespace SafeTouch.UI
{
    /// <summary>
    /// A button that squashes a little under the finger and springs back with a small wobble when let go,
    /// so every tap feels alive. Scale only: the layout and the touch area do not move.
    ///
    /// Scaling a button also shrinks the area Unity tests touches against, so a finger near the edge was
    /// suddenly "off" the button: the tap was lost and the button flickered. The button's raycast padding
    /// grows by as much as the picture shrinks, so the touch area stays its full size.
    /// </summary>
    public class Squish : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Pressed = 0.93f;
        float target = 1f, scale = 1f, speed;
        UnityEngine.UI.Graphic hitArea;

        void Awake()
        {
            hitArea = GetComponent<UnityEngine.UI.Graphic>();
        }

        public void OnPointerDown(PointerEventData e) { target = Pressed; }
        public void OnPointerUp(PointerEventData e) { target = 1f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }

        void OnDisable()
        {
            target = scale = 1f;
            speed = 0f;
            transform.localScale = Vector3.one;
            KeepTouchArea();
        }

        /// <summary>Pads the touch area by as much as the picture shrank, so it covers the button's full size.</summary>
        void KeepTouchArea()
        {
            if (hitArea == null) return;
            if (scale >= 1f) { hitArea.raycastPadding = Vector4.zero; return; }
            var size = ((RectTransform)transform).rect.size;
            float grow = (1f / Mathf.Max(scale, 0.5f) - 1f) * 0.5f;
            hitArea.raycastPadding = -new Vector4(size.x * grow, size.y * grow, size.x * grow, size.y * grow);
        }

        void Update()
        {
            if (Mathf.Abs(scale - target) < 0.0005f && Mathf.Abs(speed) < 0.0005f) return;
            // A spring: quick to press, a bouncy release.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            speed += (target - scale) * 900f * dt;
            speed *= Mathf.Exp(-22f * dt);
            scale += speed * dt;
            transform.localScale = new Vector3(scale, scale, 1f);
            KeepTouchArea();
        }
    }

    /// <summary>
    /// A tap on a button that is switched off (a locked lesson, "I agree" before the boxes are ticked) used to
    /// do nothing at all, so children thought the button was broken. This says why instead.
    /// </summary>
    public class LockedTap : MonoBehaviour, IPointerClickHandler
    {
        public System.Action tapped;
        UnityEngine.UI.Selectable selectable;

        void Awake()
        {
            selectable = GetComponent<UnityEngine.UI.Selectable>();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (selectable == null || selectable.interactable || tapped == null) return;
            if (e.dragging) return;   // the end of a scroll, not a tap
            tapped();
        }
    }

    /// <summary>
    /// Gentle life for the cartoons: a character hops (or sways) in a loop. Each one starts at a different
    /// moment so a group never moves in lock-step. Moves the picture only, never the layout.
    /// </summary>
    public class Bob : MonoBehaviour
    {
        public float height = 18f;    // canvas units
        public float period = 0.9f;   // seconds per hop
        public float sway = 3f;       // degrees
        public float phase;

        RectTransform rt;
        Transform inner;

        void Awake()
        {
            rt = (RectTransform)transform;
            if (phase == 0f) phase = Random.value;
        }

        void Start()
        {
            // The layout owns this object's position, so the drawing is moved inside a child that holds the parts.
            if (inner != null) return;
            var holder = new GameObject("Moves", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(rt, false);
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = holder.offsetMax = Vector2.zero;
            holder.pivot = new Vector2(0.5f, 0f);
            var parts = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in rt) if (child != holder) parts.Add(child);
            foreach (var part in parts) part.SetParent(holder, false);   // in order, so the drawing order is kept
            inner = holder;
        }

        void Update()
        {
            if (inner == null) return;
            float t = (Time.unscaledTime / period + phase) % 1f;
            float hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI));   // up and down, a soft landing
            // anchoredPosition, not localPosition: the holder fills the frame with its pivot at the bottom, so its
            // local position at rest is half the frame below the centre. Setting localPosition lifted every hopping
            // picture by half its height: the menu's five friends covered the back button and the title.
            ((RectTransform)inner).anchoredPosition = new Vector2(0f, hop * height);
            inner.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * sway);
        }
    }
}

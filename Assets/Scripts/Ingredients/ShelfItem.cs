using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// An ingredient standing on the shelf. It glows under the mouse and announces when it's clicked;
    /// it doesn't know what happens next (PickUpIngredient listens). Ingredients a level doesn't use are locked:
    /// darkened, with a padlock, and they can't be clicked.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ShelfItem : MonoBehaviour, IClickable, IHoverable
    {
        [SerializeField] IngredientData data;
        [Tooltip("Child SpriteRenderer with the ing_*_glow sprite, drawn just behind the item.")]
        [SerializeField] SpriteRenderer glow;
        [SerializeField] ShelfItemEvent clicked;
        [Tooltip("The click area is the sprite's size times this.")]
        [SerializeField, Range(0.3f, 1f)] float clickAreaScale = 0.8f;

        [Header("Locked (not used in this level)")]
        [Tooltip("Child SpriteRenderer with the padlock (ui_lock).")]
        [SerializeField] SpriteRenderer lockIcon;
        [SerializeField] Color lockedTint = new Color(0.32f, 0.3f, 0.38f, 1f);

        public IngredientData Data => data;
        public bool IsAvailable { get; private set; } = true;
        public PlayerClick Click => PlayerClick.OnIngredient(data != null ? data.Id : null);

        void Awake()
        {
            if (glow != null) glow.enabled = false;
            if (lockIcon != null) lockIcon.enabled = false;
        }

        /// <summary>Unlocks the ingredient for this level, or locks it (dark, padlock, no clicks).</summary>
        public void SetAvailable(bool available)
        {
            IsAvailable = available;
            GetComponent<SpriteRenderer>().color = available ? Color.white : lockedTint;
            var area = GetComponent<Collider2D>();
            if (area != null) area.enabled = available;
            if (lockIcon != null) lockIcon.enabled = !available;
            if (!available && glow != null) glow.enabled = false;
        }

        public void OnClick()
        {
            if (data != null && clicked != null) clicked.Raise(this);
        }

        public void OnHoverStart()
        {
            if (glow != null) glow.enabled = true;
        }

        public void OnHoverEnd()
        {
            if (glow != null) glow.enabled = false;
        }

#if UNITY_EDITOR
        /// <summary>Choosing an ingredient in the Inspector fills in its sprites and fits the click area.</summary>
        void OnValidate()
        {
            // other components can't be changed during OnValidate, so do it on the editor's next update
            UnityEditor.EditorApplication.delayCall += MatchIngredient;
        }

        void MatchIngredient()
        {
            if (this == null || data == null) return;
            var body = GetComponent<SpriteRenderer>();
            body.sprite = data.shelf;
            if (glow != null) glow.sprite = data.glow;
            var area = GetComponent<BoxCollider2D>();
            if (area != null && body.sprite != null)
            {
                area.size = body.sprite.bounds.size * clickAreaScale;
                area.offset = body.sprite.bounds.center;
            }
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            if (glow != null) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(glow);
            if (area != null) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(area);
        }
#endif
    }
}

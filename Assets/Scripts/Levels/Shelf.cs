using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// The shelf of ingredients. When a level starts, the ingredients it uses are unlocked and the rest are locked,
    /// so each level opens up more of the shelf. Also finds an ingredient's item for the tutorial's arrow.
    /// </summary>
    public class Shelf : MonoBehaviour
    {
        [SerializeField] LevelEvent levelStarted;

        ShelfItem[] items;

        ShelfItem[] Items
        {
            get
            {
                if (items == null) items = GetComponentsInChildren<ShelfItem>(true);
                return items;
            }
        }

        void OnEnable()
        {
            levelStarted.Raised += Unlock;
        }

        void OnDisable()
        {
            levelStarted.Raised -= Unlock;
        }

        void Unlock(LevelData level)
        {
            foreach (ShelfItem item in Items) item.SetAvailable(level.HasOnShelf(item.Data));
        }

        public ShelfItem Find(string ingredientId)
        {
            foreach (ShelfItem item in Items)
            {
                if (item.Data != null && item.Data.Id == ingredientId) return item;
            }
            return null;
        }
    }
}

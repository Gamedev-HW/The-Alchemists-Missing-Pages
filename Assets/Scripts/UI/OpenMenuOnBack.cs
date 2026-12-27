using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// Back (Android) / Esc (PC) during a level, when nothing else used the press (no open book, nothing held):
    /// opens the level menu, like a pause menu. It is asked just before "press again to quit", so from the open
    /// menu a second press still quits.
    /// </summary>
    public class OpenMenuOnBack : MonoBehaviour, IBackHandler
    {
        [SerializeField] LevelMenuView levelMenu;
        [SerializeField] LevelSession session;

        public bool TryHandleBack()
        {
            if (session.IsRaceActive) return true; // Esc must not open a menu or quit during a race.
            if (levelMenu.IsOpen || session.Current == null) return false;
            levelMenu.Open();
            return true;
        }
    }
}

using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// The level menu. It opens when the game starts and from the LEVELS button, and lets the player pick any level
    /// at any time (finished levels get a tick). Below the levels is the Live Event slot: while a live event runs it
    /// is the event's special level; otherwise it says that none is running. Back / Esc closes the menu while a level
    /// is being played.
    /// </summary>
    public class LevelMenuView : MonoBehaviour, IBackHandler
    {
        [SerializeField] LevelSession session;
        [Tooltip("The menu panel (backdrop and buttons). This component sits on its parent, which stays active.")]
        [SerializeField] GameObject menu;
        [Tooltip("One per level, top to bottom.")]
        [SerializeField] LevelButtonView[] buttons = new LevelButtonView[0];
        [Tooltip("Back to the level being played. Hidden before the first level starts.")]
        [SerializeField] GameObject resumeButton;
        [SerializeField] bool openOnStart = true;

        [Header("Live event")]
        [SerializeField] LevelButtonView eventButton;
        [SerializeField] string noEventTitle = "Live Event:  none right now";
        [SerializeField] string noEventDetails = "During a live event, its special level appears here.";

        public bool IsOpen => menu.activeSelf;

        void Awake()
        {
            foreach (LevelButtonView button in buttons) button.Picked += Pick;
            if (eventButton != null) eventButton.Picked += Pick;
        }

        void OnEnable()
        {
            session.LevelsChanged += OnLevelsChanged;
        }

        void OnDisable()
        {
            session.LevelsChanged -= OnLevelsChanged;
        }

        void Start()
        {
            if (openOnStart) Open();
            else menu.SetActive(false);
        }

        /// <summary>Opens the menu. Ignored while an action is playing, so a level can't change under a running spell.</summary>
        public void Open()
        {
            if (!session.CanStart || session.IsRaceActive) return;
            ShowLevels();
            resumeButton.SetActive(session.Current != null);
            menu.SetActive(true);
        }

        public void Close()
        {
            menu.SetActive(false);
        }

        public bool TryHandleBack()
        {
            if (!IsOpen || session.Current == null) return false;
            Close();
            return true;
        }

        void ShowLevels()
        {
            for (int i = 0; i < buttons.Length; i++) buttons[i].Show(i < session.Levels.Count ? session.Levels[i] : null);
            if (eventButton == null) return;
            if (session.EventLevel != null) eventButton.Show(session.EventLevel);
            else eventButton.ShowPlaceholder(noEventTitle, noEventDetails);
        }

        /// <summary>The live config arrives a moment after the game starts, usually while the menu is already open.</summary>
        void OnLevelsChanged()
        {
            if (IsOpen) ShowLevels();
        }

        void Pick(LevelData level)
        {
            if (session.Begin(level)) Close();
        }
    }
}

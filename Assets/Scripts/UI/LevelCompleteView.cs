using UnityEngine;
using UnityEngine.UI;

namespace PotionLab
{
    /// <summary>"Level complete!" with NEXT LEVEL, REPLAY and LEVELS. Opens when Level Completed is raised.</summary>
    public class LevelCompleteView : MonoBehaviour, IBackHandler
    {
        [SerializeField] LevelEvent levelCompleted;
        [SerializeField] LevelSession session;
        [SerializeField] LevelMenuView levelMenu;
        [Tooltip("The panel. This component sits on its parent, which stays active.")]
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Text message;
        [SerializeField] Button nextButton;
        [SerializeField] Button replayButton;
        [SerializeField] Button menuButton;

        [Header("Text")]
        [Tooltip("{0} = level name.")]
        [SerializeField] string titleFormat = "{0} - complete!";
        [Tooltip("{0} = the next level's difficulty, {1} = its name.")]
        [SerializeField] string nextFormat = "Next: {0} - {1}.";
        [SerializeField] string lastLevelMessage = "Every missing page is restored. You are a true alchemist!";
        [SerializeField] string eventLevelMessage = "The live event's potion is brewed! Watch the level menu for the next event.";

        LevelData completed;

        public bool IsOpen => panel.activeSelf;

        void Awake()
        {
            panel.SetActive(false);
            nextButton.onClick.AddListener(PlayNext);
            replayButton.onClick.AddListener(Replay);
            menuButton.onClick.AddListener(OpenMenu);
        }

        void OnEnable()
        {
            levelCompleted.Raised += Open;
        }

        void OnDisable()
        {
            levelCompleted.Raised -= Open;
        }

        void Open(LevelData level)
        {
            completed = level;
            LevelData next = session.Next;
            title.text = string.Format(titleFormat, level.levelName);
            if (level == session.EventLevel) message.text = eventLevelMessage;
            else message.text = next != null ? string.Format(nextFormat, next.difficulty, next.levelName) : lastLevelMessage;
            nextButton.gameObject.SetActive(next != null);
            panel.SetActive(true);
        }

        public bool TryHandleBack()
        {
            if (!IsOpen) return false;
            OpenMenu();
            return true;
        }

        void PlayNext()
        {
            if (session.Begin(session.Next)) panel.SetActive(false);
        }

        void Replay()
        {
            if (session.Begin(completed)) panel.SetActive(false);
        }

        void OpenMenu()
        {
            panel.SetActive(false);
            levelMenu.Open();
        }
    }
}

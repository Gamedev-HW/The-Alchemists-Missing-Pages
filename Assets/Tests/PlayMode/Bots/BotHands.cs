using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// The bots' hands: the only way a bot changes anything in the game, and only through the doors a player uses.
    /// - A click on a scene object (shelf item, lectern, cauldron) goes through the tutorial's ClickGate first and then
    ///   calls the object's OnClick - exactly what WorldPointer does with a real mouse or finger.
    /// - A bar button is pressed by invoking the real UI Button, and only while the bar shows that action and it isn't
    ///   greyed out - so the ActionBarView, the gate and the actions all run their own code, unchanged.
    /// Nothing here calls an action, fills the cauldron or edits a recipe directly.
    /// </summary>
    public class BotHands
    {
        static readonly BrewActionId[] AllButtons =
        {
            BrewActionId.Slice, BrewActionId.Heat, BrewActionId.DropInPot,
            BrewActionId.Pour, BrewActionId.StopPour, BrewActionId.Mix, BrewActionId.Serve
        };

        readonly Lab lab;

        public BotHands(Lab lab)
        {
            this.lab = lab;
        }

        /// <summary>Every click and press the bot made, including the ones that did nothing.</summary>
        public int Clicks { get; private set; }

        public void ResetCount()
        {
            Clicks = 0;
        }

        /// <summary>Clicks a scene object. False when the open book covers the lab, or the tutorial refused the click.</summary>
        public bool Click(IClickable target)
        {
            if (target == null || lab.BookView.IsOpen) return false;
            Clicks++;
            if (!lab.Gate.TryPass(target.Click)) return false;
            target.OnClick();
            return true;
        }

        /// <summary>Clicks an ingredient on the shelf. A locked one has no click area, so it can't be clicked at all.</summary>
        public bool Click(ShelfItem item)
        {
            if (item == null || !item.IsAvailable) return false;
            return Click((IClickable)item);
        }

        /// <summary>The book's X button.</summary>
        public bool CloseBook()
        {
            if (!lab.BookView.IsOpen) return false;
            Clicks++;
            lab.BookView.Close();
            return true;
        }

        /// <summary>Presses the bar button for this action, if the bar shows it now and it isn't greyed out.</summary>
        public bool Press(BrewActionId action)
        {
            Button button = PressableButton(action);
            if (button == null) return false;
            Clicks++;
            button.onClick.Invoke();
            return true;
        }

        /// <summary>The actions whose buttons can be pressed right now.</summary>
        public List<BrewActionId> PressableButtons()
        {
            var pressable = new List<BrewActionId>();
            foreach (BrewActionId action in AllButtons)
            {
                if (PressableButton(action) != null) pressable.Add(action);
            }
            return pressable;
        }

        /// <summary>Picks a level in the level menu (what the menu's level button does) and closes the menu.</summary>
        public bool StartLevel(LevelData level)
        {
            if (!lab.Session.Begin(level)) return false;
            lab.Menu.Close();
            return true;
        }

        /// <summary>Keeps trying to press the button for up to `seconds` of game time (the bar may still be catching up).</summary>
        public IEnumerator PressWhenPossible(BrewActionId action, float seconds, System.Action<bool> done)
        {
            float giveUp = Time.time + seconds;
            while (!Press(action))
            {
                if (Time.time > giveUp)
                {
                    done(false);
                    yield break;
                }
                yield return null;
            }
            done(true);
        }

        /// <summary>
        /// Waits until the click can work (nothing is running, the tutorial allows it) and clicks, for up to `seconds`
        /// of game time - like a player who waits for the arrow instead of clicking blindly.
        /// </summary>
        public IEnumerator ClickWhenPossible(ShelfItem item, float seconds, System.Action<bool> done)
        {
            if (item == null)
            {
                done(false);
                yield break;
            }
            float giveUp = Time.time + seconds;
            while (lab.Runner.IsBusy || !lab.Gate.Allows(item.Click) || !Click(item))
            {
                if (Time.time > giveUp)
                {
                    done(false);
                    yield break;
                }
                yield return null;
            }
            done(true);
        }

        Button PressableButton(BrewActionId action)
        {
            if (lab.BookView.IsOpen) return null;   // the open book covers the bar
            RectTransform rect = lab.Bar.ButtonFor(action);
            if (rect == null) return null;
            // ButtonFor also returns POUR's button while it shows STOP: a press there would be STOP, not POUR
            BrewAction running = lab.Runner.Running;
            if (running != null && running.Button == action && running.StopButton.HasValue) return null;
            Button button = rect.GetComponent<Button>();
            return button != null && button.isActiveAndEnabled && button.IsInteractable() ? button : null;
        }
    }
}

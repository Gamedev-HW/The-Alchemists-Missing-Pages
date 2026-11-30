using System;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// The tutorial's lock on the player's clicks. While it is locked, only the clicks its rule allows reach the game
    /// (WorldPointer asks for scene clicks, ActionBarView for the bar buttons); a refused click raises Refused, so the
    /// tutorial can point at the right thing again. Unlocked, every click is allowed.
    /// </summary>
    public class ClickGate : MonoBehaviour
    {
        Func<PlayerClick, bool> rule;

        /// <summary>The rule changed or its answer may have changed (the tutorial moved on): buttons should check again.</summary>
        public event Action Changed;
        public event Action<PlayerClick> Refused;

        public bool IsLocked => rule != null;

        public void Lock(Func<PlayerClick, bool> allows)
        {
            rule = allows;
            Changed?.Invoke();
        }

        public void Unlock()
        {
            rule = null;
            Changed?.Invoke();
        }

        public void Refresh()
        {
            Changed?.Invoke();
        }

        public bool Allows(PlayerClick click)
        {
            return rule == null || rule(click);
        }

        /// <summary>True when the click may go ahead; otherwise reports it as refused.</summary>
        public bool TryPass(PlayerClick click)
        {
            if (Allows(click)) return true;
            Refused?.Invoke(click);
            return false;
        }
    }
}

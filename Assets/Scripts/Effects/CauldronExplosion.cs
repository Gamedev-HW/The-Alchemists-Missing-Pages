using System.Collections;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// A Law of the Cauldron was broken: the explosion's Particle Systems burst out of the cauldron (a flash, a fireball,
    /// smoke, a shockwave, sparks and drops of the potion), the camera shakes (it listens to Cauldron Exploded),
    /// everything in the cauldron is lost, the student is startled, and the student and the journal name the law,
    /// so the player learns the right order.
    /// </summary>
    public class CauldronExplosion : MonoBehaviour
    {
        [SerializeField] Cauldron cauldron;
        [SerializeField] StudentAnimator student;
        [SerializeField] TextEvent speech;
        [SerializeField] TextEvent journal;
        [Tooltip("Raised as the cauldron blows up (the camera shakes).")]
        [SerializeField] GameEvent cauldronExploded;
        [Tooltip("The name panel shows its 'failed' badge.")]
        [SerializeField] GameEvent potionFailed;

        [Header("Look")]
        [Tooltip("The CauldronExplosion prefab (Assets/Prefabs): its Particle Systems can be tuned in the Inspector.")]
        [SerializeField] ExplosionEffect blastPrefab;
        [Tooltip("Where the blast starts, from the liquid's surface.")]
        [SerializeField] Vector3 offset = Vector3.zero;
        [Tooltip("When the cauldron is emptied, in seconds after the blast - the fireball hides it.")]
        [SerializeField] float emptyAfterSeconds = 0.12f;
        [Tooltip("How long the action waits for the blast before the player can go on. The smoke keeps drifting after.")]
        [SerializeField] float holdSeconds = 1.1f;
        [SerializeField] string startledClip = "wizard_oops";

        [Header("Messages ({0} = the ingredient added, {1} = the law's first ingredient, {2} = its second)")]
        [SerializeField] string saidFormat = "BOOM! {1} has to go in before {2}. The cauldron is empty again.";
        [SerializeField] string journalFormat = "EXPLOSION: {0} after {2}. Law: {1} before {2}.";

        public IEnumerator Play(IngredientData added, OrderRule law)
        {
            if (blastPrefab != null)
            {
                ExplosionEffect blast = Instantiate(blastPrefab, cauldron.SurfacePoint + offset, Quaternion.identity);
                blast.Play(cauldron.Color);   // the drops that fly out are the potion's colour
            }
            cauldronExploded.Raise();
            potionFailed.Raise();
            student.Play(startledClip);

            yield return new WaitForSeconds(emptyAfterSeconds);
            cauldron.Empty();
            string first = law.first != null ? law.first.displayName : "?";
            string second = law.second != null ? law.second.displayName : "?";
            speech.Raise(string.Format(saidFormat, added.displayName, first, second));
            journal.Raise(string.Format(journalFormat, added.displayName, first, second));

            yield return new WaitForSeconds(Mathf.Max(0f, holdSeconds - emptyAfterSeconds));
            yield return student.WaitUntilDone();
            student.Idle();
        }
    }
}

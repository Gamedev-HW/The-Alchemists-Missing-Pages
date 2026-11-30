using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// A one-shot effect made of Unity Particle Systems: this object's system and its children (flash, fireball, smoke,
    /// shockwave, sparks, embers, drops). Plays them all, gives the drops the potion's colour, and removes itself once
    /// the last particle is gone. The prefab is built by "Potion Lab > 2 - Build the Level Scene" and can be tuned in the
    /// Inspector like any Particle System.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class ExplosionEffect : MonoBehaviour
    {
        [Tooltip("Systems whose particles take the potion's colour (the flying drops).")]
        [SerializeField] ParticleSystem[] potionColored = new ParticleSystem[0];
        [Tooltip("How much lighter the lightest drops are than the potion.")]
        [SerializeField, Range(0f, 1f)] float lighterDrops = 0.5f;

        ParticleSystem root;
        bool played;

        void Awake()
        {
            root = GetComponent<ParticleSystem>();
        }

        public void Play(Color potion)
        {
            foreach (ParticleSystem system in potionColored)
            {
                if (system == null) continue;
                ParticleSystem.MainModule main = system.main;
                main.startColor = new ParticleSystem.MinMaxGradient(potion, Color.Lerp(potion, Color.white, lighterDrops));
            }
            root.Play(true);
            played = true;
        }

        void Update()
        {
            if (played && !root.IsAlive(true)) Destroy(gameObject);
        }
    }
}

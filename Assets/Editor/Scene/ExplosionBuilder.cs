using UnityEditor;
using UnityEngine;

namespace PotionLab.EditorTools
{
    /// <summary>
    /// Builds the cauldron explosion as a prefab of Unity Particle Systems (Assets/Prefabs/CauldronExplosion.prefab),
    /// from the art pack's particle sprites (p_glow, p_ember, p_smoke). Each layer is its own child system, so it can be
    /// tuned in the Inspector: a flash, the fireball (a glowing core over a body that cools into smoke), smoke, a flat
    /// shockwave along the rim, sparks, embers and drops of the potion. Sizes are in units; the cauldron is 4.2 wide.
    /// </summary>
    public static class ExplosionBuilder
    {
        const string PrefabPath = "Assets/Prefabs/CauldronExplosion.prefab";
        // above the cauldron's front (43) and the held ingredient (60), below the vignette (90)
        const int SortingOrder = 70;

        static readonly string[] AdditiveShaders = { "Legacy Shaders/Particles/Additive", "Universal Render Pipeline/2D/Sprite-Unlit-Default", "Sprites/Default" };
        static readonly string[] BlendedShaders = { "Universal Render Pipeline/2D/Sprite-Unlit-Default", "Sprites/Default" };

        public static ExplosionEffect Build()
        {
            string materials = AssetFiles.DataFolder + "/Materials";
            Material glow = ParticleMaterial(materials + "/Particle Glow (Additive).mat", "p_glow", true);
            Material ember = ParticleMaterial(materials + "/Particle Ember (Additive).mat", "p_ember", true);
            Material smoke = ParticleMaterial(materials + "/Particle Smoke.mat", "p_smoke", false);
            Material drop = ParticleMaterial(materials + "/Particle Drop.mat", "p_ember", false);

            ParticleSystem flash = Flash(glow);
            Transform root = flash.transform;
            Fireball(root, smoke, glow);
            Smoke(root, smoke);
            Shockwave(root, ember);
            Sparks(root, ember);
            Embers(root, ember);
            ParticleSystem drops = Drops(root, drop);

            var effect = root.gameObject.AddComponent<ExplosionEffect>();
            Wiring.SetArray(effect, "potionColored", new[] { drops });
            AssetFiles.EnsureFolder(ArtFinder.ParentFolder(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab.GetComponent<ExplosionEffect>();
        }

        /// <summary>A white-gold flash that fills the cauldron's mouth for a moment. The root of the prefab.</summary>
        static ParticleSystem Flash(Material material)
        {
            ParticleSystem system = NewSystem("Cauldron Explosion", null, material, SortingOrder + 2);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 0.3f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(5f, 6f);
            main.startColor = new Color(1f, 0.97f, 0.85f);
            Burst(system, 0f, 2);
            SetShape(system, ParticleSystemShapeType.Sphere, 0.1f, 0f);
            SizeOverLifetime(system, 0.4f, 1f);
            ColorOverLifetime(system, Key(0f, new Color(1f, 1f, 0.95f, 1f)), Key(0.4f, new Color(1f, 0.85f, 0.5f, 0.7f)), Key(1f, new Color(1f, 0.6f, 0.3f, 0f)));
            return system;
        }

        /// <summary>The fireball: soft puffs that rise, swell and cool from orange to dark smoke, lit by a glowing core.</summary>
        static void Fireball(Transform root, Material smoke, Material glow)
        {
            ParticleSystem body = NewSystem("Fireball", root, smoke, SortingOrder);
            ParticleSystem.MainModule main = body.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.3f, 2.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.15f;
            Burst(body, 0.02f, 16);
            SetShape(body, ParticleSystemShapeType.Cone, 0.6f, 32f);
            Drag(body, 2.6f);
            Spin(body, 1.2f);
            SizeOverLifetime(body, 0.6f, 1.6f);
            ColorOverLifetime(body,
                Key(0f, new Color(1f, 0.85f, 0.45f, 0.95f)),
                Key(0.3f, new Color(1f, 0.5f, 0.2f, 0.9f)),
                Key(0.6f, new Color(0.55f, 0.22f, 0.25f, 0.75f)),
                Key(1f, new Color(0.22f, 0.18f, 0.26f, 0f)));

            ParticleSystem core = NewSystem("Fireball Glow", root, glow, SortingOrder + 1);
            main = core.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.gravityModifier = -0.25f;
            Burst(core, 0f, 14);
            SetShape(core, ParticleSystemShapeType.Cone, 0.5f, 28f);
            Drag(core, 2.2f);
            SizeOverLifetime(core, 0.7f, 1.3f);
            ColorOverLifetime(core,
                Key(0f, new Color(1f, 1f, 0.85f, 1f)),
                Key(0.35f, new Color(1f, 0.75f, 0.3f, 0.85f)),
                Key(1f, new Color(1f, 0.35f, 0.1f, 0f)));
        }

        /// <summary>Dark purple smoke that rolls up after the fire and slowly fades.</summary>
        static void Smoke(Transform root, Material material)
        {
            ParticleSystem system = NewSystem("Smoke", root, material, SortingOrder - 1);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.12f;
            Burst(system, 0.25f, 10);
            ParticleSystem.ShapeModule shape = SetShape(system, ParticleSystemShapeType.Cone, 0.7f, 25f);
            shape.position = new Vector3(0f, 0.8f, 0f);
            Spin(system, 0.6f);
            SizeOverLifetime(system, 0.8f, 1.8f);
            ColorOverLifetime(system,
                Key(0f, new Color(0.45f, 0.38f, 0.52f, 0f)),
                Key(0.15f, new Color(0.42f, 0.36f, 0.5f, 0.75f)),
                Key(1f, new Color(0.28f, 0.25f, 0.34f, 0f)));
        }

        /// <summary>A ring of short streaks racing out along the rim. Flattened (y = 0.28), so it lies on the cauldron.</summary>
        static void Shockwave(Transform root, Material material)
        {
            ParticleSystem system = NewSystem("Shockwave", root, material, SortingOrder + 3);
            system.transform.localScale = new Vector3(1f, 0.28f, 1f);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;   // so the whole ring stays flat
            main.startLifetime = 0.4f;
            main.startSpeed = 8f;
            main.startSize = 0.35f;
            main.startColor = new Color(1f, 0.94f, 0.75f);
            Burst(system, 0.02f, 56);
            ParticleSystem.ShapeModule shape = SetShape(system, ParticleSystemShapeType.Circle, 0.4f, 0f);
            shape.radiusThickness = 0f;   // from the edge, straight outwards
            shape.rotation = Vector3.zero;
            Drag(system, 4f);
            Stretch(system, 0.05f, 1.5f);
            ColorOverLifetime(system, Key(0f, new Color(1f, 0.95f, 0.8f, 1f)), Key(1f, new Color(1f, 0.7f, 0.4f, 0f)));
        }

        /// <summary>Bright sparks flying out in every upward direction and falling back.</summary>
        static void Sparks(Transform root, Material material)
        {
            ParticleSystem system = NewSystem("Sparks", root, material, SortingOrder + 4);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.65f, 0.25f));
            main.gravityModifier = 0.8f;
            Burst(system, 0f, 32);
            SetShape(system, ParticleSystemShapeType.Cone, 0.4f, 80f);
            Drag(system, 1.5f);
            Stretch(system, 0.04f, 1.2f);
            ColorOverLifetime(system, Key(0f, Color.white), Key(0.7f, new Color(1f, 1f, 1f, 0.8f)), Key(1f, new Color(1f, 1f, 1f, 0f)));
        }

        /// <summary>Glowing embers that drift up and flicker out after the blast.</summary>
        static void Embers(Transform root, Material material)
        {
            ParticleSystem system = NewSystem("Embers", root, material, SortingOrder + 4);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.45f, 0.15f));
            main.gravityModifier = -0.25f;
            Burst(system, 0.2f, 26);
            ParticleSystem.ShapeModule shape = SetShape(system, ParticleSystemShapeType.Cone, 1f, 40f);
            shape.position = new Vector3(0f, 0.6f, 0f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 1.2f;
            noise.scrollSpeed = 0.6f;
            ColorOverLifetime(system, Key(0f, new Color(1f, 1f, 1f, 0f)), Key(0.15f, Color.white), Key(1f, new Color(1f, 1f, 1f, 0f)));
        }

        /// <summary>Drops of the potion splashing out and falling. Their colour is set to the potion's when the blast plays.</summary>
        static ParticleSystem Drops(Transform root, Material material)
        {
            ParticleSystem system = NewSystem("Potion Drops", root, material, SortingOrder + 5);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 8.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.6f, 1f), new Color(0.85f, 0.8f, 1f));
            main.gravityModifier = 2.2f;
            Burst(system, 0.03f, 20);
            SetShape(system, ParticleSystemShapeType.Cone, 0.6f, 55f);
            Stretch(system, 0.03f, 1f);
            ColorOverLifetime(system, Key(0f, Color.white), Key(0.75f, Color.white), Key(1f, new Color(1f, 1f, 1f, 0f)));
            return system;
        }

        // ---- helpers: one Particle System module at a time ----

        /// <summary>A one-shot system that only plays when the effect is played (never on its own, never looping).</summary>
        static ParticleSystem NewSystem(string name, Transform parent, Material material, int sortingOrder)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // the duration can't change while it plays

            ParticleSystem.MainModule main = system.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 200;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return system;
        }

        static void Burst(ParticleSystem system, float time, short count)
        {
            system.emission.SetBursts(new[] { new ParticleSystem.Burst(time, count) });
        }

        /// <summary>Cones point up (a cone points along +Z until it is turned), out of the cauldron.</summary>
        static ParticleSystem.ShapeModule SetShape(ParticleSystem system, ParticleSystemShapeType type, float radius, float angle)
        {
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = type;
            shape.radius = radius;
            shape.angle = angle;
            shape.rotation = type == ParticleSystemShapeType.Cone ? new Vector3(-90f, 0f, 0f) : Vector3.zero;
            return shape;
        }

        /// <summary>Slows the particles down like air would. The speed limit itself is left out of the way.</summary>
        static void Drag(ParticleSystem system, float drag)
        {
            ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100f;
            limit.dampen = 0f;
            limit.drag = drag;
        }

        static void Spin(ParticleSystem system, float radiansPerSecond)
        {
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-radiansPerSecond, radiansPerSecond);
        }

        static void SizeOverLifetime(ParticleSystem system, float start, float end)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, start, 1f, end));
        }

        static void ColorOverLifetime(ParticleSystem system, params GradientColorKey[] keys)
        {
            var alphas = new GradientAlphaKey[keys.Length];
            var colors = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                colors[i] = new GradientColorKey(new Color(keys[i].color.r, keys[i].color.g, keys[i].color.b), keys[i].time);
                alphas[i] = new GradientAlphaKey(keys[i].color.a, keys[i].time);
            }
            var gradient = new Gradient();
            gradient.SetKeys(colors, alphas);
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        /// <summary>A colour key that keeps its alpha too (ColorOverLifetime splits it into colour and alpha keys).</summary>
        static GradientColorKey Key(float time, Color color)
        {
            return new GradientColorKey(color, time);
        }

        /// <summary>Particles drawn stretched along their movement: streaks instead of dots.</summary>
        static void Stretch(ParticleSystem system, float velocityScale, float lengthScale)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = velocityScale;
            renderer.lengthScale = lengthScale;
        }

        /// <summary>
        /// A material for one particle sprite: additive (it glows, for fire and sparks) or blended (smoke, drops).
        /// Uses the first shader on the list that the project has.
        /// </summary>
        static Material ParticleMaterial(string path, string texture, bool additive)
        {
            Shader shader = FirstShader(additive ? AdditiveShaders : BlendedShaders);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                AssetFiles.EnsureFolder(ArtFinder.ParentFolder(path));
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            string texturePath = ArtFinder.FindTexture(texture);
            material.mainTexture = texturePath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) : null;
            if (material.mainTexture == null) Debug.LogWarning("[Potion Lab] Particle sprite not found: " + texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Shader FirstShader(string[] names)
        {
            foreach (string shaderName in names)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader != null) return shader;
            }
            Debug.LogWarning("[Potion Lab] None of these shaders exist: " + string.Join(", ", names) + ". Using Sprites/Default.");
            return Shader.Find("Sprites/Default");
        }
    }
}

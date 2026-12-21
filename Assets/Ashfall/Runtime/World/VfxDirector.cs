using System.Collections.Generic;
using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Pooled particle bursts for readable prototype combat feedback. Replace materials/art before release.</summary>
    public sealed class VfxDirector : MonoBehaviour
    {
        sealed class BurstPool
        {
            public readonly List<ParticleSystem> systems = new List<ParticleSystem>();
            public Color color;
            public int particles;
            public float size;
            public float speed;
            public float lifetime;
            public int cursor;
        }

        readonly Dictionary<string, BurstPool> pools = new Dictionary<string, BurstPool>();

        public void Initialize()
        {
            CreatePool("impact", 10, new Color(1f, 0.58f, 0.2f, 0.95f), 10, 0.11f, 3.2f, 0.34f);
            CreatePool("death", 8, new Color(0.72f, 0.2f, 0.11f, 0.92f), 28, 0.18f, 2.8f, 0.62f);
            CreatePool("pickup", 6, new Color(0.35f, 0.85f, 1f, 0.95f), 10, 0.08f, 1.4f, 0.42f);
            CreatePool("surge", 2, new Color(0.92f, 0.38f, 0.18f, 0.72f), 70, 0.2f, 5.3f, 1.45f);
            CreatePool("boss", 2, new Color(1f, 0.24f, 0.07f, 0.95f), 100, 0.24f, 6.2f, 1.65f);
        }

        void CreatePool(string id, int count, Color color, int particles, float size, float speed, float lifetime)
        {
            BurstPool pool = new BurstPool { color = color, particles = particles, size = size, speed = speed, lifetime = lifetime };
            for (int i = 0; i < count; i++)
            {
                GameObject host = new GameObject("VFX pool — " + id + " " + (i + 1));
                host.transform.SetParent(transform, false);
                ParticleSystem system = host.AddComponent<ParticleSystem>();
                system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.playOnAwake = false; main.loop = false; main.duration = lifetime;
                main.startLifetime = lifetime; main.startSpeed = speed; main.startSize = size;
                main.startColor = color; main.maxParticles = Verge.Eco?particles/2:particles;
                main.useUnscaledTime = id=="boss";
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = id == "surge" ? -0.08f : 0.15f;
                var emission = system.emission; emission.enabled = false;
                var shape = system.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.12f;
                var colorOverLifetime = system.colorOverLifetime; colorOverLifetime.enabled = true;
                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.Lerp(color, Color.black, 0.35f), 1f) },
                    new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
                colorOverLifetime.color = gradient;
                var sizeOverLifetime = system.sizeOverLifetime; sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0.15f)));
                ParticleSystemRenderer renderer = host.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial=Verge.Ink("glow");
                renderer.renderMode = id=="impact" || id=="boss" ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
                renderer.lengthScale=3;renderer.velocityScale=.05f;main.startSize=size*1.8f;
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                pool.systems.Add(system);
            }
            pools[id] = pool;
        }

        public void Impact(Vector3 position) => Burst("impact", position, 0.75f);
        public void EnemyDeath(Vector3 position) => Burst("death", position, 1f);
        public void Pickup(Vector3 position) => Burst("pickup", position, 0.65f);
        public void Surge(Vector3 position) => Burst("surge", position, 1.1f);
        public void Boss(Vector3 position) => Burst("boss", position, 1.2f);

        void Burst(string id, Vector3 position, float intensity)
        {
            if (!pools.TryGetValue(id, out BurstPool pool) || pool.systems.Count == 0) return;
            ParticleSystem system = null;
            for (int i = 0; i < pool.systems.Count; i++)
            {
                int index = (pool.cursor + i) % pool.systems.Count;
                if (!pool.systems[index].isPlaying) { system = pool.systems[index]; pool.cursor = (index + 1) % pool.systems.Count; break; }
            }
            if (system == null)
            {
                system = pool.systems[pool.cursor];
                pool.cursor = (pool.cursor + 1) % pool.systems.Count;
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            system.transform.position = position;
            system.transform.rotation = Random.rotationUniform;
            system.Play(true);
            system.Emit(Mathf.Max(1, Mathf.RoundToInt(pool.particles * Mathf.Clamp(intensity, 0.2f, 1.5f))));
        }
    }
}

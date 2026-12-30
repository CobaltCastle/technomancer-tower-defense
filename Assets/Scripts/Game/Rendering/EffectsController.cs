using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>
    /// All transient combat effects, rendered with four shared, pooled particle systems
    /// (shards, glows, rings, sparks). Emitting is allocation free and keeps draw calls constant
    /// no matter how many effects are active.
    /// </summary>
    public sealed class EffectsController : MonoBehaviour
    {
        private ParticleSystem _shards, _glows, _rings, _sparks;
        private ParticleSystem.EmitParams _p;
        /// <summary>Launch speed per unit of distance that a spark covers before drag stops it.</summary>
        private const float SparkSpeed = 4f;

        public void Init()
        {
            _shards = CreateSystem("Shards", MaterialLibrary.ParticleShard, 1200, true);
            _glows = CreateSystem("Glows", MaterialLibrary.ParticleDot, 600, false);
            _rings = CreateSystem("Rings", MaterialLibrary.ParticleRing, 200, false, growing: true);
            _sparks = CreateSystem("Sparks", MaterialLibrary.ParticleSpark, 3000, false);
            var drag = _sparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 0f;
            drag.dampen = 0.12f;
            // Sparks stay bright and keep their size while they drift, then fade out quickly.
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var sparkColor = _sparks.colorOverLifetime;
            sparkColor.color = new ParticleSystem.MinMaxGradient(fade);
            var sparkSize = _sparks.sizeOverLifetime;
            sparkSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.7f));
            _p = new ParticleSystem.EmitParams();
        }

        private ParticleSystem CreateSystem(string name, Material mat, int max, bool stretch, bool growing = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 10f;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 0.5f;
            main.startSize = 0.2f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.useUnscaledTime = false;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = growing
                ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f))
                : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = SortOrder.Particles;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 1.5f;
            }
            else r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            return ps;
        }

        private void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color color)
        {
            _p.position = pos;
            _p.velocity = vel;
            _p.startSize = size;
            _p.startLifetime = life;
            _p.startColor = color;
            _p.applyShapeToPosition = false;
            ps.Emit(_p, 1);
        }

        /// <summary>
        /// A burst of small square sparks of varying brightness that scatter over a disc, slow down and fade.
        /// They come to rest between <paramref name="inner"/> and <paramref name="outer"/> from the centre.
        /// </summary>
        private void Sparks(Vec2 at, Color color, float inner, float outer, float size, int count)
        {
            Vector3 p = at.ToV3();
            for (int i = 0; i < count; i++)
            {
                // The square root spreads the sparks evenly over the disc instead of bunching them in the middle.
                float angle = Random.value * Mathf.PI * 2f;
                float speed = Mathf.Sqrt(Mathf.Lerp(inner * inner, outer * outer, Random.value)) * SparkSpeed;
                float brightness = Random.Range(0.35f, 1f);
                Emit(_sparks, p, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed, size * Random.Range(0.8f, 1.2f),
                    Random.Range(0.6f, 1.2f), new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1f));
            }
        }

        /// <summary>The enemy bursts into blue sparks; bigger enemies make bigger bursts.</summary>
        public void EnemyDeath(Vec2 at, float radius, int sparkCount) =>
            Sparks(at, Palette.EnemySparks.ToColor(), 0f, 0.9f + 3.5f * radius, 0.07f, sparkCount);

        public void Impact(Vec2 at, Color color, float aoeRadius)
        {
            Vector3 p = at.ToV3();
            if (aoeRadius > 0f)
            {
                Emit(_rings, p, Vector3.zero, aoeRadius * 2f / 0.86f, 0.3f, color);
                Emit(_glows, p, Vector3.zero, aoeRadius * 2.2f, 0.22f, color.WithAlpha(0.7f));
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f);
                    Emit(_shards, p, new Vector3(d.x, d.y, 0f), 0.06f, 0.25f, color.Whiten(0.3f));
                }
            }
            else
            {
                Emit(_glows, p, Vector3.zero, 0.35f, 0.12f, color.WithAlpha(0.8f));
                Vector2 d = Random.insideUnitCircle * 1.5f;
                Emit(_shards, p, new Vector3(d.x, d.y, 0f), 0.05f, 0.15f, color.Whiten(0.5f));
            }
        }

        public void Pulse(Vec2 at, Color color, float radius)
        {
            Emit(_rings, at.ToV3(), Vector3.zero, radius * 2f / 0.86f, 0.4f, color.WithAlpha(0.9f));
            Emit(_glows, at.ToV3(), Vector3.zero, radius * 1.2f, 0.2f, color.WithAlpha(0.35f));
        }

        public void Muzzle(Vec2 at, Color color, float size)
        {
            Emit(_glows, at.ToV3(), Vector3.zero, size, 0.08f, color.Whiten(0.3f).WithAlpha(0.9f));
        }

        public void Build(Vec2 at, Color color, float radius)
        {
            Emit(_rings, at.ToV3(), Vector3.zero, radius * 5f, 0.45f, color);
            Emit(_glows, at.ToV3(), Vector3.zero, radius * 3f, 0.3f, color.WithAlpha(0.6f));
        }

        public void Upgrade(Vec2 at, Color color, float radius)
        {
            for (int i = 0; i < 3; i++)
                Emit(_rings, at.ToV3(), Vector3.zero, radius * (3f + i * 1.6f), 0.35f + i * 0.12f, color.Whiten(0.3f * i));
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                Emit(_shards, at.ToV3(), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 1.8f, 0.07f, 0.45f, color.Whiten(0.5f));
            }
        }

        /// <summary>An enemy reached the core: red sparks burst out of it.</summary>
        public void Escape(Vec2 at)
        {
            Color c = Palette.CoreSparks.ToColor();
            Sparks(at, c, 0.9f, 2.7f, 0.1f, 110);
            Emit(_glows, at.ToV3(), Vector3.zero, 2.6f, 0.35f, c.WithAlpha(0.7f));
        }

        public void WaveStart(Vec2 at)
        {
            Color c = Palette.Wave.ToColor();
            for (int i = 0; i < 3; i++) Emit(_rings, at.ToV3(), Vector3.zero, 2f + i * 1.5f, 0.5f + i * 0.15f, c.WithAlpha(0.8f - i * 0.2f));
        }

        public void ClearAll()
        {
            _shards.Clear();
            _glows.Clear();
            _rings.Clear();
            _sparks.Clear();
        }
    }
}

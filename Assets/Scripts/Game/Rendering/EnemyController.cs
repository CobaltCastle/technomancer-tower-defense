using System.Collections.Generic;
using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>
    /// Presentation of one enemy: a squirming scribble per type, health bar,
    /// and the effects of Thumpers (a change of color, or lightning) and burns (fire). Pooled by <see cref="BattlefieldView"/>.
    /// </summary>
    public sealed class EnemyController : MonoBehaviour
    {
        private MeshRenderer _body, _barBack, _barFill, _shock, _fireBack, _fireFront;
        // One bolt per Tesla Tower that is zapping this enemy, created when first needed.
        private readonly List<MeshRenderer> _bolts = new List<MeshRenderer>();
        private Mesh[] _frames;
        private Enemy _enemy;
        private float _spin, _flip, _loopOffset;
        private const float BarWidth = 0.58f;
        private const float BarHeight = 0.08f;
        /// <summary>How long a Tesla Tower's bolt stays visible after each pulse, and how often lightning changes its shape.</summary>
        private const float BoltSeconds = 0.4f, LightningStep = 0.07f;
        private MaterialPropertyBlock _mpb;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public Enemy Enemy => _enemy;

        public static EnemyController Create(Transform parent)
        {
            var go = new GameObject("Enemy");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<EnemyController>();
            c._body = MeshObject.Create("Body", go.transform, null, MaterialLibrary.Alpha, SortOrder.Enemy);
            c._barBack = MeshObject.Create("BarBack", go.transform, QuadMeshes.Get(new Color(1f, 1f, 1f, 0.18f)), MaterialLibrary.Alpha, SortOrder.EnemyBar);
            c._barFill = MeshObject.Create("BarFill", go.transform, null, MaterialLibrary.Additive, SortOrder.EnemyBar + 1);
            // The enemy stands inside its fire, between the flames behind it and those in front.
            c._fireBack = MeshObject.Create("FireBack", go.transform, null, MaterialLibrary.Additive, SortOrder.Enemy - 1);
            c._fireFront = MeshObject.Create("FireFront", go.transform, null, MaterialLibrary.Alpha, SortOrder.EnemyFire);
            c._shock = MeshObject.Create("Shock", go.transform, null, MaterialLibrary.Additive, SortOrder.EnemyShock);
            c._mpb = new MaterialPropertyBlock();
            return c;
        }

        public void Bind(Enemy e)
        {
            _enemy = e;
            Color color = Palette.ForEnemy(e.Type).ToColor();
            float r = e.Radius;
            _frames = EnemyMeshes.Frames(e.Type, r);
            MeshObject.SetMesh(_barFill, QuadMeshes.Get(color.WithAlpha(0.95f)));
            // A turn, a mirror image and a place in the loop of its own, so that no two enemies look the same.
            _spin = Random.value * 360f;
            // The Armored's blocks stay nearly upright, so that they read as blocks.
            if (e.Type == EnemyType.Armored) _spin = Random.Range(0, 4) * 90f + Random.Range(-10f, 10f);
            _flip = Random.value < 0.5f ? -1f : 1f;
            _loopOffset = Random.value;
            float barY = r + 0.16f;
            _barBack.transform.localPosition = new Vector3(-BarWidth * 0.5f, barY, 0f);
            _barBack.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
            _barFill.transform.localPosition = new Vector3(-BarWidth * 0.5f, barY, 0f);
            _shock.transform.localScale = new Vector3(r, r, 1f);
            _fireBack.transform.localScale = _fireFront.transform.localScale = new Vector3(r, r, 1f);
            gameObject.SetActive(true);
            Sync(Time.time);
        }

        public void Unbind()
        {
            _enemy = null;
            gameObject.SetActive(false);
        }

        public void Sync(float time)
        {
            var e = _enemy;
            if (e == null) return;
            transform.position = e.Position.ToV3();

            float wobble = Mathf.Sin(time * 7f + e.Id * 1.3f);
            // Scouts trail their spikes behind them. The others have no front.
            float rot = e.Type == EnemyType.Scout ? e.Direction.AngleDegrees + wobble * 6f : _spin + wobble * 4f;
            _body.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            float pulse = 1f + 0.04f * wobble;
            _body.transform.localScale = new Vector3(pulse, pulse * _flip, 1f);
            float loop = time / EnemyScribbles.LoopSeconds + _loopOffset;
            int frame = (int)((loop - (int)loop) * EnemyScribbles.FrameCount) % EnemyScribbles.FrameCount;
            MeshObject.SetMesh(_body, EnemyMeshes.Get(_frames, e.Type, e.Radius, frame));

            bool damaged = e.Health < e.MaxHealth;
            if (_barBack.enabled != damaged) { _barBack.enabled = damaged; _barFill.enabled = damaged; }
            if (damaged) _barFill.transform.localScale = new Vector3(BarWidth * Mathf.Clamp01(e.HealthFraction), BarHeight, 1f);

            SetTint(_body, EnemyMeshes.Tint(Palette.ForEnemy(e).ToColor()));
            SyncLightning(time);

            bool burning = e.IsBurning;
            if (_fireBack.enabled != burning) _fireBack.enabled = _fireFront.enabled = burning;
            if (!burning) return;
            float fire = time / StatusEffects.FireLoopSeconds + _loopOffset;
            MeshObject.SetMesh(_fireBack, EffectMeshes.Fire(fire, false));
            MeshObject.SetMesh(_fireFront, EffectMeshes.Fire(fire, true));
        }

        private void SyncLightning(float time)
        {
            var e = _enemy;
            int step = (int)(time / LightningStep) + e.Id * 5;
            int bolts = 0;
            bool shocked = false;
            for (int i = 0; i < e.SlowCount; i++)
            {
                var tower = e.SlowSource(i);
                if (tower == null || tower.Specialization != Specialization.PathB) continue;
                shocked = true;
                float age = tower.TimeSinceFire / BoltSeconds;
                if (age >= 1f) continue;
                if (bolts == _bolts.Count) _bolts.Add(MeshObject.Create("Bolt", transform, null, MaterialLibrary.Additive, SortOrder.Bolt));
                var bolt = _bolts[bolts++];
                Vec2 reach = e.Position - tower.Position;
                MeshObject.SetMesh(bolt, EffectMeshes.Bolt(step + i * 3));
                bolt.transform.localPosition = (-reach).ToV3();
                bolt.transform.localRotation = Quaternion.Euler(0f, 0f, reach.AngleDegrees);
                bolt.transform.localScale = new Vector3(reach.Magnitude / EffectMeshes.BoltLength, step % 2 == 0 ? 1f : -1f, 1f);
                SetTint(bolt, new Color(1f, 1f, 1f, 1f - age * age));
                bolt.enabled = true;
            }
            for (int i = bolts; i < _bolts.Count; i++) _bolts[i].enabled = false;

            if (_shock.enabled != shocked) _shock.enabled = shocked;
            if (!shocked) return;
            MeshObject.SetMesh(_shock, EffectMeshes.Shock(step));
            _shock.transform.localRotation = Quaternion.Euler(0f, 0f, step * 77f % 360f);
        }

        private void SetTint(MeshRenderer r, Color color)
        {
            _mpb.SetColor(ColorId, color);
            r.SetPropertyBlock(_mpb);
        }
    }

    /// <summary>Meshes of lightning and fire, built when first shown and shared by all enemies.</summary>
    internal static class EffectMeshes
    {
        /// <summary>Bolts are drawn at this length and then stretched to reach the enemy, so that their lines keep an even width.</summary>
        public const float BoltLength = 1.3f;
        private static readonly Mesh[] Bolts = new Mesh[StatusEffects.LightningVariants], Shocks = new Mesh[StatusEffects.LightningVariants];
        private static readonly Mesh[] FiresBehind = new Mesh[StatusEffects.FireFrames], FiresInFront = new Mesh[StatusEffects.FireFrames];
        private static readonly NeonMeshBuilder Builder = new NeonMeshBuilder();

        public static Mesh Bolt(int step)
        {
            int i = step % Bolts.Length;
            return Bolts[i] != null ? Bolts[i] : Bolts[i] = Lightning(StatusEffects.Bolt(i), BoltLength, 0.028f, 0.1f);
        }

        /// <summary>For an enemy of radius 1.</summary>
        public static Mesh Shock(int step)
        {
            int i = step % Shocks.Length;
            return Shocks[i] != null ? Shocks[i] : Shocks[i] = Lightning(StatusEffects.Shock(i), 1f, 0.07f, 0.2f);
        }

        private static Mesh Lightning(ShapeDef shape, float scale, float lineWidth, float glowWidth)
        {
            Builder.Clear();
            Builder.AddShape(shape, Vector2.zero, scale, 0f, Palette.Lightning.ToColor(), lineWidth, glowWidth, 0.2f, 0.4f);
            return Finish("Lightning");
        }

        /// <summary>The flames behind or in front of an enemy of radius 1. One loop is 1 long.</summary>
        public static Mesh Fire(float loop, bool inFront)
        {
            var frames = inFront ? FiresInFront : FiresBehind;
            int i = (int)((loop - (int)loop) * frames.Length) % frames.Length;
            if (frames[i] != null) return frames[i];
            Color orange = Palette.Burn.ToColor();
            Color hot = new Color(1f, 0.74f, 0.16f), ember = new Color(1f, 0.3f, 0f);
            Builder.Clear();
            // The fire lights up the ground and the air behind the enemy.
            if (!inFront) Builder.AddBlur(new Vector2(0f, 0.15f), new Vector2(0f, 1f), 2f, 1.3f, 1.6f, orange.WithAlpha(0.4f), ember);
            foreach (var flame in StatusEffects.Fire(i))
            {
                if (flame.depth > 0f != inFront) continue;
                // Each flame is three see-through shells, one inside the other, so that it is densest in the middle like a round body.
                // Flames further back are dimmer and redder.
                float near = 0.5f + 0.5f * flame.depth;
                Color outer = Color.Lerp(ember, orange, near), inner = Color.Lerp(orange, hot, near);
                Builder.AddFlame(flame, 1f, 1.7f, outer, ember, 0.22f);
                Builder.AddFlame(flame, 1f, 1.05f, orange, ember, 0.3f);
                Builder.AddFlame(flame, 1f, 0.5f, inner, orange, 0.35f + 0.4f * near);
            }
            return frames[i] = Finish("Fire");
        }

        private static Mesh Finish(string name)
        {
            var mesh = Builder.ToMesh(null, name);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    /// <summary>
    /// Meshes of the enemy scribbles. Each frame is built when it is first shown, then shared by all enemies of the type.
    /// They are white, and every enemy tints them in its current color.
    /// </summary>
    internal static class EnemyMeshes
    {
        private static readonly Mesh[][] ByType = new Mesh[EnumMeta.EnemyTypeCount][];
        private static readonly float[] Radius = new float[EnumMeta.EnemyTypeCount];
        private static readonly NeonMeshBuilder Builder = new NeonMeshBuilder();

        private const float Whiteness = 0.18f;

        public static Color Tint(Color color) => color.Whiten(Whiteness);

        public static Mesh[] Frames(EnemyType type, float radius)
        {
            int i = (int)type;
            if (ByType[i] == null || Radius[i] != radius)
            {
                ByType[i] = new Mesh[EnemyScribbles.FrameCount];
                Radius[i] = radius;
            }
            return ByType[i];
        }

        public static Mesh Get(Mesh[] frames, EnemyType type, float radius, int frame)
        {
            if (frames[frame] != null) return frames[frame];
            return frames[frame] = Build(type, frame, radius, 0.047f, 0.08f, Color.white);
        }

        /// <summary>
        /// Needs <see cref="MaterialLibrary.Alpha"/>: with additive blending, the many crossings would add up to white and
        /// lose the enemy's color.
        /// </summary>
        public static Mesh Build(EnemyType type, int frame, float radius, float lineWidth, float glowWidth, Color color)
        {
            color = color.WithAlpha(0.8f);
            Builder.Clear();
            Builder.AddShape(EnemyScribbles.Frame(type, frame), Vector2.zero, radius, 0f, color, lineWidth, glowWidth, Whiteness, 0.22f);
            var mesh = Builder.ToMesh(null, "Scribble");
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

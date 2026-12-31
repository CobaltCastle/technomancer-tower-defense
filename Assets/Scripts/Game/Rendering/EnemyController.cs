using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>
    /// Presentation of one enemy: a squirming scribble per type, health bar,
    /// and slow and burn indicators. Pooled by <see cref="BattlefieldView"/>.
    /// </summary>
    public sealed class EnemyController : MonoBehaviour
    {
        private MeshRenderer _body, _barBack, _barFill, _slowRing, _burnRing;
        private Mesh[] _frames;
        private Enemy _enemy;
        private float _spin, _flip, _loopOffset;
        private const float BarWidth = 0.58f;
        private const float BarHeight = 0.08f;

        public Enemy Enemy => _enemy;

        public static EnemyController Create(Transform parent)
        {
            var go = new GameObject("Enemy");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<EnemyController>();
            c._body = MeshObject.Create("Body", go.transform, null, MaterialLibrary.Alpha, SortOrder.Enemy);
            c._barBack = MeshObject.Create("BarBack", go.transform, QuadMeshes.Get(new Color(1f, 1f, 1f, 0.18f)), MaterialLibrary.Alpha, SortOrder.EnemyBar);
            c._barFill = MeshObject.Create("BarFill", go.transform, null, MaterialLibrary.Additive, SortOrder.EnemyBar + 1);
            c._slowRing = MeshObject.Create("Slow", go.transform, ShapeMeshCache.Get(ShapeId.RingThin, Palette.Thumper.ToColor().WithAlpha(0.7f), 1f, 0.03f, 0.06f), MaterialLibrary.Additive, SortOrder.Enemy - 1);
            c._burnRing = MeshObject.Create("Burn", go.transform, ShapeMeshCache.Get(ShapeId.RingThin, Palette.Burn.ToColor().WithAlpha(0.8f), 1f, 0.05f, 0.14f), MaterialLibrary.Additive, SortOrder.Enemy - 1);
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
            _flip = Random.value < 0.5f ? -1f : 1f;
            _loopOffset = Random.value;
            float barY = r + 0.16f;
            _barBack.transform.localPosition = new Vector3(-BarWidth * 0.5f, barY, 0f);
            _barBack.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
            _barFill.transform.localPosition = new Vector3(-BarWidth * 0.5f, barY, 0f);
            _slowRing.transform.localScale = new Vector3(r * 1.5f, r * 1.5f, 1f);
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

            bool slowed = e.IsSlowed;
            if (_slowRing.enabled != slowed) _slowRing.enabled = slowed;
            if (slowed) _slowRing.transform.localRotation = Quaternion.Euler(0f, 0f, -time * 120f);

            bool burning = e.IsBurning;
            if (_burnRing.enabled != burning) _burnRing.enabled = burning;
            if (burning)
            {
                float flicker = e.Radius * (1.2f + 0.12f * Mathf.Sin(time * 19f + e.Id));
                _burnRing.transform.localScale = new Vector3(flicker, flicker, 1f);
            }
        }
    }

    /// <summary>Meshes of the enemy scribbles. Each frame is built when it is first shown, then shared by all enemies of the type.</summary>
    internal static class EnemyMeshes
    {
        private static readonly Mesh[][] ByType = new Mesh[EnumMeta.EnemyTypeCount][];
        private static readonly float[] Radius = new float[EnumMeta.EnemyTypeCount];
        private static readonly NeonMeshBuilder Builder = new NeonMeshBuilder();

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
            return frames[frame] = Build(type, frame, radius, 0.047f, 0.08f);
        }

        /// <summary>
        /// Needs <see cref="MaterialLibrary.Alpha"/>: with additive blending, the many crossings would add up to white and
        /// lose the enemy's color.
        /// </summary>
        public static Mesh Build(EnemyType type, int frame, float radius, float lineWidth, float glowWidth)
        {
            Color color = Palette.ForEnemy(type).ToColor().WithAlpha(0.8f);
            Builder.Clear();
            Builder.AddShape(EnemyScribbles.Frame(type, frame), Vector2.zero, radius, 0f, color, lineWidth, glowWidth, 0.18f, 0.22f);
            var mesh = Builder.ToMesh(null, "Scribble");
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

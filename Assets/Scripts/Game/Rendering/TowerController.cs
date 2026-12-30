using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>
    /// Presentation of a tower: summoning-circle base, rotating glyph ring, a type-specific head
    /// (a constellation that gains stars with each level) that turns toward its target with firing recoil,
    /// specialisation emblems that orbit the base, range ring and the laser beam.
    /// </summary>
    public sealed class TowerController : MonoBehaviour
    {
        private Tower _tower;
        private MapSettings _map;
        private MeshRenderer _base, _glyph, _head, _emblem, _range, _select;
        // One glow and one core line per beam; a laser fires one beam per level.
        private LineRenderer[] _beamGlows, _beamCores;
        private Color _color;
        private float _glyphAngle, _headSpin;
        private bool _selected, _showRange;
        private MaterialPropertyBlock _mpb;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public Tower Tower => _tower;

        /// <summary>Line widths and recoil below are tuned for a tower of this radius and grow with the tower.</summary>
        private const float DesignRadius = 0.281f;
        public static float StrokeScale(float towerRadius) => towerRadius / DesignRadius;
        private float _k = 1f;

        public static TowerController Create(Transform parent, Tower t, MapSettings map)
        {
            var go = new GameObject("Tower " + t.Type);
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<TowerController>();
            c.Init(t, map);
            return c;
        }

        private void Init(Tower t, MapSettings map)
        {
            _tower = t;
            _map = map;
            _mpb = new MaterialPropertyBlock();
            _color = Palette.ForTower(t.Type).ToColor();
            float r = map.towerRadius;
            _k = StrokeScale(r);
            transform.position = t.Position.ToV3();
            _base = MeshObject.Create("Base", transform, ShapeMeshCache.Get(ShapeId.TowerBase, _color.WithAlpha(0.85f), r, 0.02f * _k, 0.054f * _k, 0.2f), MaterialLibrary.Additive, SortOrder.TowerBase);
            _glyph = MeshObject.Create("Glyph", transform, ShapeMeshCache.Get(ShapeId.TowerGlyphRing, _color.WithAlpha(0.55f), r, 0.017f * _k, 0.04f * _k, 0.1f), MaterialLibrary.Additive, SortOrder.TowerBase + 1);
            _head = MeshObject.Create("Head", transform, null, MaterialLibrary.Additive, SortOrder.TowerHead);
            _emblem = MeshObject.Create("Emblem", transform, null, MaterialLibrary.Additive, SortOrder.TowerHead + 1);
            _range = MeshObject.Create("Range", transform, null, MaterialLibrary.Additive, SortOrder.Range);
            _select = MeshObject.Create("Select", transform, ShapeMeshCache.Get(ShapeId.PortalEntrance, Palette.White.ToColor().WithAlpha(0.7f), r * 1.35f, 0.016f * _k, 0.04f * _k), MaterialLibrary.Additive, SortOrder.Range + 1);
            _select.enabled = false;
            _range.enabled = false;

            if (t.Mode == AttackMode.Beam)
            {
                _beamGlows = new LineRenderer[UpgradeManager.MaxLevel];
                _beamCores = new LineRenderer[UpgradeManager.MaxLevel];
                for (int i = 0; i < _beamGlows.Length; i++)
                {
                    _beamGlows[i] = CreateBeam("BeamGlow", SortOrder.Beam);
                    _beamCores[i] = CreateBeam("BeamCore", SortOrder.Beam + 1);
                }
            }
            Refresh();
        }

        private LineRenderer CreateBeam(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = MaterialLibrary.Additive;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.numCapVertices = 4;
            lr.sortingOrder = order;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        /// <summary>Rebuilds visuals that depend on level, specialisation or range.</summary>
        public void Refresh()
        {
            float r = _map.towerRadius;
            var t = _tower;
            if (t.Specialization == Specialization.None) _emblem.enabled = false;
            else
            {
                _emblem.enabled = true;
                ShapeId id = t.Specialization == Specialization.PathA ? ShapeId.EmblemPathA : ShapeId.EmblemPathB;
                Color c = t.Specialization == Specialization.PathA ? _color.Whiten(0.45f) : _color;
                MeshObject.SetMesh(_emblem, ShapeMeshCache.Get(id, c, r * (t.Level >= 3 ? 1.08f : 1f), (t.Level >= 3 ? 0.024f : 0.02f) * _k, 0.028f * _k, 0.4f, 0.7f));
            }
            MeshObject.SetMesh(_head, ShapeMeshCache.Get(ShapeLibrary.HeadFor(t.Type, t.Level), _color, r, 0.027f * _k, 0.032f * _k, 0.2f, 0.35f));
            MeshObject.SetMesh(_range, ShapeMeshCache.Get(ShapeId.RingThin, Palette.White.ToColor().WithAlpha(0.45f), t.Stats.range, 0.025f, 0.08f, 0.3f, 0.4f));
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            _select.enabled = selected;
            UpdateRangeVisibility();
        }

        public void SetShowRange(bool show)
        {
            _showRange = show;
            UpdateRangeVisibility();
        }

        private void UpdateRangeVisibility() => _range.enabled = _selected || _showRange;

        public void Sync(float time, float dt)
        {
            var t = _tower;
            float readiness = t.Readiness;
            _glyphAngle += dt * (20f + 60f * readiness + (t.BeamActive ? 200f : 0f));
            _glyph.transform.localRotation = Quaternion.Euler(0f, 0f, _glyphAngle);
            _mpb.SetColor(ColorId, new Color(1f, 1f, 1f, 0.55f + 0.45f * readiness));
            _glyph.SetPropertyBlock(_mpb);

            float aim = t.AimAngle;
            float kick = Mathf.Clamp01(1f - t.TimeSinceFire / 0.12f);
            Vector3 dir = new Vector3(Mathf.Cos(aim * Mathf.Deg2Rad), Mathf.Sin(aim * Mathf.Deg2Rad), 0f);
            switch (t.Type)
            {
                case TowerType.Thumper:
                    _headSpin += dt * 40f;
                    float s = 1f + 0.25f * kick;
                    _head.transform.localRotation = Quaternion.Euler(0f, 0f, _headSpin);
                    _head.transform.localScale = new Vector3(s, s, 1f);
                    break;
                case TowerType.MachineGun:
                    _head.transform.localRotation = Quaternion.Euler(0f, 0f, aim);
                    _head.transform.localPosition = -dir * 0.027f * _k * kick;
                    break;
                default:
                    _head.transform.localRotation = Quaternion.Euler(0f, 0f, aim);
                    _head.transform.localPosition = -dir * 0.06f * _k * kick;
                    break;
            }

            if (_emblem.enabled) _emblem.transform.localRotation = Quaternion.Euler(0f, 0f, time * (t.Specialization == Specialization.PathA ? 50f : -40f));
            if (_select.enabled) _select.transform.localRotation = Quaternion.Euler(0f, 0f, time * 30f);

            if (_beamGlows != null) SyncBeams(time, dir);
        }

        private void SyncBeams(float time, Vector3 dir)
        {
            const float glowWidth = 0.11f, coreWidth = 0.035f, colorCyclesPerSecond = 1.25f;
            var t = _tower;
            int lanes = t.ShotLanes;
            // The beams spread over the width that takes damage, but never so close that they merge into one.
            float gap = lanes > 1 ? Mathf.Max(_map.towerRadius * 0.225f, t.Stats.beamWidth * 0.8f / (lanes - 1)) : 0f;
            Color color = Color.Lerp(Palette.LaserDark.ToColor(), Palette.LaserLight.ToColor(), 0.5f + 0.5f * Mathf.Sin(time * colorCyclesPerSecond * 2f * Mathf.PI));
            Vector3 side = new Vector3(-dir.y, dir.x, 0f);
            for (int i = 0; i < _beamGlows.Length; i++)
            {
                LineRenderer glow = _beamGlows[i], core = _beamCores[i];
                bool on = t.BeamActive && i < lanes;
                if (glow.enabled != on) { glow.enabled = on; core.enabled = on; }
                if (!on) continue;
                Vector3 offset = side * ((i - (lanes - 1) * 0.5f) * gap);
                Vector3 a = t.Position.ToV3() + dir * (_map.towerRadius * 0.9f) + offset;
                Vector3 b = t.BeamEnd.ToV3() + offset;
                SetBeam(glow, a, b, glowWidth, color.WithAlpha(0.3f));
                SetBeam(core, a, b, coreWidth, color);
            }
        }

        private static void SetBeam(LineRenderer lr, Vector3 a, Vector3 b, float width, Color color)
        {
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.startWidth = lr.endWidth = width;
            lr.startColor = lr.endColor = color;
        }
    }
}

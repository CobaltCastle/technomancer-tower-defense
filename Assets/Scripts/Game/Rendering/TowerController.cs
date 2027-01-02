using System.Collections.Generic;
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
        // Railgun only: a brighter copy of the head and a glow between its rails, which flash as it charges.
        private MeshRenderer _chargeHead, _chargeGlow;
        // One glow and one core line per straight leg of each beam, created when first needed.
        // A laser fires one beam per level (the Amplifier a single large one), and each reflection adds a leg.
        private readonly List<LineRenderer> _beamGlows = new List<LineRenderer>(), _beamCores = new List<LineRenderer>();
        private Vec2[] _beamPoints;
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

            if (t.Type == TowerType.Railgun)
            {
                _chargeHead = MeshObject.Create("ChargeHead", _head.transform, null, MaterialLibrary.Additive, SortOrder.TowerHead + 1);
                _chargeGlow = MeshObject.Create("ChargeGlow", _head.transform, ShapeMeshCache.Get(ShapeId.RailgunCharge, _color, r, 0f, 0f), MaterialLibrary.Additive, SortOrder.TowerHead + 1);
            }
            if (t.Mode == AttackMode.Beam) _beamPoints = new Vec2[BeamPath.MaxPoints];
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
            if (_chargeHead != null)
                MeshObject.SetMesh(_chargeHead, ShapeMeshCache.Get(ShapeLibrary.HeadFor(t.Type, t.Level), _color, r, 0.034f * _k, 0.09f * _k, 0.6f, 0.6f));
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

            if (_chargeHead != null)
            {
                // Charged with nobody to shoot at, the tower holds a soft glow.
                float charge = readiness >= 1f && t.Target == null ? 0.4f : StatusEffects.ChargeFlash(readiness) * (0.5f + 0.5f * readiness);
                _mpb.SetColor(ColorId, new Color(1f, 1f, 1f, charge));
                _chargeHead.SetPropertyBlock(_mpb);
                _chargeGlow.SetPropertyBlock(_mpb);
            }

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
                case TowerType.Autocannon:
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

            if (_beamPoints != null) SyncBeams(time, dir);
        }

        private void SyncBeams(float time, Vector3 dir)
        {
            const float glowWidth = 0.11f, coreWidth = 0.035f, colorCyclesPerSecond = 1.25f;
            var t = _tower;
            int lanes = t.ShotLanes;
            // The beams spread over the width that takes damage, but never so close that they merge into one.
            float gap = lanes > 1 ? Mathf.Max(_map.towerRadius * 0.225f, t.Stats.beamWidth * 0.8f / (lanes - 1)) : 0f;
            // The large beam is as wide as three beams with their gaps. It is two layers on top of each other, brightest in the middle.
            float largeWidth = 2f * Mathf.Max(_map.towerRadius * 0.225f, t.Stats.beamWidth * 0.4f) + glowWidth;
            int beams = t.HasLargeBeam ? 2 : lanes;
            Color color = Color.Lerp(Palette.LaserDark.ToColor(), Palette.LaserLight.ToColor(), 0.5f + 0.5f * Mathf.Sin(time * colorCyclesPerSecond * 2f * Mathf.PI));
            Vec2 aim = new Vec2(dir.x, dir.y), side = new Vec2(-dir.y, dir.x);
            var field = new Rect2(0f, 0f, _map.fieldWidth, _map.fieldHeight);
            int used = 0;
            for (int i = 0; t.BeamActive && i < beams; i++)
            {
                // Each beam bounces on its own, so that the beams stay parallel and end at the same edges.
                Vec2 start = t.Position + aim * (_map.towerRadius * 0.9f) + side * (t.HasLargeBeam ? 0f : (i - (lanes - 1) * 0.5f) * gap);
                int points = BeamPath.Trace(field, start, aim, t.Stats.beamReflections, 2f * (_map.fieldWidth + _map.fieldHeight), _beamPoints);
                for (int leg = 1; leg < points; leg++, used++)
                {
                    if (used == _beamGlows.Count)
                    {
                        _beamGlows.Add(CreateBeam("BeamGlow", SortOrder.Beam));
                        _beamCores.Add(CreateBeam("BeamCore", SortOrder.Beam + 1));
                    }
                    Vector3 a = _beamPoints[leg - 1].ToV3(), b = _beamPoints[leg].ToV3();
                    if (t.HasLargeBeam)
                    {
                        SetBeam(_beamGlows[used], a, b, largeWidth * (i == 0 ? 1f : 0.8f), color.WithAlpha(0.25f));
                        SetBeam(_beamCores[used], a, b, largeWidth * (i == 0 ? 0.6f : 0.3f), i == 0 ? color.WithAlpha(0.6f) : color.Whiten(0.5f));
                    }
                    else
                    {
                        SetBeam(_beamGlows[used], a, b, glowWidth, color.WithAlpha(0.3f));
                        SetBeam(_beamCores[used], a, b, coreWidth, color);
                    }
                    _beamGlows[used].enabled = _beamCores[used].enabled = true;
                }
            }
            for (int i = used; i < _beamGlows.Count; i++) _beamGlows[i].enabled = _beamCores[i].enabled = false;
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

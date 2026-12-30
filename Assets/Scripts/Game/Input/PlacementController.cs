using System;
using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    public enum InteractionMode
    {
        Idle = 0,
        Placing = 1,
    }

    /// <summary>
    /// Battlefield interaction: free tower placement with a live validity ghost, and tower selection.
    /// A tower is dragged from the build bar and dropped, or its button is tapped and the ghost positioned
    /// before confirming. On touch screens the ghost floats above the finger so it stays visible.
    /// </summary>
    public sealed class PlacementController : MonoBehaviour
    {
        private GameSession _session;
        private CameraController _cam;
        private BattlefieldView _view;
        private AudioManager _audio;

        private MeshRenderer _ghostBase, _ghostHead, _ghostRange, _ghostRangeFill;
        private Transform _ghostRoot;
        private bool _ghostValidCached;
        private float _ghostRangeCached = -1f;

        public InteractionMode Mode { get; private set; }
        public TowerType PlacingType { get; private set; }
        /// <summary>True while a tower is being dragged from the build bar.</summary>
        public bool Dragging { get; private set; }
        public bool HasGhostPosition { get; private set; }
        public Vec2 GhostPosition { get; private set; }
        public PlacementResult GhostResult { get; private set; } = PlacementResult.OutOfBounds;
        public bool GhostValid => HasGhostPosition && GhostResult == PlacementResult.Valid;
        public Tower Selected { get; private set; }

        public event Action Changed;

        private bool _pendingConfirm;
        private bool _pointerOnField;
        /// <summary>Set while the ghost itself is held: it keeps its distance to the pointer instead of jumping to it.</summary>
        private bool _grabbed;
        private Vec2 _grabOffset;
        /// <summary>Space between the finger and the lower edge of the ghost, in world units (about 7 mm on a phone).</summary>
        private const float FingerClearance = 1.1f;

        public void Init(CameraController cam, BattlefieldView view, AudioManager audio)
        {
            _cam = cam;
            _view = view;
            _audio = audio;
            _ghostRoot = new GameObject("Ghost").transform;
            _ghostRoot.SetParent(transform, false);
            _ghostBase = MeshObject.Create("GhostBase", _ghostRoot, null, MaterialLibrary.Additive, SortOrder.Ghost);
            _ghostHead = MeshObject.Create("GhostHead", _ghostRoot, null, MaterialLibrary.Additive, SortOrder.Ghost + 1);
            _ghostRange = MeshObject.Create("GhostRange", _ghostRoot, null, MaterialLibrary.Additive, SortOrder.Ghost - 1);
            _ghostRangeFill = MeshObject.Create("GhostRangeFill", _ghostRoot, null, MaterialLibrary.Additive, SortOrder.Ghost - 2);
            var disc = new NeonMeshBuilder();
            disc.AddDisc(Vector2.zero, 1f, Color.white, Color.white, 0f, 96);
            MeshObject.SetMesh(_ghostRangeFill, disc.ToMesh(null, "GhostRangeFill"));
            _ghostRoot.gameObject.SetActive(false);
        }

        public void Bind(GameSession session)
        {
            _session = session;
            Mode = InteractionMode.Idle;
            Dragging = false;
            Selected = null;
            HasGhostPosition = false;
            _ghostRoot.gameObject.SetActive(false);
            if (_session != null) _session.Events.TowerSold += OnTowerSold;
            Changed?.Invoke();
        }

        public void Unbind()
        {
            if (_session != null) _session.Events.TowerSold -= OnTowerSold;
            _session = null;
            Mode = InteractionMode.Idle;
            Dragging = false;
            Selected = null;
            _ghostRoot.gameObject.SetActive(false);
            if (_view != null && _view.Road != null) _view.Road.ShowBuildZone(false);
        }

        private void OnTowerSold(Tower t, int refund)
        {
            if (Selected == t) Select(null);
        }

        // ------------------------------------------------------------ Commands (from UI)

        public void BeginPlacement(TowerType type)
        {
            if (_session == null) return;
            Select(null);
            Mode = InteractionMode.Placing;
            PlacingType = type;
            HasGhostPosition = false;
            _pendingConfirm = false;
            _grabbed = false;
            var def = _session.Config.Tower(type);
            Color c = Palette.ForTower(type).ToColor();
            float r = _session.Config.map.towerRadius, k = TowerController.StrokeScale(r);
            MeshObject.SetMesh(_ghostBase, ShapeMeshCache.Get(ShapeId.TowerBase, c.WithAlpha(0.75f), r, 0.02f * k, 0.054f * k));
            MeshObject.SetMesh(_ghostHead, ShapeMeshCache.Get(ShapeLibrary.HeadFor(type), c.WithAlpha(0.8f), r, 0.027f * k, 0.032f * k, 0.2f, 0.35f));
            _ghostHead.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            _ghostRangeCached = -1f; // force refresh for the new tower type
            UpdateGhostVisual(def.stats.range);
            _ghostRoot.gameObject.SetActive(false);
            _view.Road.ShowBuildZone(true);
            Changed?.Invoke();
        }

        public void CancelPlacement()
        {
            if (Mode != InteractionMode.Placing) return;
            Mode = InteractionMode.Idle;
            Dragging = false;
            HasGhostPosition = false;
            _ghostRoot.gameObject.SetActive(false);
            _view.Road.ShowBuildZone(false);
            Changed?.Invoke();
        }

        public BuildResult ConfirmPlacement()
        {
            if (_session == null || Mode != InteractionMode.Placing || !HasGhostPosition) return BuildResult.InvalidPlacement;
            var result = _session.TryBuildTower(PlacingType, GhostPosition, out var tower);
            if (result == BuildResult.Success)
            {
                // Stay in placement mode if the player can afford another of the same tower.
                if (!_session.Economy.CanAfford(_session.Config.Tower(PlacingType).cost)) CancelPlacement();
                else
                {
                    HasGhostPosition = false;
                    _ghostRoot.gameObject.SetActive(false);
                }
            }
            else _audio.Play(SoundId.Invalid, 1f, 0f);
            Changed?.Invoke();
            return result;
        }

        /// <summary>Starts dragging a tower out of the build bar; it is built where it is dropped.</summary>
        public void BeginDrag(TowerType type)
        {
            BeginPlacement(type);
            Dragging = Mode == InteractionMode.Placing;
        }

        public void DragTo(Vector2 screen, bool touch)
        {
            if (_session == null || !Dragging) return;
            MoveGhost(PointerTarget(_cam.ScreenToWorld(screen), touch));
        }

        /// <summary>Builds the dragged tower at the ghost. Dropping it on an invalid position only cancels the drag.</summary>
        public void Drop()
        {
            if (_session == null || !Dragging) return;
            if (HasGhostPosition)
            {
                bool built = GhostValid && _session.TryBuildTower(PlacingType, GhostPosition, out _) == BuildResult.Success;
                // Dropping it back outside the battlefield is a deliberate cancel, so it makes no error sound.
                if (!built && GhostResult != PlacementResult.OutOfBounds) _audio.Play(SoundId.Invalid, 1f, 0f);
            }
            CancelPlacement();
        }

        public void CancelDrag()
        {
            if (Dragging) CancelPlacement();
        }

        public void Select(Tower t)
        {
            if (Selected == t) return;
            Selected = t;
            _view.SetSelected(t);
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ Pointer handling

        /// <summary>Where the ghost belongs for a pointer: right under a mouse, but above a finger.</summary>
        private Vec2 PointerTarget(Vec2 world, bool touch) =>
            touch ? world + new Vec2(0f, _session.Config.map.towerRadius + FingerClearance) : world;

        /// <summary>Handles pointer input that the UI did not consume.</summary>
        public void HandlePointer(PointerInput input, bool consumedByUi, bool overUi)
        {
            if (_session == null || Dragging) return;
            Vec2 world = _cam.ScreenToWorld(input.Position);

            // Desktop: hovering the mouse previews placement.
            if (Mode == InteractionMode.Placing && !input.IsTouch && !input.Held && !input.Down && !input.Up)
            {
                if (!overUi && _session.Map.Field.Contains(world) && (!HasGhostPosition || Vec2.SqrDistance(world, GhostPosition) > 1e-4f))
                    MoveGhost(world);
                return;
            }

            if (input.Down) _pointerOnField = !consumedByUi;
            if (!_pointerOnField) return;

            if (Mode == InteractionMode.Placing)
            {
                if (input.Down)
                {
                    float reach = _session.Config.map.towerRadius + (input.IsTouch ? 0.25f : 0f);
                    _grabbed = HasGhostPosition && Vec2.Distance(world, GhostPosition) < reach;
                    _grabOffset = GhostPosition - world;
                    _pendingConfirm = _grabbed && GhostValid;
                    if (!_grabbed) MoveGhost(PointerTarget(world, input.IsTouch));
                }
                else if (input.Held && input.IsDrag)
                {
                    _pendingConfirm = false;
                    MoveGhost(_grabbed ? world + _grabOffset : PointerTarget(world, input.IsTouch));
                }
                if (input.Up)
                {
                    if (_pendingConfirm && !input.IsDrag && !input.Cancelled) ConfirmPlacement();
                    _pendingConfirm = false;
                    _pointerOnField = false;
                }
                return;
            }

            if (input.Up)
            {
                _pointerOnField = false;
                if (input.IsDrag || input.Cancelled) return;
                Select(_session.TowerAt(world, 0.15f));
            }
        }

        private void MoveGhost(Vec2 p)
        {
            HasGhostPosition = true;
            GhostPosition = p;
            GhostResult = _session.CheckPlacement(p);
            _ghostRoot.gameObject.SetActive(true);
            _ghostRoot.position = p.ToV3();
            UpdateGhostVisual(_session.Config.Tower(PlacingType).stats.range);
            Changed?.Invoke();
        }

        private void UpdateGhostVisual(float range)
        {
            bool valid = GhostResult == PlacementResult.Valid;
            if (valid == _ghostValidCached && Mathf.Approximately(range, _ghostRangeCached)) return;
            _ghostValidCached = valid;
            _ghostRangeCached = range;
            Color ring = valid ? Palette.Valid.ToColor().WithAlpha(0.55f) : Palette.Invalid.ToColor().WithAlpha(0.8f);
            MeshObject.SetMesh(_ghostRange, ShapeMeshCache.Get(ShapeId.RingThin, ring, range, 0.045f, 0.12f, 0.3f, 0.5f));
            _ghostRangeFill.transform.localScale = new Vector3(range, range, 1f);
            float a = valid ? 1f : 0.45f;
            _ghostBase.enabled = true;
            _ghostBase.transform.localScale = Vector3.one * (valid ? 1f : 0.92f);
            _ghostHead.transform.localScale = Vector3.one * (valid ? 1f : 0.92f);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", valid ? new Color(1f, 1f, 1f, a) : new Color(1f, 0.35f, 0.4f, a));
            _ghostBase.SetPropertyBlock(mpb);
            _ghostHead.SetPropertyBlock(mpb);
            mpb.SetColor("_Color", ring.WithAlpha(0.06f));
            _ghostRangeFill.SetPropertyBlock(mpb);
        }

        private void Update()
        {
            if (Mode == InteractionMode.Placing && _ghostRoot.gameObject.activeSelf)
            {
                float s = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f);
                _ghostRange.transform.localScale = new Vector3(s, s, 1f);
                _ghostRangeFill.transform.localScale = new Vector3(s * _ghostRangeCached, s * _ghostRangeCached, 1f);
                // Placement validity can change while waiting (e.g. after selling).
                if (_session != null && HasGhostPosition)
                {
                    var r = _session.CheckPlacement(GhostPosition);
                    if (r != GhostResult) { GhostResult = r; UpdateGhostVisual(_session.Config.Tower(PlacingType).stats.range); Changed?.Invoke(); }
                }
            }
        }
    }
}

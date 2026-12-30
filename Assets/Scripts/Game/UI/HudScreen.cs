using System.Text;
using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>
    /// In-game HUD: top bar (wave, lives, credits, score, speed, pause) and a bottom panel that
    /// switches between the build bar, placement controls and the selected tower's upgrade panel.
    /// Nothing is drawn over the battlefield except brief wave banners.
    /// </summary>
    public sealed class HudScreen : UIScreen
    {
        // Top bar
        private UIPanel _top;
        private UIIcon _waveIcon, _livesIcon, _creditsIcon;
        private UILabel _waveValue, _livesValue, _creditsValue, _scoreCaption, _scoreValue;
        private UIButton _speedBtn, _pauseBtn;

        // Bottom panel
        private UIPanel _bottom;
        private GameObject _buildGroup, _infoGroup, _placeGroup;
        private UILabel _status;
        private UIButton _waveBtn;
        private readonly UIButton[] _towerBtns = new UIButton[EnumMeta.TowerTypeCount];
        private TowerType[] _towerOrder; // tower type of each build button, cheapest first

        private UITowerIcon _infoIcon;
        private UILabel _infoName, _infoLevel, _infoDesc;
        private UIButton _upgA, _upgB, _targetBtn, _sellBtn, _closeBtn;
        private int _inspected = -1; // 0 = next level / path A, 1 = path B
        private Tower _infoTower;
        private Rect _slotA, _slotAWide;

        private UITowerIcon _placeIcon;
        private UILabel _placeName, _placeCost, _placeDesc;
        private UIButton _buildBtn, _cancelBtn;

        // Banner
        private UILabel _banner, _bannerSub;
        private Color _bannerColor = Color.white;
        private float _bannerTime = 99f;

        private GameSession _session;
        private readonly UpgradeOption[] _options = new UpgradeOption[2];
        private readonly StringBuilder _sb = new StringBuilder(128);

        private int _lastLives = -1, _lastCredits = -1, _lastWave = -1;
        private long _lastScore = -1;
        private float _livesFlash, _creditsFlash;

        protected override void Build()
        {
            Color cyan = C(Palette.Wave), red = C(Palette.Lives), gold = C(Palette.Credits), white = UIColors.White;

            _top = Panel(UIColors.PanelFill, UIColors.PanelOutline);
            _waveIcon = new UIIcon(R, ShapeId.IconWave, cyan, 40f);
            _waveValue = Label("WAVE 0", 42f, cyan, TextAnchor.MiddleLeft);
            _livesIcon = new UIIcon(R, ShapeId.IconLives, red, 40f);
            _livesValue = Label("20", 42f, red, TextAnchor.MiddleLeft);
            _creditsIcon = new UIIcon(R, ShapeId.IconCredits, gold, 40f);
            _creditsValue = Label("0", 42f, gold, TextAnchor.MiddleLeft);
            _scoreCaption = Label("SCORE", 28f, UIColors.Dim, TextAnchor.MiddleLeft);
            _scoreValue = Label("0", 42f, white, TextAnchor.MiddleLeft);
            _speedBtn = Button("1x", cyan, () => G.CycleSpeed(), 46f);
            _pauseBtn = Button(null, white, () => G.TogglePause()).WithIcon(ShapeId.IconPause, 50f, white);

            _bottom = Panel(UIColors.PanelFill, UIColors.PanelOutline);

            // Build group
            _buildGroup = Group("Build");
            _status = Label("", 36f, white, TextAnchor.MiddleLeft, false, _buildGroup.transform);
            _waveBtn = Button("START WAVE", cyan, () => G.StartWave(), 42f, _buildGroup.transform).WithSubLabel("", 28f, gold);
            _towerOrder = G.Config.TowerTypesByCost();
            for (int i = 0; i < _towerOrder.Length; i++)
            {
                var type = _towerOrder[i];
                var def = G.Config.Tower(type);
                var b = Button(def.displayName.ToUpperInvariant(), C(Palette.ForTower(type)), () => OnTowerButton(type), 27f, _buildGroup.transform)
                    .WithTowerIcon(type, 104f).WithSubLabel(def.cost.ToString(), 36f, gold);
                b.OnDragStart = () => { M.Click(); G.Placement.BeginDrag(type); };
                b.OnDragMove = pos => G.Placement.DragTo(pos, G.Pointer.IsTouch);
                b.OnDragEnd = dropped => { if (dropped) G.Placement.Drop(); else G.Placement.CancelDrag(); };
                _towerBtns[i] = b;
            }

            // Tower info group
            _infoGroup = Group("Info");
            _infoIcon = new UITowerIcon(_infoGroup.transform, TowerType.Railgun, 90f);
            _infoName = Label("", 46f, white, TextAnchor.MiddleLeft, false, _infoGroup.transform);
            _infoLevel = Label("", 31f, UIColors.Dim, TextAnchor.MiddleLeft, false, _infoGroup.transform);
            _infoDesc = Label("", 31f, white, TextAnchor.MiddleLeft, false, _infoGroup.transform);
            _upgA = Button("PATH A", cyan, () => OnUpgrade(0), 35f, _infoGroup.transform).WithSubLabel("", 30f, gold);
            _upgB = Button("PATH B", cyan, () => OnUpgrade(1), 35f, _infoGroup.transform).WithSubLabel("", 30f, gold);
            _targetBtn = Button("TARGET", white, () => { G.CyclePrioritySelected(); _inspected = -1; RefreshInfo(true); }, 35f, _infoGroup.transform).WithSubLabel("", 30f, cyan);
            _sellBtn = Button("SELL", gold, () => { G.SellSelected(); }, 35f, _infoGroup.transform).WithSubLabel("", 30f, gold);
            _closeBtn = Button(null, white, () => G.Placement.Select(null), 30f, _infoGroup.transform).WithIcon(ShapeId.IconClose, 42f, white);

            // Placement group
            _placeGroup = Group("Place");
            _placeIcon = new UITowerIcon(_placeGroup.transform, TowerType.Railgun, 90f);
            _placeName = Label("", 46f, white, TextAnchor.MiddleLeft, false, _placeGroup.transform);
            _placeCost = Label("", 31f, gold, TextAnchor.MiddleLeft, false, _placeGroup.transform);
            _placeDesc = Label("", 31f, white, TextAnchor.MiddleLeft, false, _placeGroup.transform);
            _buildBtn = Button("BUILD", cyan, () => G.Placement.ConfirmPlacement(), 48f, _placeGroup.transform).WithIcon(ShapeId.IconCheck, 54f, cyan);
            _cancelBtn = Button("CANCEL", red, () => G.Placement.CancelPlacement(), 48f, _placeGroup.transform).WithIcon(ShapeId.IconClose, 48f, red);

            _banner = Label("", 72f, cyan, TextAnchor.MiddleCenter, true);
            _bannerSub = Label("", 42f, gold, TextAnchor.MiddleCenter);

            G.Placement.Changed += () => { if (IsVisible) RefreshMode(); };
        }

        private GameObject Group(string name)
        {
            var go = new GameObject(name) { layer = Layers.UI };
            go.transform.SetParent(R, false);
            return go;
        }

        public void OnSessionStarted(GameSession s)
        {
            if (_session != null)
            {
                _session.Events.WaveStarted -= OnWaveStarted;
                _session.Events.WaveCompleted -= OnWaveCompleted;
                _session.Events.EarlyStartBonus -= OnEarlyBonus;
                _session.Events.TowerUpgraded -= OnTowerChanged;
            }
            _session = s;
            s.Events.WaveStarted += OnWaveStarted;
            s.Events.WaveCompleted += OnWaveCompleted;
            s.Events.EarlyStartBonus += OnEarlyBonus;
            s.Events.TowerUpgraded += OnTowerChanged;
            _lastLives = _lastCredits = _lastWave = -1;
            _lastScore = -1;
            _bannerTime = 99f;
            ShowBanner("WAVE 1 INCOMING", "Build towers beside the road", C(Palette.Wave));
            RefreshMode();
        }

        public void OnStateChanged(GameState s)
        {
            RefreshMode();
        }

        private void OnWaveStarted(WavePlan p) => ShowBanner("WAVE " + p.Number, p.Number == 4 ? "Tanks detected" : (p.Number == 8 ? "Armored units detected" : p.TotalEnemies + " hostiles"), C(Palette.Wave));
        private void OnWaveCompleted(int wave, int reward) => ShowBanner("WAVE " + wave + " CLEARED", "+" + reward + " credits", C(Palette.Credits));
        private void OnEarlyBonus(int credits, float seconds) { if (credits > 0) ShowBanner("EARLY START", "+" + credits + " credits", C(Palette.Credits)); }
        private void OnTowerChanged(Tower t) { if (t == _infoTower) { _inspected = -1; RefreshInfo(true); } }

        private void ShowBanner(string title, string sub, Color color)
        {
            _banner.SetText(title);
            _bannerSub.SetText(sub);
            _bannerColor = color;
            _banner.SetColor(color);
            _bannerTime = 0f;
        }

        private void OnTowerButton(TowerType type)
        {
            var p = G.Placement;
            if (p.Mode == InteractionMode.Placing && p.PlacingType == type) p.CancelPlacement();
            else p.BeginPlacement(type);
        }

        private void OnUpgrade(int option)
        {
            var t = G.Placement.Selected;
            if (t == null) return;
            // First tap inspects, second tap buys.
            if (_inspected != option)
            {
                _inspected = option;
                RefreshInfo(true);
                return;
            }
            var path = _options[option].path;
            if (G.UpgradeSelected(path)) _inspected = -1;
            RefreshInfo(true);
        }

        // ------------------------------------------------------------ Layout

        public override void Layout()
        {
            Rect safe = Safe;
            float topH = UILayout.TopBarHeight, botH = UILayout.BottomBarHeight;
            Rect top = new Rect(safe.xMin, safe.yMax - topH, safe.width, topH);
            Rect bottom = new Rect(safe.xMin, safe.yMin, safe.width, botH);
            Blockers.Clear();
            Blockers.Add(new Rect(top.xMin, top.yMin, top.width, Screen.height - top.yMin));
            Blockers.Add(new Rect(bottom.xMin, 0f, bottom.width, bottom.yMax));
            _top.SetRect(new Rect(top.xMin - S(4), top.yMin, top.width + S(8), top.height + S(4)));
            _bottom.SetRect(new Rect(bottom.xMin - S(4), bottom.yMin - S(4), bottom.width + S(8), bottom.height));

            // Two rows: wave and credits above lives and score. Each value has its own slot and shrinks to fit it,
            // so late-game numbers never reach the next column or the buttons.
            float cy = top.center.y, x0 = top.xMin, row1 = cy + S(37), row2 = cy - S(37);
            float col1 = x0 + S(40), col2 = x0 + S(410), textX = S(40);
            _waveIcon.SetShape(ShapeId.IconWave, C(Palette.Wave), 50f); _waveIcon.SetPosition(new Vector2(col1, row1));
            Cap(_waveValue, 42f); _waveValue.SetPosition(col1 + textX, row1); _waveValue.FitWidth(S(280));
            _livesIcon.SetShape(ShapeId.IconLives, C(Palette.Lives), 50f); _livesIcon.SetPosition(new Vector2(col1, row2));
            Cap(_livesValue, 42f); _livesValue.SetPosition(col1 + textX, row2); _livesValue.FitWidth(S(280));
            _creditsIcon.SetShape(ShapeId.IconCredits, C(Palette.Credits), 50f); _creditsIcon.SetPosition(new Vector2(col2, row1));
            Cap(_creditsValue, 42f); _creditsValue.SetPosition(col2 + textX, row1); _creditsValue.FitWidth(S(360));
            Cap(_scoreCaption, 28f); _scoreCaption.SetPosition(col2 - S(24), row2); _scoreCaption.FitWidth(S(110));
            Cap(_scoreValue, 42f); _scoreValue.SetPosition(col2 + S(100), row2); _scoreValue.FitWidth(S(300));
            float bw = S(108), bh = S(124);
            _pauseBtn.SetRect(new Rect(top.xMax - S(14) - bw, cy - bh * 0.5f, bw, bh));
            _speedBtn.SetRect(new Rect(top.xMax - S(14) - bw * 2f - S(12), cy - bh * 0.5f, bw, bh));

            float pad = S(16), gap = S(8);
            float bx0 = bottom.xMin + pad, bx1 = bottom.xMax - pad, by0 = bottom.yMin + pad, byTop = bottom.yMax - pad;
            float width = bx1 - bx0;

            // Build group
            Cap(_status, 36f);
            _status.SetPosition(bx0 + S(6), byTop - S(60));
            _status.Wrap(width - S(440), 2);
            _waveBtn.SetRect(new Rect(bx1 - S(420), byTop - S(120), S(420), S(120)));
            float tw = (width - gap * 5f) / 6f, th = S(292);
            for (int i = 0; i < _towerBtns.Length; i++)
                _towerBtns[i].SetRect(new Rect(bx0 + i * (tw + gap), by0, tw, th));

            // Info group: two rows of two buttons, so that the names fit at a readable size.
            float igap = S(12), half = (width - igap) * 0.5f, rowH = S(102);
            float header = byTop - S(50), descY = by0 + rowH * 2f + igap + S(56);
            _infoIcon.SetPosition(new Vector2(bx0 + S(50), header));
            Cap(_infoName, 46f); _infoName.SetPosition(bx0 + S(116), header + S(24));
            Cap(_infoLevel, 31f); _infoLevel.SetPosition(bx0 + S(118), header - S(31)); _infoLevel.FitWidth(width - S(118 + 110));
            Cap(_infoDesc, 31f); _infoDesc.SetPosition(bx0 + S(6), descY); _infoDesc.Wrap(width - S(12), 2);
            _closeBtn.SetRect(new Rect(bx1 - S(96), byTop - S(96), S(96), S(96)));
            _slotA = new Rect(bx0, by0 + rowH + igap, half, rowH);
            _slotAWide = new Rect(bx0, by0 + rowH + igap, width, rowH);
            _upgA.SetRect(_slotA);
            _upgB.SetRect(new Rect(bx0 + half + igap, by0 + rowH + igap, half, rowH));
            _targetBtn.SetRect(new Rect(bx0, by0, half, rowH));
            _sellBtn.SetRect(new Rect(bx0 + half + igap, by0, half, rowH));

            // Placement group
            _placeIcon.SetPosition(new Vector2(bx0 + S(50), header));
            Cap(_placeName, 46f); _placeName.SetPosition(bx0 + S(116), header + S(24));
            Cap(_placeCost, 31f); _placeCost.SetPosition(bx0 + S(118), header - S(31)); _placeCost.FitWidth(width - S(124));
            float placeH = S(180);
            Cap(_placeDesc, 34f); _placeDesc.SetPosition(bx0 + S(6), (by0 + placeH + header - S(50)) * 0.5f); _placeDesc.Wrap(width - S(12), 2);
            _buildBtn.SetRect(new Rect(bx0, by0, half, placeH));
            _cancelBtn.SetRect(new Rect(bx0 + half + igap, by0, half, placeH));

            Rect field = UILayout.FieldArea;
            Cap(_banner, 72f); _banner.SetPosition(field.center.x, field.yMax - S(150));
            _banner.FitWidth(field.width * 0.94f);
            Cap(_bannerSub, 42f); _bannerSub.SetPosition(field.center.x, field.yMax - S(240));
            _bannerSub.FitWidth(field.width * 0.94f);

            RefreshMode();
        }

        // ------------------------------------------------------------ Refresh

        private void RefreshMode()
        {
            if (_session == null || G.Session != _session) return;
            var p = G.Placement;
            bool over = G.Flow.State == GameState.GameOver;
            // While a tower is dragged the build bar stays, with its status line showing where the tower can go.
            bool placing = p.Mode == InteractionMode.Placing && !p.Dragging && !over;
            bool info = !placing && p.Selected != null && !over;
            _placeGroup.SetActive(placing);
            _infoGroup.SetActive(info);
            _buildGroup.SetActive(!placing && !info);
            if (!info) { _infoTower = null; _inspected = -1; }
            if (placing) RefreshPlacement();
            if (info) RefreshInfo(p.Selected != _infoTower);
            RefreshBuildBar();
        }

        private void RefreshBuildBar()
        {
            var s = _session;
            var p = G.Placement;
            for (int i = 0; i < _towerBtns.Length; i++)
            {
                var def = s.Config.Tower(_towerOrder[i]);
                _towerBtns[i].Interactable = s.Economy.CanAfford(def.cost) && s.Phase != RunPhase.Over;
                _towerBtns[i].Selected = p.Mode == InteractionMode.Placing && p.PlacingType == _towerOrder[i];
            }
            bool canStart = s.Phase == RunPhase.Preparing || s.Phase == RunPhase.Intermission;
            _waveBtn.SetVisible(canStart && G.Flow.State != GameState.GameOver);
            if (s.Phase == RunPhase.Preparing)
            {
                _waveBtn.SetText("START WAVE 1");
                _waveBtn.SetSubLabel("", Color.white);
            }
            else if (s.Phase == RunPhase.Intermission)
            {
                _waveBtn.SetText("NEXT WAVE");
                int bonus = s.EarlyStartBonusPreview;
                _waveBtn.SetSubLabel(bonus > 0 ? "EARLY BONUS +" + bonus : "", C(Palette.Credits));
            }
        }

        private void RefreshPlacement()
        {
            var p = G.Placement;
            var def = _session.Config.Tower(p.PlacingType);
            _placeIcon.SetType(p.PlacingType, 90f);
            _placeName.SetText(def.displayName.ToUpperInvariant());
            _placeName.SetColor(C(Palette.ForTower(p.PlacingType)));
            _placeCost.SetText("COST " + def.cost + "  ·  " + def.role.ToUpperInvariant());
            string hint;
            if (!p.HasGhostPosition) hint = "Touch the battlefield to position the tower, then tap it again or press BUILD.";
            else switch (p.GhostResult)
            {
                case PlacementResult.Valid: hint = "Valid position. " + StatsLine(def.attackMode, UpgradeManager.ComputeStats(def, 1, Specialization.None)); break;
                case PlacementResult.OutOfBounds: hint = "Outside the battlefield."; break;
                default: hint = BlockedHint(p.GhostResult); break;
            }
            _placeDesc.SetText(hint);
            _placeDesc.SetColor(p.HasGhostPosition && !p.GhostValid ? C(Palette.Invalid) : UIColors.White);
            _buildBtn.Interactable = p.GhostValid && _session.Economy.CanAfford(def.cost);
        }

        private static string BlockedHint(PlacementResult r)
        {
            switch (r)
            {
                case PlacementResult.OnRoad: return "Cannot build on the road.";
                case PlacementResult.TooCloseToRoad: return "Overlaps the road.";
                case PlacementResult.OverlapsTower: return "Overlaps another tower.";
                case PlacementResult.BlockedByPortal: return "Too close to a portal.";
                default: return "Drag onto the battlefield.";
            }
        }

        private string StatsLine(AttackMode mode, TowerStats s)
        {
            _sb.Length = 0;
            switch (mode)
            {
                case AttackMode.Pulse:
                    if (s.damage > 0f) _sb.Append("AREA DMG ").Append(s.damage.ToString("0.#")).Append("  ·  ");
                    _sb.Append("RADIUS ").Append(s.range.ToString("0.0"))
                       .Append("  ·  ").Append((1f / s.cooldown).ToString("0.0")).Append("/s");
                    if (s.slowAmount > 0f) _sb.Append("  ·  SLOW ").Append((s.slowAmount * 100f).ToString("0")).Append('%');
                    break;
                case AttackMode.Beam:
                    _sb.Append("DPS ").Append(s.damage.ToString("0.#")).Append("  ·  RANGE ").Append(s.range.ToString("0.0"))
                       .Append("  ·  BEAM ").Append(s.beamDuration.ToString("0.#")).Append("s / CD ").Append(s.cooldown.ToString("0.#")).Append('s')
                       .Append("  ·  WIDTH ").Append(s.beamWidth.ToString("0.00"));
                    if (s.beamReflections > 0) _sb.Append("  ·  BOUNCES ").Append(s.beamReflections);
                    break;
                default:
                    if (s.damage > 0f) _sb.Append("DMG ").Append(s.damage.ToString("0.#"));
                    if (s.splashDamage > 0f) _sb.Append(s.damage > 0f ? " + " : "").Append("SPLASH ").Append(s.splashDamage.ToString("0.#"));
                    if (s.shotsPerBurst > 1) _sb.Append(" x").Append(s.shotsPerBurst);
                    _sb.Append("  ·  RANGE ").Append(s.range.ToString("0.0"));
                    _sb.Append("  ·  ").Append(s.cooldown < 1f ? (1f / s.cooldown).ToString("0.#") + "/s" : "CD " + s.cooldown.ToString("0.#") + "s");
                    if (s.aoeRadius > 0f) _sb.Append("  ·  AOE ").Append(s.aoeRadius.ToString("0.00"));
                    if (s.pierce > 0) _sb.Append("  ·  PIERCE ").Append(s.pierce);
                    if (s.burnDamagePerSecond > 0f) _sb.Append("  ·  BURN ").Append(s.burnDamagePerSecond.ToString("0.#")).Append("/s FOR ").Append(s.burnDuration.ToString("0.#")).Append('s');
                    if (s.executeThreshold > 0f) _sb.Append("  ·  x").Append(s.executeMultiplier.ToString("0.#")).Append(" <").Append((s.executeThreshold * 100f).ToString("0")).Append('%');
                    break;
            }
            if (s.armorPierce >= TowerStats.IgnoresArmor) _sb.Append("  ·  IGNORES ARMOR");
            else if (s.armorPierce > 0f) _sb.Append("  ·  AP ").Append(s.armorPierce.ToString("0"));
            return _sb.ToString();
        }

        private void RefreshInfo(bool full)
        {
            var t = G.Placement.Selected;
            if (t == null) return;
            if (t != _infoTower) { _infoTower = t; _inspected = -1; full = true; }
            var def = t.Definition;
            Color towerColor = C(Palette.ForTower(t.Type));
            if (full)
            {
                _infoIcon.SetType(t.Type, 90f, t.Level);
                _infoName.SetText(def.displayName.ToUpperInvariant());
                _infoName.SetColor(towerColor);
            }
            string spec = t.Specialization == Specialization.None ? "" : def.GetPath(t.Specialization).name.ToUpperInvariant();
            _infoLevel.SetText("LEVEL " + t.Level + (spec != "" ? "  ·  " + spec : "") + "  ·  " + t.Kills + " KILLS");

            int n = _session.Upgrades.GetOptions(t, _options);
            if (_inspected >= n) _inspected = -1;
            if (_inspected >= 0)
            {
                var o = _options[_inspected];
                _infoDesc.SetText(o.pathName.ToUpperInvariant() + ": " + o.summary + ". Tap again to buy.");
                _infoDesc.SetColor(C(Palette.Credits));
            }
            else
            {
                _infoDesc.SetText(StatsLine(def.attackMode, t.Stats));
                _infoDesc.SetColor(UIColors.White);
            }

            Rect wantA = n == 2 ? _slotA : _slotAWide;
            if (_upgA.Rect != wantA) _upgA.SetRect(wantA);
            _upgA.SetVisible(true);
            _upgB.SetVisible(n == 2);
            if (n >= 1) ConfigureUpgrade(_upgA, _options[0], 0, towerColor);
            if (n == 2) ConfigureUpgrade(_upgB, _options[1], 1, towerColor);
            if (n == 0)
            {
                _upgA.SetText("MAX LEVEL");
                _upgA.SetSubLabel(spec, towerColor);
                _upgA.Interactable = false;
                _upgA.Selected = false;
            }

            bool pulse = t.Mode == AttackMode.Pulse;
            _targetBtn.Interactable = !pulse;
            _targetBtn.SetSubLabel(pulse ? "ALL IN RANGE" : EnumMeta.PriorityName(t.Priority).ToUpperInvariant(), C(Palette.Wave));
            _sellBtn.SetSubLabel("+" + _session.SellValue(t), C(Palette.Credits));
        }

        private void ConfigureUpgrade(UIButton b, UpgradeOption o, int index, Color towerColor)
        {
            b.SetText(o.pathName.ToUpperInvariant());
            bool inspected = _inspected == index;
            b.Selected = inspected;
            b.SetAccent(index == 0 ? towerColor.Whiten(0.35f) : towerColor);
            b.Interactable = true;
            bool affordable = _session.Economy.CanAfford(o.cost);
            b.SetSubLabel((inspected ? "BUY " : "") + o.cost, affordable ? C(Palette.Credits) : C(Palette.Invalid));
        }

        // ------------------------------------------------------------ Per-frame

        public override void Tick(float dt)
        {
            var s = _session;
            if (s == null || G.Session != s) return;

            if (s.Lives != _lastLives)
            {
                if (_lastLives >= 0 && s.Lives < _lastLives) _livesFlash = 1f;
                _lastLives = s.Lives;
                _livesValue.SetText(s.Lives.ToString());
            }
            if (s.Economy.Credits != _lastCredits)
            {
                if (_lastCredits >= 0 && s.Economy.Credits > _lastCredits) _creditsFlash = 0.6f;
                _lastCredits = s.Economy.Credits;
                _creditsValue.SetText(Thousands(s.Economy.Credits));
                RefreshBuildBar();
                if (_placeGroup.activeSelf) RefreshPlacement();
                if (G.Placement.Selected != null) RefreshInfo(false);
            }
            if (s.WaveNumber != _lastWave)
            {
                _lastWave = s.WaveNumber;
                _waveValue.SetText("WAVE " + Mathf.Max(1, s.WaveNumber));
            }
            if (s.Score.Score != _lastScore)
            {
                _lastScore = s.Score.Score;
                _scoreValue.SetText(Thousands(_lastScore));
            }
            _livesFlash = Mathf.MoveTowards(_livesFlash, 0f, dt * 2f);
            _creditsFlash = Mathf.MoveTowards(_creditsFlash, 0f, dt * 3f);
            _livesValue.SetColor(Color.Lerp(C(Palette.Lives), Color.white, _livesFlash));
            _livesIcon.T.localScale = Vector3.one * (1f + 0.35f * _livesFlash);
            _creditsIcon.T.localScale = Vector3.one * (1f + 0.2f * _creditsFlash);

            _speedBtn.SetText(G.Flow.GameSpeed.ToString("0") + "x");

            var place = G.Placement;
            bool blocked = place.Dragging && place.HasGhostPosition && !place.GhostValid && place.GhostResult != PlacementResult.OutOfBounds;
            _status.SetColor(blocked ? C(Palette.Invalid) : UIColors.White);
            if (_buildGroup.activeSelf && place.Dragging)
                _status.SetText(place.GhostValid ? "Release to build." : BlockedHint(place.GhostResult));
            else if (_buildGroup.activeSelf)
            {
                switch (s.Phase)
                {
                    case RunPhase.Preparing:
                        _status.SetText("Drag towers onto the field, then start wave 1.");
                        break;
                    case RunPhase.WaveActive:
                        var plan = s.Waves.CurrentPlan;
                        int remaining = plan != null ? plan.TotalEnemies - s.Waves.SpawnedThisWave + s.Enemies.Count : s.Enemies.Count;
                        _status.SetText("Wave " + s.WaveNumber + "  ·  " + remaining + " hostiles remaining");
                        break;
                    case RunPhase.Intermission:
                        _status.SetText("Next wave in " + Mathf.CeilToInt(s.IntermissionRemaining) + "s");
                        RefreshBuildBar();
                        break;
                    default:
                        _status.SetText("");
                        break;
                }
            }
            if (_infoGroup.activeSelf && _infoTower != null) RefreshInfo(false);

            // Banner animation
            _bannerTime += dt;
            const float hold = 1.6f, fade = 0.6f;
            float a = _bannerTime < 0.2f ? _bannerTime / 0.2f : (_bannerTime < hold ? 1f : Mathf.Clamp01(1f - (_bannerTime - hold) / fade));
            bool showBanner = a > 0.001f;
            _banner.SetVisible(showBanner);
            _bannerSub.SetVisible(showBanner);
            if (showBanner)
            {
                _banner.SetColor(_bannerColor.WithAlpha(a));
                _bannerSub.SetColor(C(Palette.Credits).WithAlpha(a));
            }
        }

        public override bool OnBack()
        {
            var p = G.Placement;
            if (p.Mode == InteractionMode.Placing) { p.CancelPlacement(); return true; }
            if (p.Selected != null) { p.Select(null); return true; }
            if (G.Flow.States.IsSimulating) { G.TogglePause(); return true; }
            return false;
        }
    }
}

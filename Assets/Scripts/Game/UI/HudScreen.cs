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
        private string _infoLayoutKey;

        private UITowerIcon _placeIcon;
        private UILabel _placeName, _placeCost, _placeDesc;
        private UIButton _buildBtn, _cancelBtn;

        // Banner
        private UILabel _banner, _bannerSub;
        private Color _bannerColor = Color.white;
        private float _bannerTime = 99f;
        private float _topRow1, _topRow2;
        private Rect _waveSlot; // right end of the status row; the button takes the width it needs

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
            _waveIcon = new UIIcon(R, ShapeId.IconWave, cyan, 60f);
            _waveValue = Label("WAVE 0", 63f, cyan, TextAnchor.MiddleLeft);
            _livesIcon = new UIIcon(R, ShapeId.IconLives, red, 60f);
            _livesValue = Label("20", 63f, red, TextAnchor.MiddleLeft);
            _creditsIcon = new UIIcon(R, ShapeId.IconCredits, gold, 60f);
            _creditsValue = Label("0", 63f, gold, TextAnchor.MiddleLeft);
            _scoreCaption = Label("SCORE", 42f, UIColors.Dim, TextAnchor.MiddleRight);
            _scoreValue = Label("0", 63f, white, TextAnchor.MiddleRight);
            _speedBtn = Button("1x", cyan, () => G.CycleSpeed(), 69f);
            _pauseBtn = Button(null, white, () => G.TogglePause()).WithIcon(ShapeId.IconPause, 66f, white);

            _bottom = Panel(UIColors.PanelFill, UIColors.PanelOutline);

            // Build group
            _buildGroup = Group("Build");
            _status = Label("", 54f, white, TextAnchor.MiddleLeft, false, _buildGroup.transform);
            _waveBtn = Button("START", cyan, () => G.StartWave(), 63f, _buildGroup.transform).WithSubLabel("", 54f, gold);
            _towerOrder = G.Config.TowerTypesByCost();
            for (int i = 0; i < _towerOrder.Length; i++)
            {
                var type = _towerOrder[i];
                var def = G.Config.Tower(type);
                var b = Button(def.displayName.ToUpperInvariant(), C(Palette.ForTower(type)), () => OnTowerButton(type), 40f, _buildGroup.transform)
                    .WithTowerIcon(type, 78f).WithSubLabel(def.cost.ToString(), 54f, gold);
                b.OnDragStart = () => { M.Click(); G.Placement.BeginDrag(type); };
                b.OnDragMove = pos => G.Placement.DragTo(pos, G.Pointer.IsTouch);
                b.OnDragEnd = dropped => { if (dropped) G.Placement.Drop(); else G.Placement.CancelDrag(); };
                _towerBtns[i] = b;
            }

            // Tower info group
            _infoGroup = Group("Info");
            _infoIcon = new UITowerIcon(_infoGroup.transform, TowerType.Railgun, 84f);
            _infoName = Label("", 69f, white, TextAnchor.MiddleLeft, false, _infoGroup.transform);
            _infoLevel = Label("", 46f, UIColors.Dim, TextAnchor.MiddleLeft, false, _infoGroup.transform);
            _infoDesc = Label("", 46f, white, TextAnchor.MiddleLeft, false, _infoGroup.transform);
            _upgA = Button("PATH A", cyan, () => OnUpgrade(0), 52f, _infoGroup.transform).WithSubLabel("", 46f, gold);
            _upgB = Button("PATH B", cyan, () => OnUpgrade(1), 52f, _infoGroup.transform).WithSubLabel("", 46f, gold);
            _targetBtn = Button("TARGET", white, () => { G.CyclePrioritySelected(); _inspected = -1; RefreshInfo(true); }, 52f, _infoGroup.transform).WithSubLabel("", 46f, cyan);
            _sellBtn = Button("SELL", gold, () => { G.SellSelected(); }, 52f, _infoGroup.transform).WithSubLabel("", 46f, gold);
            _closeBtn = Button(null, white, () => G.Placement.Select(null), 22f, _infoGroup.transform).WithIcon(ShapeId.IconClose, 52f, white);

            // Placement group
            _placeGroup = Group("Place");
            _placeIcon = new UITowerIcon(_placeGroup.transform, TowerType.Railgun, 78f);
            _placeName = Label("", 69f, white, TextAnchor.MiddleLeft, false, _placeGroup.transform);
            _placeCost = Label("", 46f, gold, TextAnchor.MiddleLeft, false, _placeGroup.transform);
            _placeDesc = Label("", 46f, white, TextAnchor.MiddleLeft, false, _placeGroup.transform);
            _buildBtn = Button("BUILD", cyan, () => G.Placement.ConfirmPlacement(), 72f, _placeGroup.transform);
            _cancelBtn = Button("CANCEL", red, () => G.Placement.CancelPlacement(), 72f, _placeGroup.transform);

            _banner = Label("", 108f, cyan, TextAnchor.MiddleCenter, true);
            _bannerSub = Label("", 63f, gold, TextAnchor.MiddleCenter);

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
            ShowBanner("WAVE 1 INCOMING", "Build beside the road", C(Palette.Wave));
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
            LayoutBanner();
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
            float topH = UILayout.TopBarHeight;
            Rect top = new Rect(safe.xMin, safe.yMax - topH, safe.width, topH);
            _top.SetRect(new Rect(top.xMin - S(3), top.yMin, top.width + S(6), top.height + S(3)));

            // Two rows, with the buttons on the right: wave and lives above credits and score.
            _topRow1 = top.yMax - S(48);
            _topRow2 = top.yMin + S(45);
            float bw = S(108), bh = S(136), cy = top.center.y, textX = S(39);
            _pauseBtn.SetRect(new Rect(top.xMax - S(8) - bw, cy - bh * 0.5f, bw, bh));
            _speedBtn.SetRect(new Rect(top.xMax - S(8) - bw * 2f - S(8), cy - bh * 0.5f, bw, bh));
            float col1 = top.xMin + S(39), col2 = top.xMin + S(500);
            _waveIcon.SetShape(ShapeId.IconWave, C(Palette.Wave), 63f); _waveIcon.SetPosition(new Vector2(col1, _topRow1));
            Cap(_waveValue, 63f); _waveValue.SetPosition(col1 + textX, _topRow1); _waveValue.FitWidth(col2 - S(40) - col1 - textX);
            _livesIcon.SetShape(ShapeId.IconLives, C(Palette.Lives), 63f); _livesIcon.SetPosition(new Vector2(col2, _topRow1));
            Cap(_livesValue, 63f); _livesValue.SetPosition(col2 + textX, _topRow1); _livesValue.FitWidth(_speedBtn.Rect.xMin - S(9) - col2 - textX);
            _creditsIcon.SetShape(ShapeId.IconCredits, C(Palette.Credits), 63f); _creditsIcon.SetPosition(new Vector2(col1, _topRow2));
            LayoutMoneyRow();

            float botH = UILayout.BottomBarHeight, pad = S(10), gap = S(6);
            float bx0 = safe.xMin + pad, bx1 = safe.xMax - pad, by0 = safe.yMin + pad, byTop = safe.yMin + botH - pad;
            float width = bx1 - bx0;

            // Build group: two rows of three towers, so that the names fit at a readable size.
            float th = S(140), tw = (width - gap * 2f) / 3f, statusH = byTop - (by0 + th * 2f + gap) - S(8);
            float statusY = byTop - statusH * 0.5f;
            Cap(_status, 54f);
            _status.SetPosition(bx0 + S(4), statusY);
            for (int i = 0; i < _towerBtns.Length; i++)
                _towerBtns[i].SetRect(new Rect(bx0 + i % 3 * (tw + gap), by0 + (1 - i / 3) * (th + gap), tw, th));
            _waveSlot = new Rect(bx1, byTop - statusH, 0f, statusH);

            // Info group
            _infoLayoutKey = null;

            // Placement group
            float header = byTop - S(40), igap = S(9), half = (width - igap) * 0.5f, placeH = S(117);
            _placeIcon.SetPosition(new Vector2(bx0 + S(40), header));
            Cap(_placeCost, 54f); _placeCost.SetAnchor(TextAnchor.MiddleRight); _placeCost.SetPosition(bx1 - S(4), header);
            Cap(_placeName, 69f); _placeName.SetPosition(bx0 + S(92), header);
            float descTop = header - S(40), descBottom = by0 + placeH;
            Cap(_placeDesc, 51f); _placeDesc.SetPosition(bx0 + S(4), (descTop + descBottom) * 0.5f); _placeDesc.Wrap(width - S(9), 2);
            _buildBtn.SetRect(new Rect(bx0, by0, half, placeH));
            _cancelBtn.SetRect(new Rect(bx0 + half + igap, by0, half, placeH));

            LayoutBanner();
            RefreshMode();
        }

        /// <summary>Credits take the width they need, and the score gets the rest of the row.</summary>
        private void LayoutMoneyRow()
        {
            Rect safe = Safe;
            float x0 = safe.xMin + S(78), x1 = _speedBtn.Rect.xMin - S(22), y = _topRow2;
            Cap(_creditsValue, 63f); _creditsValue.SetPosition(x0, y); _creditsValue.FitWidth(S(340));
            Cap(_scoreCaption, 42f); Cap(_scoreValue, 63f);
            float room = x1 - x0 - _creditsValue.WidthPx - S(26), caption = _scoreCaption.WidthPx + S(14);
            _scoreValue.SetPosition(x1, y); _scoreValue.FitWidth(room - caption);
            _scoreCaption.SetPosition(x1 - _scoreValue.WidthPx - S(14), y);
        }

        private void LayoutBanner()
        {
            Rect field = UILayout.FieldArea;
            float y = Stack(_banner, 108f, field.center.x, field.yMax - S(45), field.width * 0.96f, 2);
            Stack(_bannerSub, 63f, field.center.x, y - S(52), field.width * 0.96f, 2);
        }

        /// <summary>The panel behind the bottom controls. It is as high as the bottom bar unless its content needs more.</summary>
        private void SetBottomPanel(float height)
        {
            Rect safe = Safe;
            Blockers.Clear();
            float topEdge = safe.yMax - UILayout.TopBarHeight;
            Blockers.Add(new Rect(safe.xMin, topEdge, safe.width, Screen.height - topEdge));
            Blockers.Add(new Rect(safe.xMin, 0f, safe.width, safe.yMin + height));
            _bottom.SetRect(new Rect(safe.xMin - S(3), safe.yMin - S(3), safe.width + S(6), height));
        }

        /// <summary>
        /// Stacks the selected tower's panel from the bottom up: buttons, description, level and name. Long descriptions
        /// make it higher than the bottom bar, and then the battlefield slides up if the tower would be covered.
        /// </summary>
        private void LayoutInfo(int upgrades)
        {
            string key = upgrades + "|" + _infoLevel.Text + "|" + _infoDesc.Text;
            if (key == _infoLayoutKey) return;
            _infoLayoutKey = key;
            Rect safe = Safe;
            float pad = S(10), gap = S(8), rowH = S(94), y = safe.yMin + pad;
            float x0 = safe.xMin + pad, x1 = safe.xMax - pad, width = x1 - x0, targetW = width * 0.6f;
            _targetBtn.SetRect(new Rect(x0, y, targetW, rowH));
            _sellBtn.SetRect(new Rect(x0 + targetW + gap, y, width - targetW - gap, rowH));
            y += rowH + gap;
            if (upgrades == 2) { _upgB.SetRect(new Rect(x0, y, width, rowH)); y += rowH + gap; }
            if (upgrades >= 1) { _upgA.SetRect(new Rect(x0, y, width, rowH)); y += rowH + gap; }

            Cap(_infoDesc, 46f); _infoDesc.Wrap(width - S(9), 4);
            Cap(_infoLevel, 46f); _infoLevel.Wrap(width - S(9), 2);
            bool level = _infoLevel.Visible;
            float content = y - safe.yMin + S(21) + _infoDesc.HeightPx + (level ? S(33) + _infoLevel.HeightPx : 0f) + S(21 + 78) + pad;
            float height = Mathf.Max(UILayout.BottomBarHeight, content), top = safe.yMin + height - pad, header = top - S(39);
            SetBottomPanel(height);
            _infoIcon.SetPosition(new Vector2(x0 + S(40), header));
            Cap(_infoName, 69f); _infoName.SetPosition(x0 + S(92), header); _infoName.FitWidth(width - S(92 + 93));
            _closeBtn.SetRect(new Rect(x1 - S(81), top - S(81), S(81), S(81)));
            float textY = top - S(78 + 21);
            if (level) textY = Stack(_infoLevel, 46f, x0 + S(4), textY, width - S(9), 2) - S(33);
            Stack(_infoDesc, 46f, x0 + S(4), textY, width - S(9), 4);

            G.Cameras.KeepAbove(safe.yMin + height + S(9), _infoTower.Position, _session.Config.map.towerRadius);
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
            if (!info)
            {
                _infoTower = null;
                _inspected = -1;
                _infoLayoutKey = null;
                SetBottomPanel(UILayout.BottomBarHeight);
                G.Cameras.ReleasePan();
            }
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
            // While a tower is dragged, the status line needs the whole row.
            bool showWave = canStart && G.Flow.State != GameState.GameOver && !p.Dragging;
            _waveBtn.SetVisible(showWave);
            if (s.Phase == RunPhase.Preparing)
            {
                _waveBtn.SetText("START WAVE 1");
                _waveBtn.SetSubLabel("", Color.white);
            }
            else if (s.Phase == RunPhase.Intermission)
            {
                _waveBtn.SetText("NEXT WAVE");
                int bonus = s.EarlyStartBonusPreview;
                _waveBtn.SetSubLabel(bonus > 0 ? "+" + bonus : "", C(Palette.Credits));
            }
            float waveW = _waveBtn.SubLabel.Text.Length > 0 ? S(580) : S(500);
            var slot = new Rect(_waveSlot.xMax - waveW, _waveSlot.yMin, waveW, _waveSlot.height);
            if (_waveBtn.Rect != slot) _waveBtn.SetRect(slot);
            _status.FitWidth(Safe.width - S(30) - (showWave ? waveW + S(12) : 0f));
        }

        private void RefreshPlacement()
        {
            var p = G.Placement;
            var def = _session.Config.Tower(p.PlacingType);
            _placeIcon.SetType(p.PlacingType, 84f);
            _placeName.SetText(def.displayName.ToUpperInvariant());
            _placeName.SetColor(C(Palette.ForTower(p.PlacingType)));
            _placeCost.SetText("COST " + def.cost);
            _placeName.FitWidth(Safe.width - S(21 + 92 + 22) - _placeCost.WidthPx);
            string hint;
            if (!p.HasGhostPosition) hint = def.role + "  ·  Tap the battlefield";
            else switch (p.GhostResult)
            {
                case PlacementResult.Valid: hint = StatsLine(def.attackMode, UpgradeManager.ComputeStats(def, 1, Specialization.None), true); break;
                case PlacementResult.OutOfBounds: hint = "Outside the battlefield"; break;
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
                case PlacementResult.OnRoad: return "On the road";
                case PlacementResult.TooCloseToRoad: return "Overlaps the road";
                case PlacementResult.OverlapsTower: return "Overlaps a tower";
                case PlacementResult.BlockedByPortal: return "Too close to a portal";
                default: return "Drag to the battlefield";
            }
        }

        /// <summary>The brief form has only what fits two lines.</summary>
        private string StatsLine(AttackMode mode, TowerStats s, bool brief = false)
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
                       .Append("  ·  BEAM ").Append(s.beamDuration.ToString("0.#")).Append("s  ·  CD ").Append(s.cooldown.ToString("0.#")).Append('s');
                    if (!brief) _sb.Append("  ·  WIDTH ").Append(s.beamWidth.ToString("0.00"));
                    if (s.beamReflections > 0) _sb.Append("  ·  BOUNCES ").Append(s.beamReflections);
                    break;
                default:
                    if (s.damage > 0f) _sb.Append("DMG ").Append(s.damage.ToString("0.#"));
                    if (s.splashDamage > 0f) _sb.Append(s.damage > 0f ? " + " : "").Append("SPLASH ").Append(s.splashDamage.ToString("0.#"));
                    if (s.shotsPerBurst > 1) _sb.Append(" x").Append(s.shotsPerBurst);
                    _sb.Append("  ·  RANGE ").Append(s.range.ToString("0.0"));
                    _sb.Append("  ·  ").Append(s.cooldown < 1f ? (1f / s.cooldown).ToString("0.#") + "/s" : "CD " + s.cooldown.ToString("0.#") + "s");
                    if (brief) break;
                    if (s.aoeRadius > 0f) _sb.Append("  ·  AOE ").Append(s.aoeRadius.ToString("0.00"));
                    if (s.pierce > 0) _sb.Append("  ·  PIERCE ").Append(s.pierce);
                    if (s.burnDamagePerSecond > 0f) _sb.Append("  ·  BURN ").Append(s.burnDamagePerSecond.ToString("0.#")).Append("/s FOR ").Append(s.burnDuration.ToString("0.#")).Append('s');
                    if (s.executeThreshold > 0f) _sb.Append("  ·  x").Append(s.executeMultiplier.ToString("0.#")).Append(" <").Append((s.executeThreshold * 100f).ToString("0")).Append('%');
                    break;
            }
            if (brief) return _sb.ToString();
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
                _infoIcon.SetType(t.Type, 84f, t.Level);
                _infoName.SetText(def.displayName.ToUpperInvariant());
                _infoName.SetColor(towerColor);
            }
            int n = _session.Upgrades.GetOptions(t, _options);
            string spec = t.Specialization == Specialization.None ? "" : def.GetPath(t.Specialization).name.ToUpperInvariant();
            _infoLevel.SetText((n == 0 ? "MAX LEVEL" : "LEVEL " + t.Level) + (spec != "" ? "  ·  " + spec : "") + "  ·  " + t.Kills + " KILLS");

            if (_inspected >= n) _inspected = -1;
            if (_inspected >= 0)
            {
                var o = _options[_inspected];
                _infoDesc.SetText(o.summary + ". Tap again to buy.");
                _infoDesc.SetColor(C(Palette.Credits));
            }
            else
            {
                _infoDesc.SetText(StatsLine(def.attackMode, t.Stats));
                _infoDesc.SetColor(UIColors.White);
            }

            // The level line makes room for the upgrade that is being read.
            _infoLevel.SetVisible(_inspected < 0);
            _upgA.SetVisible(n >= 1);
            _upgB.SetVisible(n == 2);
            if (n >= 1) ConfigureUpgrade(_upgA, _options[0], 0, towerColor);
            if (n == 2) ConfigureUpgrade(_upgB, _options[1], 1, towerColor);

            bool pulse = t.Mode == AttackMode.Pulse;
            _targetBtn.Interactable = !pulse;
            _targetBtn.SetSubLabel(pulse ? "ALL IN RANGE" : EnumMeta.PriorityName(t.Priority).ToUpperInvariant(), C(Palette.Wave));
            _sellBtn.SetSubLabel("+" + _session.SellValue(t), C(Palette.Credits));
            LayoutInfo(n);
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
                LayoutMoneyRow();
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
                LayoutMoneyRow();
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
                _status.SetText(place.GhostValid ? "Release to build" : BlockedHint(place.GhostResult));
            else if (_buildGroup.activeSelf)
            {
                switch (s.Phase)
                {
                    case RunPhase.Preparing:
                        _status.SetText("Drag towers up");
                        break;
                    case RunPhase.WaveActive:
                        var plan = s.Waves.CurrentPlan;
                        int remaining = plan != null ? plan.TotalEnemies - s.Waves.SpawnedThisWave + s.Enemies.Count : s.Enemies.Count;
                        _status.SetText(remaining + (remaining == 1 ? " hostile left" : " hostiles left"));
                        break;
                    case RunPhase.Intermission:
                        _status.SetText("Next in " + Mathf.CeilToInt(s.IntermissionRemaining) + "s");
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

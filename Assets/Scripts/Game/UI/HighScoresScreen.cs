using System;
using System.Globalization;
using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>Local top-10 leaderboard and lifetime statistics. All data is stored on the device.</summary>
    public sealed class HighScoresScreen : UIScreen
    {
        protected override int SortBase => 20;

        private const int Rows = 10;
        private const int StatLines = 8;

        private UIPanel _bg;
        private UILabel _title, _empty;
        private UIButton _tabRecords, _tabStats, _back, _previous, _next;
        private readonly UILabel[] _rank = new UILabel[Rows];
        private readonly UILabel[] _score = new UILabel[Rows];
        private readonly UILabel[] _wave = new UILabel[Rows];
        private readonly UILabel[] _detail = new UILabel[Rows];
        private UILabel _hRank, _hScore, _hWave;
        private readonly UILabel[] _statName = new UILabel[StatLines];
        private readonly UILabel[] _statValue = new UILabel[StatLines];
        private UILabel _usageTitle, _killsTitle;
        private readonly UITowerIcon[] _towerIcons = new UITowerIcon[EnumMeta.TowerTypeCount];
        private readonly UILabel[] _towerCounts = new UILabel[EnumMeta.TowerTypeCount];
        private readonly UIIcon[] _enemyIcons = new UIIcon[EnumMeta.EnemyTypeCount];
        private readonly UILabel[] _enemyCounts = new UILabel[EnumMeta.EnemyTypeCount];
        private bool _showStats;
        private int _page, _pages = 1;

        private static readonly string[] StatCaptions =
        {
            "Runs", "Best score", "Best wave", "Kills", "Towers", "Upgrades", "Play time", "Avg top 10",
        };

        protected override void Build()
        {
            Modal = true;
            _bg = new UIPanel(R, new Color(0.02f, 0.025f, 0.07f, 0.94f), Color.clear, 0f, 0f, 0);
            _title = new UILabel(R, "SCORES", S(132f), C(Palette.Credits), TextAnchor.MiddleCenter, true, 6);
            _tabRecords = Button("TOP 10", C(Palette.Credits), () => SetTab(false), 88f);
            _tabStats = Button("STATS", C(Palette.Wave), () => SetTab(true), 88f);
            _back = Button("BACK", UIColors.White, () => M.CloseHighScores(), 92f);
            _previous = Button(null, UIColors.White, () => TurnPage(-1)).WithIcon(ShapeId.IconPlay, 100f, UIColors.White);
            _previous.Icon.SetRotation(180f);
            _next = Button(null, UIColors.White, () => TurnPage(1)).WithIcon(ShapeId.IconPlay, 100f, UIColors.White);
            _empty = new UILabel(R, "No runs yet.\nDefend the core to set a score!", S(84f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);

            _hRank = new UILabel(R, "#", S(64f), UIColors.Dim, TextAnchor.MiddleLeft, false, 6);
            _hScore = new UILabel(R, "SCORE", S(64f), UIColors.Dim, TextAnchor.MiddleLeft, false, 6);
            _hWave = new UILabel(R, "WAVE", S(64f), UIColors.Dim, TextAnchor.MiddleRight, false, 6);
            for (int i = 0; i < Rows; i++)
            {
                _rank[i] = new UILabel(R, (i + 1).ToString(), S(80f), C(Palette.Wave), TextAnchor.MiddleLeft, true, 6);
                _score[i] = new UILabel(R, "", S(80f), UIColors.White, TextAnchor.MiddleLeft, true, 6);
                _wave[i] = new UILabel(R, "", S(80f), C(Palette.Wave), TextAnchor.MiddleRight, true, 6);
                _detail[i] = new UILabel(R, "", S(58f), UIColors.Dim, TextAnchor.MiddleLeft, false, 6);
            }

            for (int i = 0; i < StatLines; i++)
            {
                _statName[i] = new UILabel(R, StatCaptions[i], S(80f), UIColors.Dim, TextAnchor.MiddleLeft, false, 6);
                _statValue[i] = new UILabel(R, "", S(84f), UIColors.White, TextAnchor.MiddleRight, false, 6);
            }
            _usageTitle = new UILabel(R, "TOWERS BUILT", S(72f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _killsTitle = new UILabel(R, "ENEMIES DESTROYED", S(72f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            for (int i = 0; i < EnumMeta.TowerTypeCount; i++)
            {
                _towerIcons[i] = new UITowerIcon(R, (TowerType)i, 100f, 6);
                _towerCounts[i] = new UILabel(R, "0", S(72f), C(Palette.ForTower((TowerType)i)), TextAnchor.MiddleCenter, false, 6);
            }
            for (int i = 0; i < EnumMeta.EnemyTypeCount; i++)
            {
                _enemyIcons[i] = new UIIcon(R, EnemyShape((EnemyType)i), C(Palette.ForEnemy((EnemyType)i)), 90f, 6);
                _enemyCounts[i] = new UILabel(R, "0", S(72f), C(Palette.ForEnemy((EnemyType)i)), TextAnchor.MiddleCenter, false, 6);
            }
        }

        private static ShapeId EnemyShape(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Scout: return ShapeId.EnemyScout;
                case EnemyType.Tank: return ShapeId.EnemyTank;
                case EnemyType.Armored: return ShapeId.EnemyArmored;
                default: return ShapeId.EnemyStandard;
            }
        }

        private void SetTab(bool stats)
        {
            _showStats = stats;
            _page = 0;
            Refresh();
            Layout();
        }

        private void TurnPage(int step)
        {
            _page += step;
            Layout();
        }

        public override void OnShow()
        {
            _showStats = false;
            _page = 0;
            Refresh();
            Layout();
        }

        private void Refresh()
        {
            _tabRecords.Selected = !_showStats;
            _tabStats.Selected = _showStats;
            var records = G.Flow.HighScores.Records;
            for (int i = 0; i < Rows; i++)
            {
                bool has = i < records.Count;
                if (has)
                {
                    var r = records[i];
                    _score[i].SetText(Thousands(r.score));
                    _wave[i].SetText(r.highestWave.ToString());
                    _detail[i].SetText(string.Format("{0} #{1}  ·  {2} kills  ·  {3} lives  ·  {4}  ·  {5}",
                        r.mapPattern, r.mapSeed, Thousands(r.enemiesDestroyed), r.livesRemaining,
                        Duration(r.runDurationSeconds), FormatDate(r.dateUtc)));
                }
            }
            _empty.SetVisible(!_showStats && records.Count == 0);

            var st = G.Flow.Save.Data.statistics;
            st.EnsureArrays();
            long upgrades = 0;
            foreach (var u in st.upgradesByType) upgrades += u;
            string[] values =
            {
                Thousands(st.totalRuns), Thousands(st.highestScore), st.highestWave.ToString(),
                Thousands(st.totalEnemiesDestroyed), Thousands(st.totalTowersBuilt), Thousands(upgrades),
                Duration(st.totalPlaytimeSeconds), AverageWave(records),
            };
            for (int i = 0; i < StatLines; i++)
            {
                _statValue[i].SetText(values[i]);
            }
            for (int i = 0; i < EnumMeta.TowerTypeCount; i++)
            {
                _towerCounts[i].SetText(Thousands(st.towersBuiltByType[i]));
            }
            for (int i = 0; i < EnumMeta.EnemyTypeCount; i++)
            {
                _enemyCounts[i].SetText(Thousands(st.enemiesDestroyedByType[i]));
            }
        }

        private static string AverageWave(System.Collections.Generic.IReadOnlyList<HighScoreRecord> records)
        {
            if (records.Count == 0) return "-";
            double sum = 0;
            foreach (var r in records) sum += r.highestWave;
            return (sum / records.Count).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string FormatDate(string iso)
        {
            if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d))
                return d.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return "";
        }

        public override void Layout()
        {
            Rect s = Safe;
            _bg.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            float cx = s.center.x;
            float w = Mathf.Min(S(1030), s.width * 0.95f);
            float left = cx - w * 0.5f, right = cx + w * 0.5f;

            Cap(_title, 132f); _title.SetPosition(cx, s.yMax - S(120)); _title.FitWidth(w);
            float tabW = (w - S(24)) * 0.5f, tabH = S(150), tabY = s.yMax - S(236) - tabH;
            _tabRecords.SetRect(new Rect(left, tabY, tabW, tabH));
            _tabStats.SetRect(new Rect(right - tabW, tabY, tabW, tabH));
            float arrowW = S(220), bh = S(164), by = s.yMin + S(36);
            _back.SetRect(new Rect(left + arrowW + S(20), by, w - (arrowW + S(20)) * 2f, bh));
            _previous.SetRect(new Rect(left, by, arrowW, bh));
            _next.SetRect(new Rect(right - arrowW, by, arrowW, bh));

            float top = tabY - S(44), bottom = by + bh + S(30);
            Cap(_empty, 84f); _empty.Wrap(w, 5); _empty.SetPosition(cx, (top + bottom) * 0.5f);
            LayoutRecords(left, right, top, bottom);
            LayoutStats(left, right, top, bottom);
            _previous.SetVisible(_pages > 1);
            _next.SetVisible(_pages > 1);
            _previous.Interactable = _page > 0;
            _next.Interactable = _page < _pages - 1;
        }

        /// <summary>As many records per page as fit. Each is a score line and three lines of details.</summary>
        private void LayoutRecords(float left, float right, float top, float bottom)
        {
            int count = Mathf.Min(Rows, G.Flow.HighScores.Records.Count);
            float rankX = left, scoreX = left + S(165), headerY = top - S(32), first = top - S(64 + 40);
            float detailH = S(58) * (1f + 2f * UILabel.LinePitch), rowH = S(80 + 36 + 50) + detailH;
            // The last row needs no space below it.
            int perPage = Mathf.Max(1, (int)((first - bottom + S(50)) / rowH));
            if (!_showStats)
            {
                _pages = Mathf.Max(1, (count + perPage - 1) / perPage);
                _page = Mathf.Clamp(_page, 0, _pages - 1);
            }
            bool headers = !_showStats && count > 0;
            _hRank.SetVisible(headers); _hScore.SetVisible(headers); _hWave.SetVisible(headers);
            Cap(_hRank, 64f); Cap(_hScore, 64f); Cap(_hWave, 64f);
            _hRank.SetPosition(rankX, headerY); _hScore.SetPosition(scoreX, headerY); _hWave.SetPosition(right, headerY);
            for (int i = 0; i < Rows; i++)
            {
                bool shown = !_showStats && i < count && i / perPage == _page;
                _rank[i].SetVisible(shown); _score[i].SetVisible(shown); _wave[i].SetVisible(shown); _detail[i].SetVisible(shown);
                if (!shown) continue;
                float y = first - rowH * (i % perPage);
                Cap(_rank[i], 80f); _rank[i].SetPosition(rankX, y - S(40)); _rank[i].FitWidth(scoreX - rankX - S(28));
                Cap(_wave[i], 80f); _wave[i].SetPosition(right, y - S(40));
                Cap(_score[i], 80f); _score[i].SetPosition(scoreX, y - S(40)); _score[i].FitWidth(right - scoreX - _wave[i].WidthPx - S(24));
                Stack(_detail[i], 58f, scoreX, y - S(80 + 36), right - scoreX, 3);
            }
        }

        /// <summary>Two pages: the totals, then towers and enemies by type.</summary>
        private void LayoutStats(float left, float right, float top, float bottom)
        {
            if (_showStats)
            {
                _pages = 2;
                _page = Mathf.Clamp(_page, 0, 1);
            }
            bool totals = _showStats && _page == 0, byType = _showStats && _page == 1;
            float lineH = Mathf.Min(S(164), (top - bottom) / StatLines);
            for (int i = 0; i < StatLines; i++)
            {
                float y = top - lineH * (i + 0.5f);
                _statName[i].SetVisible(totals); _statValue[i].SetVisible(totals);
                Cap(_statName[i], 80f); _statName[i].SetPosition(left, y);
                Cap(_statValue[i], 84f); _statValue[i].SetPosition(right, y);
                _statValue[i].FitWidth(right - left - _statName[i].WidthPx - S(30));
            }

            float rowH = Mathf.Min(S(160), (top - bottom - S(320)) / 4f), cx = (left + right) * 0.5f, sy = top;
            _usageTitle.SetVisible(byType); _killsTitle.SetVisible(byType);
            Cap(_usageTitle, 72f); _usageTitle.SetPosition(cx, sy - S(60));
            sy -= S(130);
            for (int i = 0; i < EnumMeta.TowerTypeCount; i++)
            {
                _towerIcons[i].SetVisible(byType); _towerCounts[i].SetVisible(byType);
                _towerIcons[i].SetType((TowerType)i, 100f);
                Vector2 cell = Cell(i, 3);
                _towerIcons[i].SetPosition(cell);
                PlaceCount(_towerCounts[i], cell, 3);
            }
            sy -= rowH * 2f + S(60);
            Cap(_killsTitle, 72f); _killsTitle.SetPosition(cx, sy - S(60)); _killsTitle.FitWidth(right - left);
            sy -= S(130);
            for (int i = 0; i < EnumMeta.EnemyTypeCount; i++)
            {
                _enemyIcons[i].SetVisible(byType); _enemyCounts[i].SetVisible(byType);
                _enemyIcons[i].SetShape(EnemyShape((EnemyType)i), C(Palette.ForEnemy((EnemyType)i)), 90f);
                Vector2 cell = Cell(i, 2);
                _enemyIcons[i].SetPosition(cell);
                PlaceCount(_enemyCounts[i], cell, 2);
            }

            Vector2 Cell(int i, int columns) => new Vector2(left + (right - left) / columns * (i % columns) + S(50), sy - rowH * (i / columns + 0.5f));
            void PlaceCount(UILabel l, Vector2 cell, int columns)
            {
                l.SetAnchor(TextAnchor.MiddleLeft);
                Cap(l, 72f); l.SetPosition(cell.x + S(62), cell.y); l.FitWidth((right - left) / columns - S(142));
            }
        }

        public override bool OnBack()
        {
            M.CloseHighScores();
            return true;
        }
    }
}

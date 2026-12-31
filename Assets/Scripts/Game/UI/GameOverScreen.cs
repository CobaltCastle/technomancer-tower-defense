using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>End-of-run summary: score, leaderboard placement, run statistics and replay options.</summary>
    public sealed class GameOverScreen : UIScreen
    {
        protected override int SortBase => 40;

        private UIPanel _overlay, _panel;
        private UILabel _title, _score, _rank;
        private readonly UILabel[] _statNames = new UILabel[4];
        private readonly UILabel[] _statValues = new UILabel[4];
        private UILabel _seed;
        private UIButton _retry, _newMap, _menu;
        private float _shownAt;
        private bool _highlight;

        private static readonly string[] StatCaptions = { "WAVE", "KILLS", "TIME", "MAP" };

        protected override void Build()
        {
            Modal = true;
            _overlay = new UIPanel(R, UIColors.Overlay, Color.clear, 0f, 0f, 0);
            _panel = new UIPanel(R, UIColors.PanelFill, C(Palette.Lives).WithAlpha(0.6f), 24f, 2.5f, 2);
            _title = new UILabel(R, "CORE BREACHED", S(136f), C(Palette.Lives), TextAnchor.MiddleCenter, true, 6);
            _score = new UILabel(R, "0", S(168f), C(Palette.Credits), TextAnchor.MiddleCenter, true, 6);
            _rank = new UILabel(R, "", S(84f), C(Palette.Wave), TextAnchor.MiddleCenter, false, 6);
            for (int i = 0; i < _statNames.Length; i++)
            {
                _statNames[i] = new UILabel(R, StatCaptions[i], S(76f), UIColors.Dim, TextAnchor.MiddleLeft, false, 6);
                _statValues[i] = new UILabel(R, "", S(84f), UIColors.White, TextAnchor.MiddleRight, false, 6);
            }
            _seed = new UILabel(R, "", S(66f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _retry = Button("RETRY MAP", C(Palette.Wave), RetrySameMap, 96f);
            _newMap = Button("NEW MAP", C(Palette.Credits), () => G.StartNewRun(), 96f);
            _menu = Button("MENU", C(Palette.Lives), () => G.QuitToMenu(), 96f);
        }

        private void RetrySameMap()
        {
            var r = G.Flow.LastResult;
            if (r != null && r.Record != null) G.StartNewRun(r.Record.mapSeed);
            else G.StartNewRun();
        }

        public override void OnShow()
        {
            _shownAt = Time.unscaledTime;
            var r = G.Flow.LastResult;
            if (r == null || r.Record == null) return;
            var rec = r.Record;
            _score.SetText(Thousands(rec.score));
            _highlight = r.Rank >= 0;
            if (r.IsPersonalBest) _rank.SetText("NEW HIGH SCORE!");
            else if (r.Rank >= 0) _rank.SetText("LOCAL RANK #" + (r.Rank + 1));
            else _rank.SetText("Best: " + Thousands(G.Flow.HighScores.BestScore));
            _rank.SetColor(_highlight ? C(Palette.Wave) : UIColors.Dim);
            _statValues[0].SetText(rec.highestWave.ToString());
            _statValues[1].SetText(Thousands(rec.enemiesDestroyed));
            _statValues[2].SetText(Duration(rec.runDurationSeconds));
            _statValues[3].SetText(rec.mapPattern);
            _seed.SetText("Map seed " + rec.mapSeed);
            Layout();
        }

        public override void Layout()
        {
            Rect s = Safe;
            _overlay.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            float w = Mathf.Min(S(1050), s.width * 0.98f), inner = w * 0.93f, h = S(1780);
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            float cx = p.center.x;
            float y = Stack(_title, 136f, cx, p.yMax - S(56), inner, 2) - S(70);
            Cap(_score, 168f); _score.SetPosition(cx, y - S(84)); _score.FitWidth(inner);
            y -= S(168 + 56);
            Cap(_rank, 84f); _rank.SetPosition(cx, y - S(42)); _rank.FitWidth(inner);
            y -= S(84 + 60);

            float left = cx - inner * 0.5f, right = cx + inner * 0.5f;
            for (int i = 0; i < _statNames.Length; i++)
            {
                Cap(_statNames[i], 76f); _statNames[i].SetPosition(left, y - S(42));
                Cap(_statValues[i], 84f); _statValues[i].SetPosition(right, y - S(42));
                _statValues[i].FitWidth(inner - _statNames[i].WidthPx - S(30));
                y -= S(126);
            }
            Cap(_seed, 66f); _seed.SetPosition(cx, y - S(33)); _seed.FitWidth(inner);

            float bh = S(164), gap = S(20), by = p.yMin + S(32), menuW = S(360);
            _retry.SetRect(new Rect(left, by + bh + gap, inner, bh));
            _newMap.SetRect(new Rect(left, by, inner - menuW - gap, bh));
            _menu.SetRect(new Rect(right - menuW, by, menuW, bh));
        }

        public override void Tick(float dt)
        {
            float t = Time.unscaledTime - _shownAt;
            // Fade the score in, then pulse the rank line on a ranked result.
            _score.SetColor(C(Palette.Credits).WithAlpha(Mathf.Clamp01(t / 0.4f)));
            if (_highlight)
            {
                float a = 0.7f + 0.3f * Mathf.Sin(t * 4f);
                _rank.SetColor(C(Palette.Wave).WithAlpha(a));
            }
        }

        public override bool OnBack()
        {
            G.QuitToMenu();
            return true;
        }
    }
}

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
            _title = new UILabel(R, "CORE BREACHED", S(102f), C(Palette.Lives), TextAnchor.MiddleCenter, true, 6);
            _score = new UILabel(R, "0", S(126f), C(Palette.Credits), TextAnchor.MiddleCenter, true, 6);
            _rank = new UILabel(R, "", S(63f), C(Palette.Wave), TextAnchor.MiddleCenter, false, 6);
            for (int i = 0; i < _statNames.Length; i++)
            {
                _statNames[i] = new UILabel(R, StatCaptions[i], S(57f), UIColors.Dim, TextAnchor.MiddleLeft, false, 6);
                _statValues[i] = new UILabel(R, "", S(63f), UIColors.White, TextAnchor.MiddleRight, false, 6);
            }
            _seed = new UILabel(R, "", S(50f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _retry = Button("RETRY MAP", C(Palette.Wave), RetrySameMap, 72f);
            _newMap = Button("NEW MAP", C(Palette.Credits), () => G.StartNewRun(), 72f);
            _menu = Button("MAIN MENU", C(Palette.Lives), () => G.QuitToMenu(), 72f);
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
            float w = Mathf.Min(S(1000), s.width * 0.98f), inner = w * 0.93f, h = S(1610);
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            float cx = p.center.x;
            float y = Stack(_title, 102f, cx, p.yMax - S(42), inner, 2) - S(52);
            Cap(_score, 126f); _score.SetPosition(cx, y - S(63)); _score.FitWidth(inner);
            y -= S(126 + 42);
            Cap(_rank, 63f); _rank.SetPosition(cx, y - S(32)); _rank.FitWidth(inner);
            y -= S(63 + 45);

            float left = cx - inner * 0.5f, right = cx + inner * 0.5f;
            for (int i = 0; i < _statNames.Length; i++)
            {
                Cap(_statNames[i], 57f); _statNames[i].SetPosition(left, y - S(32));
                Cap(_statValues[i], 63f); _statValues[i].SetPosition(right, y - S(32));
                _statValues[i].FitWidth(inner - _statNames[i].WidthPx - S(22));
                y -= S(94);
            }
            Cap(_seed, 50f); _seed.SetPosition(cx, y - S(25)); _seed.FitWidth(inner);

            float bh = S(136), gap = S(20), by = p.yMin + S(34);
            _menu.SetRect(new Rect(left, by, inner, bh)); by += bh + gap;
            _newMap.SetRect(new Rect(left, by, inner, bh)); by += bh + gap;
            _retry.SetRect(new Rect(left, by, inner, bh));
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

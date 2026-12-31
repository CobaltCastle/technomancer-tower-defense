using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    public sealed class MainMenuScreen : UIScreen
    {
        private UILabel _title, _subtitle, _footer;
        private UIIcon[] _circle;
        private UIButton _play, _scores, _settings, _exit;

        // The summoning circle, from the outside in. Neighbouring layers turn in opposite directions.
        private static readonly ShapeId[] CircleLayers = { ShapeId.SummonRunes, ShapeId.SummonKana, ShapeId.SummonStar, ShapeId.SummonCore };
        private static readonly float[] CircleSpeeds = { -3f, 5f, -7f, 11f };

        protected override void Build()
        {
            Modal = true;
            Color cyan = C(Palette.Wave);
            _circle = new UIIcon[CircleLayers.Length];
            for (int i = 0; i < _circle.Length; i++)
                _circle[i] = new UIIcon(R, CircleLayers[i], cyan, 75f, 1);
            _title = Label("TECHNOMANCER", 108f, UIColors.White, TextAnchor.MiddleCenter, true).WithOutline(Color.black, 0.11f);
            _subtitle = Label("TOWER DEFENSE", 63f, cyan).WithOutline(Color.black, 0.18f);
            _play = Button("PLAY", cyan, () => G.StartNewRun(), 90f).WithIcon(ShapeId.IconPlay, 75f, cyan);
            _scores = Button("HIGH SCORES", C(Palette.Credits), () => M.OpenHighScores(), 72f).WithIcon(ShapeId.IconWave, 68f, C(Palette.Credits));
            _settings = Button("SETTINGS", C(Palette.Thumper), () => M.OpenSettings(this), 72f).WithIcon(ShapeId.IconTarget, 68f, C(Palette.Thumper));
            _exit = Button("EXIT", C(Palette.Lives), () => Application.Quit(), 72f).WithIcon(ShapeId.IconClose, 60f, C(Palette.Lives));
            _footer = Label("Free & open source\nNo ads  ·  No tracking\nFully offline  ·  v" + Application.version, 48f, UIColors.Dim);
        }

        private static bool ExitSupported =>
            Application.platform != RuntimePlatform.WebGLPlayer && Application.platform != RuntimePlatform.IPhonePlayer;

        public override void Layout()
        {
            Rect s = Safe;
            float cx = s.center.x;
            // From the bottom up: footer, buttons, and the title in the space that is left.
            Cap(_footer, 48f); _footer.Wrap(s.width * 0.94f, 3);
            float footerTop = s.yMin + S(33) + _footer.HeightPx;
            _footer.SetPosition(cx, footerTop - _footer.HeightPx * 0.5f);
            float bw = S(860), bh = S(136), gap = S(18), buttons = bh * 4f + gap * 3f;
            float buttonsTop = Mathf.Max(footerTop + S(33) + buttons, s.yMin + s.height * 0.5f + S(30));
            float titleY = (s.yMax + buttonsTop) * 0.5f;
            // The circle keeps clear of the buttons on short screens.
            float size = Mathf.Min(900f, (s.yMax - buttonsTop) / UILayout.Scale);
            for (int i = 0; i < _circle.Length; i++)
            {
                Color color = i % 2 == 0 ? C(Palette.Sniper) : C(Palette.Wave);
                _circle[i].SetShape(CircleLayers[i], color.WithAlpha(i == 3 ? 0.5f : 0.85f), size, 3.2f, 11f);
                _circle[i].SetPosition(new Vector2(cx, titleY - S(8)));
            }
            // One line across the screen, with the subtitle's letters touching the title's from below.
            float seam = titleY + S(80);
            Cap(_title, 108f); _title.FitWidth(s.width * 0.96f); _title.SetInkCenter(cx, seam + _title.HeightPx * 0.5f);
            Cap(_subtitle, 63f); _subtitle.FitWidth(s.width * 0.94f); _subtitle.SetInkCenter(cx, seam - _subtitle.HeightPx * 0.5f);

            float y = buttonsTop - bh;
            _play.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _scores.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _settings.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _exit.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            _exit.SetVisible(ExitSupported);
        }

        public override void Tick(float dt)
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _circle.Length; i++) _circle[i].SetRotation(t * CircleSpeeds[i]);
            float pulse = 1f + 0.015f * Mathf.Sin(t * 1.5f);
            _circle[_circle.Length - 1].T.localScale = new Vector3(pulse, pulse, 1f);
        }

        public override bool OnBack()
        {
            if (ExitSupported) Application.Quit();
            return true;
        }
    }

    public sealed class PauseScreen : UIScreen
    {
        private UIPanel _overlay, _panel;
        private UILabel _title, _info;
        private UIButton _resume, _restart, _settings, _menu;

        protected override void Build()
        {
            Modal = true;
            _overlay = new UIPanel(R, UIColors.Overlay, Color.clear, 0f, 0f, 0);
            _panel = new UIPanel(R, UIColors.PanelFill, UIColors.PanelOutline, 24f, 2.5f, 2);
            _title = new UILabel(R, "PAUSED", S(102f), UIColors.White, TextAnchor.MiddleCenter, true, 6);
            _info = new UILabel(R, "", S(54f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            Color cyan = C(Palette.Wave);
            _resume = PanelButton("RESUME", cyan, () => G.Flow.Resume());
            _restart = PanelButton("RESTART", C(Palette.Credits), () =>
                M.Confirm.Open("Restart this run?", "Your current progress will be lost.", "RESTART", () => G.StartNewRun()));
            _settings = PanelButton("SETTINGS", C(Palette.Thumper), () => M.OpenSettings(this));
            _menu = PanelButton("MAIN MENU", C(Palette.Lives), () =>
                M.Confirm.Open("Quit to main menu?", "This run will end without a high score.", "QUIT", () => G.QuitToMenu()));
        }

        protected override int SortBase => 40;

        private UIButton PanelButton(string text, Color accent, System.Action action) => Button(text, accent, action, 78f);

        public override void Layout()
        {
            Rect s = Safe;
            _overlay.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            const float bhRef = 136f, gapRef = 22f;
            float w = S(940), bw = S(840), bh = S(bhRef), gap = S(gapRef);
            Cap(_info, 54f); _info.Wrap(w * 0.94f, 4);
            float h = S(45 + 102 + 45 + 45 + 22) + _info.HeightPx + (bh + gap) * 4f;
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            Cap(_title, 102f); _title.SetPosition(p.center.x, p.yMax - S(45 + 51)); _title.FitWidth(w * 0.94f);
            float infoTop = p.yMax - S(45 + 102 + 45);
            _info.SetPosition(p.center.x, infoTop - _info.HeightPx * 0.5f);
            float y = infoTop - _info.HeightPx - S(45) - bh;
            foreach (var b in new[] { _resume, _restart, _settings, _menu })
            {
                b.SetRect(new Rect(p.center.x - bw * 0.5f, y, bw, bh));
                y -= bh + gap;
            }
        }

        public override void Tick(float dt)
        {
            var s = G.Session;
            if (s == null) return;
            string info = "Wave " + Mathf.Max(1, s.WaveNumber) + "  ·  Score " + Thousands(s.Score.Score) + "  ·  Map " + s.Map.PatternName + "  ·  Seed " + s.Seed;
            if (info == _info.Text) return;
            _info.SetText(info);
            Layout();
        }

        public override bool OnBack()
        {
            G.Flow.Resume();
            return true;
        }
    }

    public sealed class ConfirmDialog : UIScreen
    {
        protected override int SortBase => 80;

        private UIPanel _overlay, _panel;
        private UILabel _title, _body;
        private UIButton _ok, _cancel;
        private System.Action _onConfirm;

        protected override void Build()
        {
            Modal = true;
            _overlay = new UIPanel(R, UIColors.Overlay, Color.clear, 0f, 0f, 0);
            _panel = new UIPanel(R, UIColors.PanelFill, C(Palette.Lives).WithAlpha(0.7f), 24f, 2.5f, 2);
            _title = new UILabel(R, "", S(84f), UIColors.White, TextAnchor.MiddleCenter, false, 6);
            _body = new UILabel(R, "", S(57f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _cancel = Button("CANCEL", UIColors.White, Hide, 69f);
            _ok = Button("CONFIRM", C(Palette.Lives), () => { Hide(); _onConfirm?.Invoke(); }, 69f);
        }

        public void Open(string title, string body, string confirmLabel, System.Action onConfirm)
        {
            _title.SetText(title);
            _body.SetText(body);
            _ok.SetText(confirmLabel);
            _onConfirm = onConfirm;
            Show();
            Layout();
        }

        public override void Layout()
        {
            Rect s = Safe;
            _overlay.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            float w = S(980), bw = S(462), bh = S(136);
            Cap(_title, 84f); _title.Wrap(w * 0.94f, 2);
            Cap(_body, 57f); _body.Wrap(w * 0.94f, 5);
            float h = S(45 + 45 + 52 + 19) + _title.HeightPx + _body.HeightPx + bh;
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            float y = Stack(_title, 84f, p.center.x, p.yMax - S(45), w * 0.94f, 2);
            Stack(_body, 57f, p.center.x, y - S(45), w * 0.94f, 5);
            _cancel.SetRect(new Rect(p.center.x - bw - S(6), p.yMin + S(19), bw, bh));
            _ok.SetRect(new Rect(p.center.x + S(6), p.yMin + S(19), bw, bh));
        }

        public override bool OnBack()
        {
            Hide();
            return true;
        }
    }
}
